import { Text, type TextProps } from 'react-native';

import { useCores } from '@/theme';

/**
 * Propriedades do texto. Estende as propriedades do Text do React Native.
 */
interface Props extends TextProps {
  /**
   * Estilo do texto: normal, titulo (cabeçalho para leitores de tela), subtitulo ou suave (texto secundário).
   */
  tipo?: 'normal' | 'titulo' | 'subtitulo' | 'suave';
}

/**
 * Texto com estilo do tema. Padrão normal; o tema define as cores.
 *
 * @param props - propriedades do texto.
 * @param props.tipo - estilo do texto. Padrão normal.
 * @param props.style - estilo extra, aplicado por último.
 * @returns Text com o estilo do tipo escolhido.
 */
export function Texto({ tipo = 'normal', style, ...resto }: Props) {
  const cores = useCores();
  const estilos = {
    normal: { fontSize: 16, color: cores.texto },
    titulo: { fontSize: 22, fontWeight: '700', color: cores.texto },
    subtitulo: { fontSize: 18, fontWeight: '600', color: cores.texto },
    suave: { fontSize: 15, color: cores.textoSuave },
  } as const;
  return <Text accessibilityRole={tipo === 'titulo' ? 'header' : undefined} {...resto} style={[estilos[tipo], style]} />;
}
