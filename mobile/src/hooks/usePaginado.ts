import { useInfiniteQuery, type QueryKey } from '@tanstack/react-query';

import type { Pagina } from '@/types/api';

/**
 * Consulta paginada infinita. Carrega a próxima página quando há mais itens e remove repetidos pelo id.
 *
 * @param queryKey - chave de cache da consulta.
 * @param buscar - função que busca uma página pelo número.
 * @returns Resultado do useInfiniteQuery; data traz os itens sem repetição.
 */
export function usePaginado<T extends { id: string }>(
  queryKey: QueryKey,
  buscar: (pagina: number) => Promise<Pagina<T>>,
) {
  return useInfiniteQuery({
    queryKey,
    queryFn: ({ pageParam }) => buscar(pageParam),
    initialPageParam: 1,
    getNextPageParam: (ultima) =>
      ultima.pagina * ultima.tamanhoPagina < ultima.total ? ultima.pagina + 1 : undefined,
    // Uma inclusão entre duas páginas pode repetir um registro.
    select: (dados) => [...new Map(dados.pages.flatMap((p) => p.itens).map((i) => [i.id, i])).values()],
  });
}

/**
 * Tipo do retorno de usePaginado para o tipo de item T.
 */
export type ResultadoPaginado<T extends { id: string }> = ReturnType<typeof usePaginado<T>>;
