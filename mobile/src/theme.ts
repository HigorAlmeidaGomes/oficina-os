import { useColorScheme } from 'react-native';

import type { StatusOS } from '@/types/api';

/**
 * Paleta do tema claro.
 */
const claro = {
  fundo: '#F3F5F7',
  superficie: '#FFFFFF',
  texto: '#111418',
  textoSuave: '#46505C',
  borda: '#8A95A3',
  primaria: '#0B57C2',
  sobrePrimaria: '#FFFFFF',
  perigo: '#B3261E',
  avisoFundo: '#FFF1C2',
  status: {
    Aberta: '#0B57C2',
    EmDiagnostico: '#6A3EA1',
    AguardandoAprovacao: '#8A5300',
    EmExecucao: '#00666B',
    Concluida: '#1D6B2F',
    Entregue: '#46505C',
    Cancelada: '#B3261E',
  } satisfies Record<StatusOS, string>,
};

/**
 * Paleta do tema escuro, com as mesmas chaves do tema claro.
 */
const escuro: typeof claro = {
  fundo: '#0E1116',
  superficie: '#1A1F27',
  texto: '#F2F4F7',
  textoSuave: '#C0C8D2',
  borda: '#6F7B8A',
  primaria: '#8AB8FF',
  sobrePrimaria: '#05264F',
  perigo: '#FFB4AB',
  avisoFundo: '#4A3900',
  status: {
    Aberta: '#8AB8FF',
    EmDiagnostico: '#D3BCFF',
    AguardandoAprovacao: '#FFC36B',
    EmExecucao: '#6FD8DD',
    Concluida: '#8BDA98',
    Entregue: '#C0C8D2',
    Cancelada: '#FFB4AB',
  },
};

/**
 * Formato da paleta de cores, igual ao do tema claro.
 */
export type Cores = typeof claro;

/**
 * Devolve a paleta conforme o tema do sistema (claro ou escuro).
 *
 * @returns Paleta de cores do tema atual.
 */
export const useCores = (): Cores => (useColorScheme() === 'dark' ? escuro : claro);

/** Alvo mínimo de toque para uso no pátio, com luvas. */
export const ALVO_TOQUE = 48;
