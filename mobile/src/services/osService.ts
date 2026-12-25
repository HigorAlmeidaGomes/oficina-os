import type {
  AbrirOrdemRequest,
  AdicionarItemRequest,
  AlterarStatusRequest,
  AtualizarOrdemRequest,
  ItemAdicionadoResponse,
  OrdemDetalhe,
  OrdemResumo,
  Pagina,
  StatusOS,
} from '@/types/api';

import { api } from './api';

/**
 * Lista paginada de OS, filtrada por status e busca. Tamanho de página fixo em 20.
 *
 * @param status - status para filtrar, ou undefined para todas.
 * @param busca - termo de busca; vazio não é enviado.
 * @param pagina - número da página solicitada.
 * @returns Promise com a página de resumos de OS.
 */
export async function listarOrdens(status: StatusOS | undefined, busca: string, pagina: number) {
  const { data } = await api.get<Pagina<OrdemResumo>>('/api/os', {
    params: { status, busca: busca || undefined, pagina, tamanhoPagina: 20 },
  });
  return data;
}

/**
 * Busca o detalhe de uma OS.
 *
 * @param id - identificador da OS.
 * @returns Promise com o detalhe da OS.
 */
export async function obterOrdem(id: string) {
  const { data } = await api.get<OrdemDetalhe>(`/api/os/${id}`);
  return data;
}

/**
 * Abre uma nova OS.
 *
 * @param dados - dados de abertura, conforme AbrirOrdemRequest.
 * @returns Promise com o detalhe da OS criada.
 */
export async function abrirOrdem(dados: AbrirOrdemRequest) {
  const { data } = await api.post<OrdemDetalhe>('/api/os', dados);
  return data;
}

/**
 * Atualiza os dados de uma OS existente (PUT). Substitui tudo: envie sempre relato, diagnóstico e previsão,
 * pois campo nulo é apagado.
 *
 * @param id - identificador da OS.
 * @param dados - dados atualizados, conforme AtualizarOrdemRequest.
 * @returns Promise com o detalhe atualizado.
 */
export async function atualizarOrdem(id: string, dados: AtualizarOrdemRequest) {
  const { data } = await api.put<OrdemDetalhe>(`/api/os/${id}`, dados);
  return data;
}

/**
 * Adiciona um item a uma OS.
 *
 * @param id - identificador da OS.
 * @param dados - item a adicionar, conforme AdicionarItemRequest.
 * @returns Promise com a resposta de item adicionado.
 */
export async function adicionarItem(id: string, dados: AdicionarItemRequest) {
  const { data } = await api.post<ItemAdicionadoResponse>(`/api/os/${id}/itens`, dados);
  return data;
}

/**
 * Altera o status de uma OS (PATCH). As regras de transição de status são aplicadas pela API.
 *
 * @param id - identificador da OS.
 * @param status - novo status desejado.
 * @returns Promise com o detalhe da OS atualizado.
 */
export async function alterarStatus(id: string, status: StatusOS) {
  const corpo: AlterarStatusRequest = { status };
  const { data } = await api.patch<OrdemDetalhe>(`/api/os/${id}/status`, corpo);
  return data;
}
