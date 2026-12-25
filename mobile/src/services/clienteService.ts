import type { Cliente, ClienteRequest, Pagina } from '@/types/api';

import { api } from './api';

/**
 * Itens por página nas listagens de clientes.
 */
export const TAMANHO_PAGINA = 20;

/**
 * Lista paginada de clientes, com busca opcional.
 *
 * @param busca - termo de busca; vazio não é enviado.
 * @param pagina - número da página solicitada.
 * @returns Promise com a página de clientes.
 */
export async function listarClientes(busca: string, pagina: number) {
  const { data } = await api.get<Pagina<Cliente>>('/api/clientes', {
    params: { busca: busca || undefined, pagina, tamanhoPagina: TAMANHO_PAGINA },
  });
  return data;
}

/**
 * Busca os dados de um cliente pelo identificador.
 *
 * @param id - identificador do cliente.
 * @returns Promise com o cliente.
 */
export async function obterCliente(id: string) {
  const { data } = await api.get<Cliente>(`/api/clientes/${id}`);
  return data;
}

/**
 * Cadastra um novo cliente.
 *
 * @param dados - dados do cliente, conforme ClienteRequest.
 * @returns Promise com o cliente criado.
 */
export async function criarCliente(dados: ClienteRequest) {
  const { data } = await api.post<Cliente>('/api/clientes', dados);
  return data;
}
