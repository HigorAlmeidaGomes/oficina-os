import { useEffect, useState } from 'react';

/**
 * Devolve o valor com atraso: só reflete a mudança depois de atrasoMs sem novas mudanças.
 *
 * @param valor - valor a acompanhar.
 * @param atrasoMs - atraso em milissegundos. Padrão 400.
 * @returns Valor atrasado.
 */
export function useDebounce<T>(valor: T, atrasoMs = 400) {
  const [atrasado, setAtrasado] = useState(valor);
  useEffect(() => {
    const id = setTimeout(() => setAtrasado(valor), atrasoMs);
    return () => clearTimeout(id);
  }, [valor, atrasoMs]);
  return atrasado;
}
