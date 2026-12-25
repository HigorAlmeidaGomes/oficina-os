import type { ReactNode } from 'react';
import { KeyboardAvoidingView, ScrollView, StyleSheet } from 'react-native';
import { useHeaderHeight } from 'expo-router/react-navigation';

import { useCores } from '@/theme';

/**
 * Área rolável que mantém os campos acima do teclado.
 *
 * @param props - propriedades do formulário.
 * @param props.children - campos e botões do formulário.
 * @returns Área com teclado tratado e conteúdo rolável.
 */
export function Formulario({ children }: { children: ReactNode }) {
  const cores = useCores();
  const cabecalho = useHeaderHeight();
  return (
    <KeyboardAvoidingView
      behavior="padding"
      keyboardVerticalOffset={cabecalho}
      style={[estilos.cheio, { backgroundColor: cores.fundo }]}>
      <ScrollView keyboardShouldPersistTaps="handled" contentContainerStyle={estilos.conteudo}>
        {children}
      </ScrollView>
    </KeyboardAvoidingView>
  );
}

const estilos = StyleSheet.create({
  cheio: { flex: 1 },
  conteudo: { padding: 16, gap: 14, paddingBottom: 40 },
});
