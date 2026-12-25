import type { StatusOS } from '@/types/api';

/** Chaves do TanStack Query. A primeira posição agrupa o que uma mutação invalida. */
export const chaves = {
  os: {
    listas: ['os', 'lista'] as const,
    /**
     * Chave da lista de OS filtrada por status e busca.
     *
     * @param status - status para filtrar, ou undefined para todas as OS.
     * @param busca - termo digitado na busca.
     * @returns Tupla readonly usada como queryKey.
     */
    lista: (status: StatusOS | undefined, busca: string) => ['os', 'lista', status ?? 'todas', busca] as const,
    /**
     * Chave do detalhe de uma OS.
     *
     * @param id - identificador da OS.
     * @returns Tupla readonly usada como queryKey.
     */
    detalhe: (id: string) => ['os', 'detalhe', id] as const,
  },
  clientes: {
    todos: ['clientes'] as const,
    /**
     * Chave da lista de clientes filtrada pela busca.
     *
     * @param busca - termo digitado na busca.
     * @returns Tupla readonly usada como queryKey.
     */
    lista: (busca: string) => ['clientes', 'lista', busca] as const,
    /**
     * Chave do detalhe de um cliente.
     *
     * @param id - identificador do cliente.
     * @returns Tupla readonly usada como queryKey.
     */
    detalhe: (id: string) => ['clientes', 'detalhe', id] as const,
  },
  veiculos: {
    todos: ['veiculos'] as const,
    /**
     * Chave dos veículos de um cliente.
     *
     * @param clienteId - identificador do cliente dono dos veículos.
     * @returns Tupla readonly usada como queryKey.
     */
    doCliente: (clienteId: string) => ['veiculos', 'cliente', clienteId] as const,
  },
};
