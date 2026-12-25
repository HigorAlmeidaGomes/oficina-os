import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { act, fireEvent, render, screen, waitFor } from '@testing-library/react-native';
import { AxiosError, type AxiosAdapter, type InternalAxiosRequestConfig } from 'axios';
import { useState } from 'react';

import { ItensTab } from '@/components/os/ItensTab';
import { ResumoTab } from '@/components/os/ResumoTab';
import { api } from '@/services/api';
import { chaves } from '@/services/chaves';
import type { OrdemDetalhe } from '@/types/api';

jest.mock('expo-secure-store', () => ({}));

/**
 * OS de exemplo usada pelos testes: status EmExecucao, com diagnóstico 'Coxim' e sem itens.
 */
const ordem = {
  id: 'o1',
  numeroSequencial: 7,
  status: 'EmExecucao',
  proximosStatus: ['Concluida', 'Cancelada'],
  relatoCliente: 'Barulho na suspensão',
  diagnosticoTecnico: 'Coxim',
  previsaoEntrega: '2027-01-05T21:00:00+00:00',
  criadoEm: '2026-12-23T10:00:00+00:00',
  atualizadoEm: '2026-12-23T10:00:00+00:00',
  valorTotal: 0,
  cliente: { id: 'c1', nome: 'Cliente Exemplo', telefone: '1190000000', documento: '12345678909', criadoEm: '' },
  veiculo: { id: 'v1', clienteId: 'c1', marca: 'Fiat', modelo: 'Uno', placaOuSerie: 'ABC1D23', ano: 2020, quilometragem: 1 },
  itens: [],
  checklist: [],
  fotos: [],
} satisfies OrdemDetalhe;

/**
 * Monta uma resposta HTTP 200 no formato do adaptador do Axios.
 *
 * @param config - configuração da requisição.
 * @param data - corpo da resposta.
 * @returns Objeto de resposta com status 200.
 */
const ok = (config: InternalAxiosRequestConfig, data: unknown) => ({
  config,
  data,
  status: 200,
  statusText: 'OK',
  headers: {},
});

/**
 * QueryClient criados pelos testes, para limpar o cache depois de cada um.
 */
const clientes: QueryClient[] = [];
/**
 * Depois de cada teste, limpa o cache de todos os QueryClient criados por montar().
 * Importa para que um teste não herde dados do anterior.
 */
afterEach(() => clientes.splice(0).forEach((c) => c.clear()));

/**
 * Renderiza o componente dentro de um QueryClient próprio, com mutações que não saem do cache, e o guarda
 * para limpeza.
 *
 * @param filho - elemento React a renderizar.
 * @returns Promise com o QueryClient usado.
 */
async function montar(filho: React.ReactElement) {
  const cliente = new QueryClient({ defaultOptions: { mutations: { gcTime: Infinity } } });
  clientes.push(cliente);
  await render(<QueryClientProvider client={cliente}>{filho}</QueryClientProvider>);
  return cliente;
}

/**
 * Envolve ResumoTab com o estado de rascunho, como a tela real faz.
 *
 * @returns Elemento ResumoTab com a OS de exemplo.
 */
function Resumo() {
  const [rascunho, setRascunho] = useState<string | null>(null);
  return <ResumoTab ordem={ordem} rascunho={rascunho} onRascunho={setRascunho} />;
}

/**
 * Busca um botão pelo nome acessível.
 *
 * @param name - nome acessível do botão.
 * @returns Elemento do botão encontrado.
 */
const botao = (name: string) => screen.getByRole('button', { name });
/**
 * Busca o campo de diagnóstico técnico.
 *
 * @returns Elemento do campo de texto.
 */
const campo = () => screen.getByLabelText('Diagnóstico técnico');

/**
 * Cenário: o diagnóstico é editado e não salvo.
 * Resultado esperado: o status fica bloqueado, com aviso, até o rascunho ser descartado; depois disso o campo
 * volta ao valor original e nenhuma requisição é enviada.
 * Importa porque o status não pode mudar com texto não salvo.
 */
