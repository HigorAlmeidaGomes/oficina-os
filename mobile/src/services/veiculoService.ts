import type { Pagina, Veiculo, VeiculoRequest } from '@/types/api';

import { api } from './api';

/**
 * Lista paginada dos veículos de um cliente, com busca opcional. Tamanho de página fixo em 20.
 *
 * @param clienteId - identificador do cliente dono dos veículos.
 * @param busca - termo de busca; vazio não é enviado.
 * @param pagina - número da página solicitada.
 * @returns Promise com a página de veículos.
 */
export async function listarVeiculos(clienteId: string, busca: string, pagina: number) {
  const { data } = await api.get<Pagina<Veiculo>>('/api/veiculos', {
    params: { clienteId, busca: busca || undefined, pagina, tamanhoPagina: 20 },
  });
  return data;
}

/**
 * Cadastra um novo veículo.
 *
 * @param dados - dados do veículo, conforme VeiculoRequest.
 * @returns Promise com o veículo criado.
 */
export async function criarVeiculo(dados: VeiculoRequest) {
  const { data } = await api.post<Veiculo>('/api/veiculos', dados);
  return data;
}
