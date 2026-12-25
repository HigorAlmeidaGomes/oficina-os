import { sessaoStorage } from '@/storage/sessaoStorage';

import { criarClienteHttp } from './cliente-http';

// O Expo só embute a variável quando ela é lida assim, por extenso.
const baseURL = process.env.EXPO_PUBLIC_API_URL || 'http://localhost:5080';

/**
 * Cliente HTTP autenticado da API e gerenciador de sessão, criados uma vez para todo o app.
 */
export const { api, sessao } = criarClienteHttp({
  baseURL,
  armazenamento: sessaoStorage,
  exigirHttps: !__DEV__,
});
