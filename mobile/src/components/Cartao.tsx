import type { ReactNode } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';

import { useCores } from '@/theme';

/**
 * Propriedades do cartão.
 */
interface Props {
  children: ReactNode;
  /**
   * Quando informado, o cartão vira um botão tocável.
   */
  onPress?: () => void;
  /**
   * Rótulo de acessibilidade do cartão tocável.
   */
  rotulo?: string;
}

/**
 * Superfície com borda para agrupar conteúdo. Vira um botão quando recebe onPress.
 *
 * @param props - propriedades do cartão.
 * @param props.children - conteúdo do cartão.
 * @param props.onPress - ação ao tocar, se houver.
 * @param props.rotulo - rótulo de acessibilidade.
 * @returns View, ou Pressable quando há onPress.
 */
export function Cartao({ children, onPress, rotulo }: Props) {
  const cores = useCores();
  const estilo = [estilos.cartao, { backgroundColor: cores.superficie, borderColor: cores.borda }];

  if (!onPress) return <View style={estilo}>{children}</View>;
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={rotulo}
      onPress={onPress}
      style={({ pressed }) => [estilo, pressed && { opacity: 0.7 }]}>
      {children}
    </Pressable>
  );
}

const estilos = StyleSheet.create({
  cartao: { borderWidth: 1, borderRadius: 12, padding: 14, gap: 6, minHeight: 48 },
});
