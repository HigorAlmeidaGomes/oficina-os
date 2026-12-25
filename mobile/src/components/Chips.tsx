import { Pressable, ScrollView, StyleSheet, Text } from 'react-native';

import { ALVO_TOQUE, useCores } from '@/theme';

/**
 * Propriedades da lista de chips. T é o tipo do valor de cada opção.
 */
interface Props<T> {
  opcoes: readonly { valor: T; rotulo: string }[];
  selecionado: T;
  /**
   * Chamada ao tocar em uma opção, com o valor escolhido.
   */
  onSelecionar: (valor: T) => void;
  /**
   * Papel de acessibilidade dos chips: tab quando funcionam como abas.
   */
  papel?: 'tab' | 'button';
  desabilitado?: boolean;
}

/**
 * Faixa horizontal de chips para escolher uma opção entre várias.
 *
 * @param props - propriedades da lista de chips.
 * @param props.opcoes - opções com valor e rótulo.
 * @param props.selecionado - valor atualmente escolhido.
 * @param props.onSelecionar - chamada ao escolher uma opção.
 * @returns ScrollView horizontal com um Pressable por opção.
 */
export function Chips<T>({ opcoes, selecionado, onSelecionar, papel = 'button', desabilitado = false }: Props<T>) {
  const cores = useCores();
  return (
    <ScrollView
      horizontal
      showsHorizontalScrollIndicator={false}
      keyboardShouldPersistTaps="handled"
      style={estilos.rolagem}
      contentContainerStyle={estilos.conteudo}>
      {opcoes.map(({ valor, rotulo }) => {
        const ativo = valor === selecionado;
        return (
          <Pressable
            key={rotulo}
            accessibilityRole={papel}
            accessibilityLabel={rotulo}
            accessibilityState={{ selected: ativo, disabled: desabilitado }}
            disabled={desabilitado}
            onPress={() => onSelecionar(valor)}
            style={[
              estilos.chip,
              { borderColor: ativo ? cores.primaria : cores.borda },
              { backgroundColor: ativo ? cores.primaria : cores.superficie, opacity: desabilitado ? 0.5 : 1 },
            ]}>
            <Text style={[estilos.texto, { color: ativo ? cores.sobrePrimaria : cores.texto }]}>{rotulo}</Text>
          </Pressable>
        );
      })}
    </ScrollView>
  );
}

const estilos = StyleSheet.create({
  rolagem: { flexGrow: 0 },
  conteudo: { gap: 8, paddingHorizontal: 16, paddingVertical: 8 },
  chip: { minHeight: ALVO_TOQUE, borderWidth: 1.5, borderRadius: 24, paddingHorizontal: 16, justifyContent: 'center' },
  texto: { fontSize: 15, fontWeight: '600' },
});
