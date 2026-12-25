import { type AxiosAdapter } from 'axios';
import { act, fireEvent, screen, waitFor } from '@testing-library/react-native';
import { router } from 'expo-router';
import { renderRouter } from 'expo-router/testing-library';

import { api, sessao } from '@/services/api';

jest.mock('expo-secure-store', () => {
  let salvo: string | null = JSON.stringify({ accessToken: 'a', refreshToken: 'r' });
  return {
    getItemAsync: async () => salvo,
    setItemAsync: async (_: string, v: string) => void (salvo = v),
    deleteItemAsync: async () => void (salvo = null),
  };
});

/**
 * Cliente de exemplo, usado nas respostas simuladas.
 */
const cliente = { id: 'c1', nome: 'Cliente Exemplo', telefone: '1190000000', documento: '12345678909', criadoEm: '' };
/**
 * Veículo de exemplo, usado nas respostas simuladas.
 */
const veiculo = { id: 'v1', clienteId: 'c1', marca: 'Fiat', modelo: 'Uno', placaOuSerie: 'ABC1D23', ano: 2020, quilometragem: 1 };
/**
 * OS de exemplo, aguardando aprovação, usada nas respostas simuladas.
 */
const ordem = {
  id: 'o1',
  numeroSequencial: 7,
  status: 'AguardandoAprovacao',
  proximosStatus: ['Cancelada'],
  relatoCliente: 'Barulho na suspensão',
  diagnosticoTecnico: null,
  previsaoEntrega: null,
  criadoEm: '2026-12-23T10:00:00-03:00',
  atualizadoEm: '2026-12-23T10:00:00-03:00',
  valorTotal: 0,
  cliente,
  veiculo,
  itens: [],
  checklist: [],
  fotos: [],
};
/**
 * Monta uma página de resultados com os itens informados.
 *
 * @param itens - itens da página.
 * @returns Página com total igual à quantidade de itens.
 */
const pagina = (itens: unknown[]) => ({ itens, pagina: 1, tamanhoPagina: 20, total: itens.length });

/**
 * Adaptador HTTP falso: responde às rotas usadas pelos testes com dados fixos, sem rede.
 *
 * @param config - configuração da requisição.
 * @returns Promise com a resposta simulada.
 */
const adapter: AxiosAdapter = async (config) => {
  const url = config.url ?? '';
  const data =
    url === '/api/os'
      ? pagina([{ ...ordem, clienteNome: cliente.nome, ...veiculo, id: 'o1' }])
      : url === '/api/os/o1'
        ? ordem
        : url === '/api/clientes'
          ? pagina([cliente])
          : url === '/api/clientes/c1'
            ? cliente
            : pagina([veiculo]);
  return { config, data, status: 200, statusText: 'OK', headers: {} };
};

/**
 * Cenário: percorre a fila, a nova OS (passos 1 a 3), os clientes, um cliente, uma OS com as abas e encerra a
 * sessão.
 * Resultado esperado: cada tela mostra o conteúdo esperado e, ao sair, a tela de login aparece.
 * Importa porque cobre a integração entre rotas e a sessão.
 */
it('navega pelas telas e volta ao login ao sair', async () => {
  api.defaults.adapter = adapter;
  await renderRouter('./src/app');

  expect(await screen.findByText('OS 7 · ABC1D23')).toBeTruthy();

  await act(async () => router.push('/nova-os'));
  expect(await screen.findByText('Passo 1 de 3: Cliente')).toBeTruthy();
  await fireEvent.press(await screen.findByRole('button', { name: 'Cliente Cliente Exemplo' }));
  await fireEvent.press(await screen.findByRole('button', { name: 'Veículo Fiat Uno, ABC1D23' }));
  expect(screen.getByText('Passo 3 de 3: Relato')).toBeTruthy();

  await act(async () => router.push('/clientes'));
  expect(await screen.findByRole('button', { name: 'Novo cliente' })).toBeTruthy();
  await act(async () => router.push('/cliente/c1'));
  expect(await screen.findByText('Veículos e equipamentos')).toBeTruthy();

  await act(async () => router.push('/os/o1'));
  expect(await screen.findByText('Barulho na suspensão')).toBeTruthy();
  await fireEvent.press(screen.getByRole('tab', { name: 'Checklist' }));
  expect(screen.getByText('Nenhum item de checklist registrado nesta OS.')).toBeTruthy();
  await fireEvent.press(screen.getByRole('tab', { name: 'Peças/Serviços' }));
  expect(screen.getByRole('button', { name: 'Adicionar item' })).toBeTruthy();
  await fireEvent.press(screen.getByRole('tab', { name: 'Fotos' }));
  expect(screen.getByText('Nenhuma foto registrada nesta OS.')).toBeTruthy();

  await act(async () => sessao.encerrar());
  await waitFor(() => expect(screen.getByRole('button', { name: 'Entrar' })).toBeTruthy());
});
