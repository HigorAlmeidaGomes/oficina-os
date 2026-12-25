import { act, screen } from '@testing-library/react-native';
import { router } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';

import { api } from '@/services/api';
import { queryClient } from '@/services/queryClient';

jest.mock('expo-secure-store', () => ({
  getItemAsync: async () => null,
  setItemAsync: async () => {},
  deleteItemAsync: async () => {},
}));

/**
 * Cenário: sem sessão, abrir /os/o1 leva à tela de login; ir para /clientes continua no login.
 * Resultado esperado: os botões de tela protegida não aparecem e a API não é chamada.
 * Importa porque rotas protegidas não podem disparar requisições sem sessão.
 */
it('sem sessão, rota protegida leva ao login e não chama a API', async () => {
  const adapter = jest.fn();
  api.defaults.adapter = adapter;
  await renderRouter('./src/app', { initialUrl: '/os/o1' });

  expect(await screen.findByRole('button', { name: 'Entrar' })).toBeTruthy();
  await act(async () => router.push('/clientes'));
  expect(screen.getByRole('button', { name: 'Entrar' })).toBeTruthy();
  expect(screen.queryByRole('button', { name: 'Novo cliente' })).toBeNull();
  expect(adapter).not.toHaveBeenCalled();
  queryClient.clear();
});