it('diagnóstico não salvo bloqueia o status até descartar', async () => {
  const adapter = jest.fn<ReturnType<AxiosAdapter>, Parameters<AxiosAdapter>>();
  api.defaults.adapter = adapter;
  await montar(<Resumo />);
  expect(botao('Concluir serviço')).toBeEnabled();

  await fireEvent.changeText(campo(), 'Coxim e bieleta');

  expect(screen.getByText('Salve ou descarte o diagnóstico antes de mudar o status.')).toBeTruthy();
  expect(botao('Concluir serviço')).toBeDisabled();
  expect(botao('Cancelar OS')).toBeDisabled();

  await fireEvent.press(botao('Descartar alterações'));
  expect(botao('Concluir serviço')).toBeEnabled();
  expect(campo().props.value).toBe('Coxim');
  expect(adapter).not.toHaveBeenCalled();
});

/**
 * Cenário: salvar o diagnóstico com a API lenta.
 * Resultado esperado: o corpo do PUT mantém relato e previsão da OS; enquanto envia, o campo fica não
 * editável e o status bloqueado; ao responder, a edição volta.
 */
it('PUT preserva relato e previsão e trava a edição enquanto envia', async () => {
  /**
   * Resposta pendente da API falsa. O teste a chama depois para concluir a requisição.
   */
  let responder = () => {};
  let corpo: unknown;
  api.defaults.adapter = (config) =>
    new Promise((resolve) => {
      corpo = JSON.parse(config.data as string);
      responder = () => resolve(ok(config, { ...ordem, diagnosticoTecnico: 'Bieleta' }));
    });
  await montar(<Resumo />);

  await fireEvent.changeText(campo(), 'Bieleta');
  await fireEvent.press(botao('Salvar diagnóstico'));

  await waitFor(() => expect(campo().props.editable).toBe(false));
  expect(botao('Concluir serviço')).toBeDisabled();
  expect(corpo).toEqual({
    relatoCliente: 'Barulho na suspensão',
    diagnosticoTecnico: 'Bieleta',
    previsaoEntrega: '2027-01-05T21:00:00+00:00',
  });
  await act(async () => responder());
  await waitFor(() => expect(campo().props.editable).toBe(true));
});

/**
 * Cenário: adicionar item e a rede cair sem resposta.
 * Resultado esperado: aparece o aviso para conferir a lista, o detalhe da OS é recarregado e o texto digitado
 * permanece.
 * Importa porque o item pode ter sido gravado no servidor.
 */
it('falha de rede ao adicionar item recarrega a OS e pede para conferir a lista', async () => {
  /**
   * Rejeita a requisição pendente com erro de timeout, simulando queda no meio do envio.
   */
  let falhar = () => {};
  api.defaults.adapter = (config) =>
    new Promise((_, reject) => {
      falhar = () => reject(new AxiosError('timeout', 'ECONNABORTED', config));
    });
  const cliente = await montar(<ItensTab ordem={ordem} />);
  const invalidar = jest.spyOn(cliente, 'invalidateQueries');

  await fireEvent.changeText(screen.getByLabelText('Descrição'), 'Coxim');
  await fireEvent.changeText(screen.getByLabelText('Valor unitário (R$)'), '120,50');
  await fireEvent.press(botao('Adicionar item'));
  await waitFor(() => expect(screen.getByLabelText('Descrição').props.editable).toBe(false));
  await act(async () => falhar());

  expect(await screen.findByText(/Confira a lista antes de reenviar/)).toBeTruthy();
  expect(invalidar).toHaveBeenCalledWith({ queryKey: chaves.os.detalhe('o1') });
  expect(screen.getByLabelText('Descrição').props.value).toBe('Coxim');
});

/**
 * Cenário: quantidade 1.250 (ambígua) com valor 10.
 * Resultado esperado: aparece a mensagem para usar vírgula ou digitar sem ponto, e nenhuma requisição é
 * enviada.
 */
it('não envia quantidade ambígua', async () => {
  const adapter = jest.fn<ReturnType<AxiosAdapter>, Parameters<AxiosAdapter>>();
  api.defaults.adapter = adapter;
  await montar(<ItensTab ordem={ordem} />);

  await fireEvent.changeText(screen.getByLabelText('Quantidade'), '1.250');
  await fireEvent.changeText(screen.getByLabelText('Valor unitário (R$)'), '10');
  await fireEvent.press(botao('Adicionar item'));

  expect(screen.getByText('Use vírgula para decimais (1,250) ou digite sem ponto (1250).')).toBeTruthy();
  expect(adapter).not.toHaveBeenCalled();
});
