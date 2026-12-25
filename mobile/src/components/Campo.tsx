import { StyleSheet, Text, TextInput, View, type TextInputProps } from 'react-native';

import { ALVO_TOQUE, useCores } from '@/theme';

import { Texto } from './Texto';

/**
 * Propriedades do campo de entrada. Estende as propriedades do TextInput.
 */
interface Props extends TextInputProps {
  /**
   * Texto do rótulo exibido acima do campo.
   */
  rotulo: string;
  /**
   * Mensagem de erro exibida abaixo do campo. Quando existe, a borda fica vermelha.
   */
  erro?: string | undefined;
}

/**
 * Campo de texto com rótulo e mensagem de erro opcional.
 *
 * @param props - propriedades do campo.
 * @param props.rotulo - texto do rótulo.
 * @param props.erro - mensagem de erro, se houver.
 * @returns Bloco com rótulo, campo de entrada e erro.
 */
export function Campo({ rotulo, erro, style, multiline, ...resto }: Props) {
  const cores = useCores();
  return (
    <View style={estilos.bloco}>
      <Texto tipo="suave">{rotulo}</Texto>
      <TextInput
        accessibilityLabel={erro ? `${rotulo}. Erro: ${erro}` : rotulo}
        placeholderTextColor={cores.textoSuave}
        multiline={multiline}
        {...resto}
        style={[
          estilos.entrada,
          { color: cores.texto, backgroundColor: cores.superficie, borderColor: erro ? cores.perigo : cores.borda },
          multiline && estilos.multilinha,
          style,
        ]}
      />
      {erro ? (
        <Text accessibilityLiveRegion="polite" style={{ color: cores.perigo, fontSize: 15 }}>
          {erro}
        </Text>
      ) : null}
    </View>
  );
}

const estilos = StyleSheet.create({
  bloco: { gap: 4 },
  entrada: { minHeight: ALVO_TOQUE, borderWidth: 1.5, borderRadius: 10, paddingHorizontal: 12, fontSize: 17 },
  multilinha: { minHeight: 110, paddingVertical: 10, textAlignVertical: 'top' },
});
