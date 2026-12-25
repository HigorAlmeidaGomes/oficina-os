import type { StatusChecklist, StatusOS } from '@/types/api';

/**
 * Rótulo exibido para cada status de OS.
 */
export const ROTULO_STATUS: Record<StatusOS, string> = {
  Aberta: 'Aberta',
  EmDiagnostico: 'Em diagnóstico',
  AguardandoAprovacao: 'Aguardando aprovação',
  EmExecucao: 'Em execução',
  Concluida: 'Concluída',
  Entregue: 'Entregue',
  Cancelada: 'Cancelada',
};

/** Texto do botão que leva a OS ao status. Quais botões aparecem é decisão da API (proximosStatus). */
export const ACAO_STATUS: Record<StatusOS, string> = {
  Aberta: 'Reabrir',
  EmDiagnostico: 'Iniciar diagnóstico',
  AguardandoAprovacao: 'Enviar para aprovação',
  EmExecucao: 'Aprovar e executar',
  Concluida: 'Concluir serviço',
  Entregue: 'Registrar entrega',
  Cancelada: 'Cancelar OS',
};

/**
 * Rótulo exibido para cada status de item do checklist.
 */
export const ROTULO_CHECKLIST: Record<StatusChecklist, string> = {
  OK: 'OK',
  Atencao: 'Atenção',
  Critico: 'Crítico',
  NA: 'Não se aplica',
};

/**
 * OS encerrada não aceita alteração de dados nem de itens (a API responde 409).
 *
 * @param status - status atual da OS.
 * @returns true se a OS está concluída, entregue ou cancelada.
 */
export const osEncerrada = (status: StatusOS) =>
  status === 'Concluida' || status === 'Entregue' || status === 'Cancelada';
