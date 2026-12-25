import { sessao } from '@/services/api';
import { chaves } from '@/services/chaves';
import { queryClient } from '@/services/queryClient';
import type { AutenticacaoResponse } from '@/types/api';

jest.mock('expo-secure-store', () => ({
  getItemAsync: async () => null,
  setItemAsync: async () => {},
  deleteItemAsync: async () => {},
}));

/**
 * Cenário: sessão iniciada e um dado de cliente no cache.
 * Resultado esperado: ao encerrar a sessão, o dado some e o cache fica vazio.
 * Importa para que nenhum dado de um usuário chegue ao próximo.
 */
it('sair limpa o cache do TanStack Query', async () => {
  await sessao.iniciar({ accessToken: 'a', refreshToken: 'r' } as AutenticacaoResponse);
  queryClient.setQueryData(chaves.clientes.detalhe('c1'), { nome: 'Cliente Exemplo' });

  await sessao.encerrar();

  expect(queryClient.getQueryData(chaves.clientes.detalhe('c1'))).toBeUndefined();
  expect(queryClient.getQueryCache().getAll()).toHaveLength(0);
});
