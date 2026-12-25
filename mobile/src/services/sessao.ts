import { isAxiosError } from 'axios';

import type { ArmazenamentoSessao } from '@/storage/sessaoStorage';
import type { AutenticacaoResponse } from '@/types/api';

/**
 * Estado observável da sessão.
 */
export interface EstadoSessao {
  /**
   * true depois que o estado inicial foi definido (leitura do armazenamento, login ou logout).
   */
  carregada: boolean;
  /**
   * Sessão atual, ou null quando não há usuário autenticado.
   */
  sessao: AutenticacaoResponse | null;
}

/**
 * Erro lançado quando a sessão foi encerrada no meio de uma operação.
 */
export class SessaoEncerradaError extends Error {
  /**
   * Cria o erro com a mensagem padrão em português.
   */
  constructor() {
    super('Sessão encerrada. Entre novamente.');
  }
}

/**
 * Dependências injetadas no gerenciador de sessão.
 */
interface Dependencias {
  armazenamento: ArmazenamentoSessao;
  /**
   * Troca o refresh token por um novo par de tokens na API.
   *
   * @param refreshToken - refresh token consumido pela API.
   * @returns Promise com a nova sessão.
   */
  renovar(refreshToken: string): Promise<AutenticacaoResponse>;
}

/**
 * Dono da sessão. O refresh token é de uso único (duas renovações com o mesmo token revogam a sessão),
 * por isso há no máximo uma renovação em andamento e o novo par é persistido antes de ser usado.
 *
 * @param props - dependências do gerenciador.
 * @param props.armazenamento - onde a sessão é guardada.
 * @param props.renovar - chamada à API que renova o par de tokens.
 * @returns Objeto com obterEstado, obterGeracao, assinar, carregar, iniciar, encerrar e renovarAcesso.
 */
export function criarGerenciadorSessao({ armazenamento, renovar }: Dependencias) {
  let estado: EstadoSessao = { carregada: false, sessao: null };
  // Muda a cada login ou logout, para descartar o resultado de uma renovação da sessão anterior.
  let geracao = 0;
  let renovacao: Promise<AutenticacaoResponse> | null = null;
  let fila: Promise<unknown> = Promise.resolve();
  const ouvintes = new Set<() => void>();

  /**
   * Atualiza o estado interno e notifica todos os ouvintes assinados.
   *
   * @param sessao - nova sessão, ou null para logout.
   */
  function publicar(sessao: AutenticacaoResponse | null) {
    estado = { carregada: true, sessao };
    ouvintes.forEach((ouvinte) => ouvinte());
  }

  /**
   * Serializa gravações e exclusões, para um logout não ser desfeito por uma gravação atrasada.
   *
   * @param operacao - operação de escrita ou exclusão a executar após as anteriores.
   * @returns Promise com o resultado da operação; rejeita se ela falhar.
   */
  function enfileirar(operacao: () => Promise<void>) {
    const resultado = fila.then(operacao);
    fila = resultado.catch(() => undefined);
    return resultado;
  }

  /**
   * Encerra a sessão local: invalida renovações em andamento, publica sessão nula e apaga o armazenamento.
   * Falhas ao apagar são ignoradas.
   */
  async function encerrar() {
    geracao++;
    renovacao = null;
    publicar(null);
    await enfileirar(() => armazenamento.apagar()).catch(() => undefined);
  }

  /**
   * Executa a renovação: chama a API, persiste o novo par e publica a sessão.
   * Se o 401 indicar sessão morta, encerra a sessão; se ela mudou durante a chamada, lança
   * SessaoEncerradaError.
   *
   * @param refreshToken - refresh token consumido nesta renovação.
   * @returns Promise com a nova sessão.
   * @throws SessaoEncerradaError se a sessão mudou durante a renovação; nas demais falhas, o erro original da
   *     API.
   */
  async function executarRenovacao(refreshToken: string) {
    const inicio = geracao;
    let nova: AutenticacaoResponse;
    try {
      nova = await renovar(refreshToken);
    } catch (erro) {
      // Só o 401 significa sessão morta. Rede, 429 e 5xx são passageiros.
      if (isAxiosError(erro) && erro.response?.status === 401 && inicio === geracao) await encerrar();
      throw erro;
    }
    if (inicio !== geracao) throw new SessaoEncerradaError();

    try {
      await enfileirar(() => armazenamento.gravar(nova));
    } catch {
      // O par antigo já foi consumido: melhor apagar do que reutilizá-lo depois.
      await enfileirar(() => armazenamento.apagar()).catch(() => undefined);
    }
    if (inicio !== geracao) throw new SessaoEncerradaError();

    publicar(nova);
    return nova;
  }

  return {
    /**
     * Devolve o estado atual da sessão.
     *
     * @returns O EstadoSessao atual.
     */
    obterEstado: () => estado,
    /**
     * Devolve a geração atual da sessão. Muda a cada login ou logout.
     *
     * @returns Número da geração atual.
     */
    obterGeracao: () => geracao,
    /**
     * Registra um ouvinte chamado a cada mudança de estado.
     *
     * @param ouvinte - função chamada sem argumentos ao mudar o estado.
     * @returns Função que remove o ouvinte.
     */
    assinar(ouvinte: () => void) {
      ouvintes.add(ouvinte);
      return () => {
        ouvintes.delete(ouvinte);
      };
    },
    /**
     * Lê a sessão salva no armazenamento e a publica, se nenhum login ou logout ocorreu enquanto isso.
     * Erro de leitura vira sessão nula.
     */
    async carregar() {
      const inicio = geracao;
      const salva = await armazenamento.ler().catch(() => null);
      if (inicio === geracao) publicar(salva);
    },
    /**
     * Inicia uma nova sessão após o login: nova geração, grava o par na fila de escrita e publica.
     *
     * @param sessao - par de tokens devolvido pelo login.
     */
    async iniciar(sessao: AutenticacaoResponse) {
      geracao++;
      renovacao = null;
      await enfileirar(() => armazenamento.gravar(sessao));
      publicar(sessao);
    },
    encerrar,
    /**
     * Devolve um access token diferente do rejeitado, renovando no máximo uma vez.
     *
     * @param tokenRejeitado - access token que a API recusou com 401.
     * @returns Promise com um access token válido.
     * @throws SessaoEncerradaError se não há sessão ativa; se a renovação falhar, o erro dela.
     */
    async renovarAcesso(tokenRejeitado: string): Promise<string> {
      const atual = estado.sessao;
      if (!atual) throw new SessaoEncerradaError();
      if (atual.accessToken !== tokenRejeitado) return atual.accessToken;

      if (!renovacao) {
        const nova = executarRenovacao(atual.refreshToken).finally(() => {
          if (renovacao === nova) renovacao = null;
        });
        renovacao = nova;
      }
      return (await renovacao).accessToken;
    },
  };
}

/**
 * Tipo do gerenciador de sessão, derivado de criarGerenciadorSessao.
 */
export type GerenciadorSessao = ReturnType<typeof criarGerenciadorSessao>;
