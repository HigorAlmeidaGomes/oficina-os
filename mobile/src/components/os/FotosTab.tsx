import type { EtapaFoto, Foto } from '@/types/api';

import { Cartao } from '../Cartao';
import { Vazio } from '../Estados';
import { Texto } from '../Texto';

/**
 * Rótulo exibido para cada etapa de foto.
 */
const ETAPA: Record<EtapaFoto, string> = { Entrada: 'Entrada', Diagnostico: 'Diagnóstico', Saida: 'Saída' };

/**
 * A API ainda não serve os arquivos; por isso só os dados de cada foto são listados.
 *
 * @param props - propriedades da aba.
 * @param props.fotos - fotos da OS.
 * @returns Lista de cartões com etapa e legenda, ou mensagem de vazio.
 */
export function FotosTab({ fotos }: { fotos: Foto[] }) {
  if (fotos.length === 0) return <Vazio mensagem="Nenhuma foto registrada nesta OS." />;
  return fotos.map((foto) => (
    <Cartao key={foto.id}>
      <Texto tipo="subtitulo">{ETAPA[foto.etapa]}</Texto>
      <Texto>{foto.legenda ?? 'Sem legenda'}</Texto>
    </Cartao>
  ));
}
