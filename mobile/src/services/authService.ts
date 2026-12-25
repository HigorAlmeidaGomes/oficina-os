import type { AutenticacaoResponse, LoginRequest } from '@/types/api';

import { api, sessao } from './api';

/**
 * Autentica o usuário na API e persiste a sessão retornada.
 *
 * @param dados - credenciais enviadas ao endpoint de login.
 * @throws Erro do Axios quando a API recusa o login ou a rede falha.
 */
export async function entrar(dados: LoginRequest) {
  const { data } = await api.post<AutenticacaoResponse>('/api/auth/login', dados);
  await sessao.iniciar(data);
}

/**
 * Encerra a sessão local (logout) e limpa o armazenamento.
 *
 * @returns Promise que resolve quando a sessão foi encerrada.
 */
export const sair = () => sessao.encerrar();
