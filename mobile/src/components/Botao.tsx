import { ActivityIndicator, Pressable, StyleSheet, Text } from 'react-native';

import { ALVO_TOQUE, useCores } from '@/theme';

/**
 * Propriedades do botão.
 */
interface Props {
  titulo: string;
  onPress: () => void;
  /**
   * Aparência: primario preenche o botão; secundario e perigo mostram só a borda e o texto na cor de
   * destaque.
   */
  variante?: 'primario' | 'secundario' | 'perigo';
  /**
   * Mostra um indicador de carregamento no lugar do título e bloqueia os toques.
   */
  carregando?: boolean;
  /**
   * Desabilita o botão, com aparência esmaecida.
   */
  desabilitado?: boolean;
}

/**
 * Botão do app. Altura mínima de 48 px (ALVO_TOQUE) para uso com luvas.
 * Fica inativo quando desabilitado ou carregando.
 *
 * @param props - propriedades do botão.
 * @param props.titulo - texto exibido e rótulo de acessibilidade.
 * @param props.onPress - ação executada ao tocar.
 * @returns Pressable com o título ou o indicador de carregamento.
 */
export function Botao({ titulo, onPress, variante = 'primario', carregando, desabilitado }: Props) {
  const cores = useCores();
  const destaque = variante === 'perigo' ? cores.perigo : cores.primaria;
  const cheio = variante === 'primario';
  const corTexto = cheio ? cores.sobrePrimaria : destaque;
  const inativo = desabilitado || carregando;

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={titulo}
      accessibilityState={{ disabled: !!inativo, busy: !!carregando }}
      disabled={inativo}
      onPress={onPress}
      style={({ pressed }) => [
        estilos.botao,
        { borderColor: destaque, backgroundColor: cheio ? destaque : 'transparent' },
        { opacity: inativo ? 0.5 : pressed ? 0.7 : 1 },
      ]}>
      {carregando ? (
        <ActivityIndicator color={corTexto} />
      ) : (
        <Text style={[estilos.texto, { color: corTexto }]}>{titulo}</Text>
      )}
    </Pressable>
  );
}

const estilos = StyleSheet.create({
  botao: {
    minHeight: ALVO_TOQUE,
    borderWidth: 2,
    borderRadius: 10,
    paddingHorizontal: 16,
    paddingVertical: 8,
    alignItems: 'center',
    justifyContent: 'center',
  },
  texto: { fontSize: 16, fontWeight: '700', textAlign: 'center' },
});
