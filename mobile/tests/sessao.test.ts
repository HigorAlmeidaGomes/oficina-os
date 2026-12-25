import { AxiosError, type AxiosAdapter, type InternalAxiosRequestConfig } from 'axios';

import { criarClienteHttp } from '@/services/cliente-http';
import type { AutenticacaoResponse } from '@/types/api';

jest.mock('expo-secure-store', () => ({}));

/**
 * Cria um par de tokens de exemplo, numerado: acesso-n e refresh-n.
 *
 * @param n - número do par.
 * @returns Par de tokens de teste.
 */
const par = (n: number) => ({ accessToken: `acesso-${n}`, refreshToken: `refresh-${n}` }) as AutenticacaoResponse;

/**
 * Responde como o adaptador do Axios: resolve para 2xx e rejeita com AxiosError para os demais status.
 *
 * @param config - configuração da requisição.
 * @param status - código HTTP da resposta.
 * @param data - corpo da resposta. Padrão objeto vazio.
 * @returns Promise resolvida ou rejeitada.
 */
function responder(config: InternalAxiosRequestConfig, status: number, data: unknown = {}) {
  const resposta = { config, status, data, headers: {}, statusText: '' };
  if (status < 300) return Promise.resolve(resposta);
  return Promise.reject(new AxiosError('erro', String(status), config, {}, resposta));
}

/**
 * Simula queda de rede: a requisição falha sem resposta.
 *
 * @param config - configuração da requisição.
 * @returns Promise rejeitada com erro de rede.
 */
const redeForaDoAr = (config: InternalAxiosRequestConfig) =>
  Promise.reject(new AxiosError('Network Error', 'ERR_NETWORK', config));

/**
 * API falsa: só o par mais novo é aceito. `refresh` decide o que a renovação responde.
 *
 * @param refresh - resposta da renovação para cada requisição de refresh.
 * @returns Cliente criado, armazenamento simulado, chamadas registradas, eventos e a função salva(), que lê a
 *     sessão gravada.
 */
async function montar(refresh: (config: InternalAxiosRequestConfig) => ReturnType<AxiosAdapter>) {
  let salva: AutenticacaoResponse | null = par(1);
  const eventos: string[] = [];
  const armazenamento = {
    ler: jest.fn(async () => salva),
    gravar: jest.fn(async (s: AutenticacaoResponse) => {
      salva = s;
      eventos.push(`gravou ${s.accessToken}`);
    }),
    apagar: jest.fn(async () => {
      salva = null;
    }),
  };
  const chamadas = { refresh: [] as string[], api: [] as string[] };
  /**
   * Adaptador falso: encaminha as renovações para refresh e aceita só o acesso-2 nas demais chamadas.
   *
   * @param config - configuração da requisição.
   * @returns Promise da resposta simulada.
   */
  const adapter: AxiosAdapter = (config) => {
    if (config.url === '/api/auth/refresh') {
      chamadas.refresh.push(JSON.parse(config.data as string).refreshToken as string);
      return refresh(config);
    }
    const token = String(config.headers.Authorization ?? '');
    chamadas.api.push(token);
    eventos.push(`chamou ${token}`);
    return responder(config, token === 'Bearer acesso-2' ? 200 : 401);
  };
  const cliente = criarClienteHttp({ baseURL: 'http://api.teste', armazenamento, adapter });
  await cliente.sessao.carregar();
  return { ...cliente, armazenamento, chamadas, eventos, salva: () => salva };
}

/**
 * Cenário: três chamadas simultâneas recebem 401 com acesso-1.
 * Resultado esperado: há um único refresh (refresh-1); as três repetem com acesso-2; o novo par é gravado
 * antes da repetição.
 * Importa porque o refresh token é de uso único.
 */
it('renova uma única vez para várias chamadas com 401 e persiste antes de repetir', async () => {
  const t = await montar((config) => responder(config, 200, par(2)));

  const respostas = await Promise.all([t.api.get('/api/os'), t.api.get('/api/clientes'), t.api.get('/api/veiculos')]);

  expect(respostas.map((r) => r.status)).toEqual([200, 200, 200]);
  expect(t.chamadas.refresh).toEqual(['refresh-1']);
  expect(t.salva()).toEqual(par(2));
  expect(t.eventos.indexOf('gravou acesso-2')).toBeLessThan(t.eventos.indexOf('chamou Bearer acesso-2'));
});

/**
 * Cenário: renovarAcesso é chamado com acesso-1 depois que a sessão já está em acesso-2.
 * Resultado esperado: devolve acesso-2 sem novo refresh.
 * Importa para não gastar o refresh token duas vezes.
 */
