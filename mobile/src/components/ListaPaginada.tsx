import type { ReactElement } from 'react';
import { ActivityIndicator, FlatList, RefreshControl, StyleSheet, View } from 'react-native';

import type { ResultadoPaginado } from '@/hooks/usePaginado';
import { useCores } from '@/theme';
import { interpretarErro } from '@/utils/problemDetails';

import { Aviso, Carregando, FalhaCarregamento, Vazio } from './Estados';

/**
 * Propriedades da lista paginada. T é o tipo de cada item, com id.
 */
interface Props<T extends { id: string }> {
  /**
   * Resultado de usePaginado, com os itens e o estado da busca.
   */
  consulta: ResultadoPaginado<T>;
  /**
   * Mensagem exibida quando a lista não tem itens.
   */
  vazio: string;
  /**
   * Função que desenha cada item.
   */
  renderizar: (item: T) => ReactElement;
  /**
   * Elemento exibido acima da lista. Opcional.
   */
  cabecalho?: ReactElement;
}

/**
 * Lista com rolagem infinita, atualização por arrastar e estados de carregamento, vazio e erro.
 *
 * @param props - propriedades da lista.
 * @param props.consulta - resultado de usePaginado.
 * @param props.vazio - mensagem para lista vazia.
 * @param props.renderizar - função que desenha cada item.
 * @param props.cabecalho - elemento acima da lista, se houver.
 * @returns FlatList com os itens e os estados.
 */
export function ListaPaginada<T extends { id: string }>({ consulta, vazio, renderizar, cabecalho }: Props<T>) {
  const cores = useCores();
  const { data, error, isPending, isRefetching, isFetchingNextPage, hasNextPage, fetchNextPage, refetch } = consulta;
  const itens = data ?? [];

  return (
    <FlatList
      data={itens}
      keyExtractor={(item) => item.id}
      renderItem={({ item }) => renderizar(item)}
      contentContainerStyle={estilos.conteudo}
      keyboardShouldPersistTaps="handled"
      ListHeaderComponent={
        <View style={estilos.cabecalho}>
          {cabecalho}
          {error && itens.length > 0 ? <Aviso erro mensagem={interpretarErro(error).mensagem} /> : null}
        </View>
      }
      ListEmptyComponent={
        isPending ? (
          <Carregando />
        ) : error ? (
          <FalhaCarregamento erro={error} onTentar={() => void refetch()} />
        ) : (
          <Vazio mensagem={vazio} />
        )
      }
      ListFooterComponent={isFetchingNextPage ? <ActivityIndicator color={cores.primaria} /> : undefined}
      onEndReachedThreshold={0.4}
      onEndReached={() => {
        if (hasNextPage && !isFetchingNextPage && !error) void fetchNextPage();
      }}
      refreshControl={
        <RefreshControl
          refreshing={isRefetching && !isFetchingNextPage}
          onRefresh={() => void refetch()}
          tintColor={cores.primaria}
          colors={[cores.primaria]}
        />
      }
    />
  );
}

const estilos = StyleSheet.create({
  conteudo: { padding: 16, gap: 10 },
  cabecalho: { gap: 10 },
});
