import { router } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, View } from 'react-native';

import { Campo } from '@/components/Campo';
import { Cartao } from '@/components/Cartao';
import { Chips } from '@/components/Chips';
import { ListaPaginada } from '@/components/ListaPaginada';
import { StatusBadge } from '@/components/StatusBadge';
import { Texto } from '@/components/Texto';
import { useDebounce } from '@/hooks/useDebounce';
import { usePaginado } from '@/hooks/usePaginado';
import { chaves } from '@/services/chaves';
import { listarOrdens } from '@/services/osService';
import { useCores } from '@/theme';
import { STATUS_OS, type StatusOS } from '@/types/api';
import { formatarMoeda } from '@/utils/formato';
import { ROTULO_STATUS } from '@/utils/status';

/**
 * Opções do filtro por status. 'Todas' (valor undefined) não filtra.
 */
const FILTROS = [
  { valor: undefined as StatusOS | undefined, rotulo: 'Todas' },
  ...STATUS_OS.map((s) => ({ valor: s as StatusOS | undefined, rotulo: ROTULO_STATUS[s] })),
];

/**
 * Aba Fila de OS: busca por placa ou cliente, filtro por status e lista paginada de ordens.
 *
 * @returns View com a busca, os filtros e a lista.
 */
export default function FilaDeOS() {
  const cores = useCores();
  const [status, setStatus] = useState<StatusOS | undefined>();
  const [busca, setBusca] = useState('');
  const termo = useDebounce(busca.trim());
  const consulta = usePaginado(chaves.os.lista(status, termo), (pagina) => listarOrdens(status, termo, pagina));

  return (
    <View style={[estilos.cheio, { backgroundColor: cores.fundo }]}>
      <View style={estilos.busca}>
        <Campo rotulo="Buscar por placa ou cliente" value={busca} onChangeText={setBusca} autoCorrect={false} />
      </View>
      <Chips opcoes={FILTROS} selecionado={status} onSelecionar={setStatus} />
      <ListaPaginada
        consulta={consulta}
        vazio="Nenhuma ordem de serviço encontrada."
        renderizar={(os) => (
          <Cartao
            rotulo={`OS ${os.numeroSequencial}, ${os.clienteNome}, ${os.placaOuSerie}, ${ROTULO_STATUS[os.status]}`}
            onPress={() => router.push({ pathname: '/os/[id]', params: { id: os.id } })}>
            <Texto tipo="subtitulo">
              OS {os.numeroSequencial} · {os.placaOuSerie}
            </Texto>
            <StatusBadge status={os.status} />
            <Texto>
              {os.marca} {os.modelo} · {os.clienteNome}
            </Texto>
            <Texto tipo="suave" numberOfLines={2}>
              {os.relatoCliente}
            </Texto>
            <Texto tipo="suave">{formatarMoeda(os.valorTotal)}</Texto>
          </Cartao>
        )}
      />
    </View>
  );
}

const estilos = StyleSheet.create({
  cheio: { flex: 1 },
  busca: { paddingHorizontal: 16, paddingTop: 12 },
});