it('401 atrasado de token antigo repete com o atual, sem novo refresh', async () => {
  const t = await montar((config) => responder(config, 200, par(2)));
  await t.api.get('/api/os');

  await expect(t.sessao.renovarAcesso('acesso-1')).resolves.toBe('acesso-2');
  expect(t.chamadas.refresh).toHaveLength(1);
});

/**
 * Cenário: o refresh falha por rede, 429 ou 500.
 * Resultado esperado: a chamada original é rejeitada, a sessão é mantida, nada é apagado e uma nova tentativa
 * é possível.
 * Importa porque só o 401 significa sessão morta.
 */
it.each([
  ['falha de rede', redeForaDoAr],
  ['429', (config: InternalAxiosRequestConfig) => responder(config, 429)],
  ['500', (config: InternalAxiosRequestConfig) => responder(config, 500)],
])('%s no refresh mantém a sessão e permite tentar de novo', async (_nome, refresh) => {
  const t = await montar(refresh);

  await expect(t.api.get('/api/os')).rejects.toBeInstanceOf(AxiosError);

  expect(t.sessao.obterEstado().sessao).toEqual(par(1));
  expect(t.armazenamento.apagar).not.toHaveBeenCalled();
  await expect(t.api.get('/api/os')).rejects.toBeInstanceOf(AxiosError);
  expect(t.chamadas.refresh).toHaveLength(2);
});

/**
 * Cenário: o refresh responde 401.
 * Resultado esperado: a sessão fica nula no estado e no armazenamento.
 */
it('401 no refresh apaga a sessão', async () => {
  const t = await montar((config) => responder(config, 401));

  await expect(t.api.get('/api/os')).rejects.toBeInstanceOf(AxiosError);

  expect(t.sessao.obterEstado().sessao).toBeNull();
  expect(t.salva()).toBeNull();
});

/**
 * Cenário: o refresh devolve acesso-3, que a API também recusa.
 * Resultado esperado: a chamada é repetida uma única vez, sem novo refresh, e rejeita.
 */
it('repete a chamada uma vez só', async () => {
  const t = await montar((config) => responder(config, 200, par(3)));

  await expect(t.api.get('/api/os')).rejects.toBeInstanceOf(AxiosError);

  expect(t.chamadas.api).toEqual(['Bearer acesso-1', 'Bearer acesso-3']);
  expect(t.chamadas.refresh).toHaveLength(1);
});

/**
 * Cenário: o login recebe 401.
 * Resultado esperado: a chamada rejeita e nenhum refresh é disparado.
 */
it('não tenta refresh nas rotas de autenticação', async () => {
  const t = await montar((config) => responder(config, 200, par(2)));
  t.api.defaults.adapter = (config) => responder(config, 401);

  await expect(t.api.post('/api/auth/login', {})).rejects.toBeInstanceOf(AxiosError);
  expect(t.chamadas.refresh).toHaveLength(0);
});

/**
 * Cenário: o logout acontece enquanto o refresh está em andamento.
 * Resultado esperado: a chamada rejeita com 'Sessão encerrada' e a sessão continua nula, mesmo com a
 * renovação concluída depois.
 * Importa porque um refresh atrasado não pode reabrir a sessão.
 */
it('logout durante a renovação não recria a sessão', async () => {
  /**
   * Libera a renovação pausada, para o teste continuar.
   */
  let liberar = () => {};
  const espera = new Promise<void>((resolve) => (liberar = resolve));
  const t = await montar(async (config) => {
    await espera;
    return responder(config, 200, par(2));
  });

  const chamada = t.api.get('/api/os');
  const falha = expect(chamada).rejects.toThrow('Sessão encerrada');
  await new Promise((resolve) => setTimeout(resolve, 0));
  await t.sessao.encerrar();
  liberar();
  await falha;

  expect(t.sessao.obterEstado().sessao).toBeNull();
  expect(t.salva()).toBeNull();
});

/**
 * Cenário: exigirHttps ativo com baseURL em http.
 * Resultado esperado: a requisição é rejeitada com erro que menciona HTTPS.
 */
it('em release, recusa API sem HTTPS', async () => {
  const armazenamento = { ler: async () => null, gravar: async () => {}, apagar: async () => {} };
  const { api } = criarClienteHttp({ baseURL: 'http://api.teste', armazenamento, exigirHttps: true });

  await expect(api.post('/api/auth/login', {})).rejects.toThrow('HTTPS');
});
