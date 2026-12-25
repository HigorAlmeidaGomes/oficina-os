import { useSyncExternalStore } from 'react';

import { sessao } from '@/services/api';

/**
 * Expõe o estado atual da sessão e re-renderiza o componente quando ela muda.
 *
 * @returns Estado da sessão (EstadoSessao).
 */
export function useSessao() {
  return useSyncExternalStore(sessao.assinar, sessao.obterEstado, sessao.obterEstado);
}
