import type { ChecklistItem } from '@/types/api';

import { ChecklistRow } from '../ChecklistRow';
import { Vazio } from '../Estados';

/**
 * Aba do checklist: lista os itens da OS ou mostra mensagem quando não há itens.
 *
 * @param props - propriedades da aba.
 * @param props.itens - itens do checklist.
 * @returns Lista de linhas do checklist, ou mensagem de vazio.
 */
export function ChecklistTab({ itens }: { itens: ChecklistItem[] }) {
  if (itens.length === 0) return <Vazio mensagem="Nenhum item de checklist registrado nesta OS." />;
  return itens.map((item) => <ChecklistRow key={item.id} item={item} />);
}
