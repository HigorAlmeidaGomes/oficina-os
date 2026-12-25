import { create, isAxiosError, type AxiosAdapter, type InternalAxiosRequestConfig } from 'axios';

import type { ArmazenamentoSessao } from '@/storage/sessaoStorage';
import type { AutenticacaoResponse, RefreshRequest } from '@/types/api';

import { criarGerenciadorSessao } from './sessao';

declare module 'axios' {
  /**
   * Campos extras que o cliente HTTP anexa a cada requisição.
   */
  interface InternalAxiosRequestConfig {
    /**
     * Access token enviado nesta requisição, usado para detectar se a sessão mudou.
     */
    tokenEnviado?: string;
    /**
     * Geração da sessão no momento do envio, usada para descartar respostas de sessão antiga.
     */
    geracaoSessao?: number;
    /**
     * Marca requisição já repetida após renovação, evitando laço infinito.
     */
    repetido?: boolean;
  }
}

/**
 * Rotas de autenticação: não recebem o Bearer nem disparam renovação.
 */
const ROTA_AUTH = /\/api\/auth\//;

/**
 * Opções de criação do cliente HTTP.
 */
interface Opcoes {
  baseURL: string;
  armazenamento: ArmazenamentoSessao;
  adapter?: AxiosAdapter;
  /** Em build de release a API precisa ser HTTPS. */
  exigirHttps?: boolean;
}

/**
 * Cria o cliente HTTP da API com autenticação automática e o gerenciador de sessão.
 * Nas rotas que não são de auth, anexa o Bearer; em 401 renova o acesso no máximo uma vez e repete a
 * requisição.
 *
 * @param props - opções de criação.
 * @param props.baseURL - URL base da API.
 * @param props.armazenamento - onde o par de tokens é guardado.
 * @param props.adapter - adaptador HTTP substituto, usado em testes.
 * @param props.exigirHttps - quando true, exige URL https.
 * @returns Objeto com api (cliente autenticado) e sessao (gerenciador de sessão).
 */
export function criarClienteHttp({ baseURL, armazenamento, adapter, exigirHttps = false }: Opcoes) {
  const base = { baseURL, timeout: 20_000, ...(adapter ? { adapter } : {}) };
  // Sem interceptors, para o refresh nunca disparar outro refresh.
  const semAutenticacao = create(base);
  const api = create(base);

  const sessao = criarGerenciadorSessao({
    armazenamento,
    /**
     * Chama o endpoint de refresh sem interceptors e devolve o novo par de tokens.
     *
     * @param refreshToken - refresh token atual, que a API consome nesta chamada.
     * @returns Promise com a nova sessão.
     */
    async renovar(refreshToken) {
      const corpo: RefreshRequest = { refreshToken };
      // Prazo maior: desistir depois que a API já consumiu o token derruba a sessão.
      const { data } = await semAutenticacao.post<AutenticacaoResponse>('/api/auth/refresh', corpo, {
        timeout: 30_000,
      });
      return data;
    },
  });

  /**
   * Garante HTTPS quando exigido (build de release) e devolve a própria configuração.
   *
   * @param config - configuração da requisição.
   * @returns A mesma configuração recebida.
   * @throws Error se exigirHttps e a baseURL não começar com https://.
   */
  function conferirHttps(config: InternalAxiosRequestConfig) {
    if (exigirHttps && !config.baseURL?.startsWith('https://')) {
      throw new Error('Configuração inválida: a versão de produção exige uma API com HTTPS.');
    }
    return config;
  }
  semAutenticacao.interceptors.request.use(conferirHttps);

  api.interceptors.request.use((config) => {
    conferirHttps(config);
    const atual = sessao.obterEstado().sessao;
    if (atual && !ROTA_AUTH.test(config.url ?? '')) {
      config.headers.Authorization = `Bearer ${atual.accessToken}`;
      config.tokenEnviado = atual.accessToken;
      config.geracaoSessao ??= sessao.obterGeracao();
    }
    return config;
  });

  api.interceptors.response.use(undefined, async (erro: unknown) => {
    if (!isAxiosError(erro) || erro.response?.status !== 401) throw erro;
    const config = erro.config;
    if (!config?.tokenEnviado || config.repetido || config.geracaoSessao !== sessao.obterGeracao()) throw erro;

    await sessao.renovarAcesso(config.tokenEnviado);
    config.repetido = true;
    return api(config);
  });

  return { api, sessao };
}
