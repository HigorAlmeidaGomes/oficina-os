import { useState } from 'react';

import { useDebounce } from '@/hooks/useDebounce';
import { usePaginado } from '@/hooks/usePaginado';
import { chaves } from '@/services/chaves';
import { listarClientes } from '@/services/clienteService';
import type { Cliente } from '@/types/api';
import { formatarDocumento } from '@/utils/formato';

import { Botao } from './Botao';
import { Campo } from './Campo';
import { Cartao } from './Cartao';
import { Carregando, FalhaCarregamento, Vazio } from './Estados';
import { Texto } from './Texto';

/**
 * Cartão de um cliente, com nome, documento formatado e telefone.
 *
 * @param props - propriedades do cartão.
 * @param props.cliente - cliente a exibir.
 * @param props.onPress - ação ao tocar.
 * @returns Cartão tocável.
 */
export function CartaoCliente({ cliente, onPress }: { cliente: Cliente; onPress: () => void }) {
  return (
    <Cartao onPress={onPress} rotulo={`Cliente ${cliente.nome}`}>
      <Texto tipo="subtitulo">{cliente.nome}</Texto>
      <Texto tipo="suave">
        {formatarDocumento(cliente.documento)} · {cliente.telefone}
      </Texto>
    </Cartao>
  );
}

/**
 * Busca usada dentro de um formulário rolável, por isso pagina por botão.
 *
 * @param props - propriedades do seletor.
 * @param props.onSelecionar - chamada com o cliente escolhido.
 * @returns Campo de busca, resultados e botão Carregar mais.
 */
export function SeletorCliente({ onSelecionar }: { onSelecionar: (cliente: Cliente) => void }) {
  const [busca, setBusca] = useState('');
  const termo = useDebounce(busca.trim());
  const consulta = usePaginado(chaves.clientes.lista(termo), (pagina) => listarClientes(termo, pagina));

  return (
    <>
      <Campo rotulo="Buscar cliente" value={busca} onChangeText={setBusca} autoCorrect={false} />
      {consulta.isPending ? <Carregando /> : null}
      {consulta.error ? <FalhaCarregamento erro={consulta.error} onTentar={() => void consulta.refetch()} /> : null}
      {consulta.data?.length === 0 ? <Vazio mensagem="Nenhum cliente encontrado." /> : null}
      {consulta.data?.map((cliente) => (
        <CartaoCliente key={cliente.id} cliente={cliente} onPress={() => onSelecionar(cliente)} />
      ))}
      {consulta.hasNextPage ? (
        <Botao
          variante="secundario"
          titulo="Carregar mais"
          carregando={consulta.isFetchingNextPage}
          onPress={() => void consulta.fetchNextPage()}
        />
      ) : null}
    </>
  );
}
