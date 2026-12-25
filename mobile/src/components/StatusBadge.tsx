import { StyleSheet, Text, View } from 'react-native';

import { useCores } from '@/theme';
import type { StatusOS } from '@/types/api';
import { ROTULO_STATUS } from '@/utils/status';

/**
 * Selo com o rótulo e a cor do status da OS.
 *
 * @param props - propriedades do selo.
 * @param props.status - status da OS.
 * @returns View com o rótulo do status.
 */
export function StatusBadge({ status }: { status: StatusOS }) {
  const cores = useCores();
  const cor = cores.status[status];
  return (
    <View accessible accessibilityLabel={`Status: ${ROTULO_STATUS[status]}`} style={[estilos.selo, { borderColor: cor }]}>
      <Text style={[estilos.texto, { color: cor }]}>{ROTULO_STATUS[status]}</Text>
    </View>
  );
}

const estilos = StyleSheet.create({
  selo: { alignSelf: 'flex-start', borderWidth: 2, borderRadius: 8, paddingHorizontal: 10, paddingVertical: 3 },
  texto: { fontSize: 14, fontWeight: '700' },
});
