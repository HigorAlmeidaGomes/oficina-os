import { useCores } from '@/theme';
import type { ChecklistItem, StatusChecklist } from '@/types/api';
import { ROTULO_CHECKLIST } from '@/utils/status';

import { Cartao } from './Cartao';
import { Texto } from './Texto';

/**
 * Símbolo exibido para cada resultado do checklist.
 */
const SIMBOLO: Record<StatusChecklist, string> = { OK: '✓', Atencao: '!', Critico: '✕', NA: '–' };

/**
 * Linha de um item do checklist: categoria, descrição, resultado e observação.
 *
 * @param props - item do checklist a exibir.
 * @param props.item - item do checklist.
 * @returns Cartão com os dados do item.
 */
export function ChecklistRow({ item }: { item: ChecklistItem }) {
  const cores = useCores();
  const cor = { OK: cores.status.Concluida, Atencao: cores.status.AguardandoAprovacao, Critico: cores.perigo, NA: cores.textoSuave };
  return (
    <Cartao>
      <Texto tipo="suave">{item.categoria}</Texto>
      <Texto tipo="subtitulo">{item.descricao}</Texto>
      <Texto style={{ color: cor[item.status], fontWeight: '700' }}>
        {SIMBOLO[item.status]} {ROTULO_CHECKLIST[item.status]}
      </Texto>
      {item.observacao ? <Texto>{item.observacao}</Texto> : null}
    </Cartao>
  );
}
