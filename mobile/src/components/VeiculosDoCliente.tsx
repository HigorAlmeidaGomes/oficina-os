import { usePaginado } from '@/hooks/usePaginado';
import { chaves } from '@/services/chaves';
import { listarVeiculos } from '@/services/veiculoService';
import type { Veiculo } from '@/types/api';

import { Botao } from './Botao';
import { Cartao } from './Cartao';
import { Carregando, FalhaCarregamento, Vazio } from './Estados';
import { Texto } from './Texto';

/**
 * Propriedades da lista de veículos de um cliente.
 */
interface Props {
  clienteId: string;
  /**
   * Chamada ao tocar em um veículo. Sem ela, os cartões não são tocáveis.
   */
  onSelecionar?: (veiculo: Veiculo) => void;
}

/**
 * Lista paginada dos veículos de um cliente, com botão Carregar mais.
 *
 * @param props - propriedades da lista.
 * @param props.clienteId - cliente cujos veículos são listados.
 * @param props.onSelecionar - chamada ao escolher um veículo, se houver.
 * @returns Fragmento com os cartões e os estados.
 */
export function VeiculosDoCliente({ clienteId, onSelecionar }: Props) {
  const consulta = usePaginado(chaves.veiculos.doCliente(clienteId), (pagina) =>
    listarVeiculos(clienteId, '', pagina),
  );

  return (
    <>
      {consulta.isPending ? <Carregando /> : null}
      {consulta.error ? <FalhaCarregamento erro={consulta.error} onTentar={() => void consulta.refetch()} /> : null}
      {consulta.data?.length === 0 ? <Vazio mensagem="Este cliente ainda não tem veículo ou equipamento." /> : null}
      {consulta.data?.map((v) => (
        <Cartao
          key={v.id}
          rotulo={`Veículo ${v.marca} ${v.modelo}, ${v.placaOuSerie}`}
          {...(onSelecionar ? { onPress: () => onSelecionar(v) } : {})}>
          <Texto tipo="subtitulo">
            {v.marca} {v.modelo}
          </Texto>
          <Texto tipo="suave">{[v.placaOuSerie, v.ano].filter(Boolean).join(' · ')}</Texto>
        </Cartao>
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
