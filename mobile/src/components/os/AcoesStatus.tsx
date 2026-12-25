import { useState } from 'react';

import type { StatusOS } from '@/types/api';
import { ACAO_STATUS } from '@/utils/status';

import { Botao } from '../Botao';
import { Aviso } from '../Estados';

/**
 * Propriedades das ações de status da OS.
 */
interface Props {
  status: StatusOS;
  /**
   * Próximos status aceitos pela API. Há um botão para cada um.
   */
  proximosStatus: StatusOS[];
  semItens: boolean;
  /** Desabilita todas as ações (envio em andamento ou diagnóstico não salvo). */
  bloqueado: boolean;
  onAlterar: (status: StatusOS) => void;
}

/**
 * Um botão para cada status que a API aceita. Cancelar pede confirmação.
 *
 * @param props - propriedades das ações.
 * @param props.status - status atual da OS.
 * @param props.proximosStatus - status que a API aceita a seguir.
 * @param props.semItens - true quando a OS não tem itens.
 * @param props.bloqueado - desabilita todas as ações.
 * @param props.onAlterar - chamada com o novo status.
 * @returns Fragmento com os botões e os avisos.
 */
export function AcoesStatus({ status, proximosStatus, semItens, bloqueado, onAlterar }: Props) {
  const [confirmando, setConfirmando] = useState(false);

  return (
    <>
      {status === 'AguardandoAprovacao' && semItens ? (
        <Aviso mensagem="Para aprovar e executar, adicione ao menos uma peça ou serviço na aba Peças/Serviços." />
      ) : null}

      {proximosStatus
        .filter((s) => s !== 'Cancelada')
        .map((s) => (
          <Botao key={s} titulo={ACAO_STATUS[s] ?? s} desabilitado={bloqueado} onPress={() => onAlterar(s)} />
        ))}

      {proximosStatus.includes('Cancelada') ? (
        confirmando ? (
          <>
            <Aviso erro mensagem="Cancelar esta OS? A ação não pode ser desfeita." />
            <Botao
              variante="perigo"
              titulo="Confirmar cancelamento"
              desabilitado={bloqueado}
              onPress={() => {
                setConfirmando(false);
                onAlterar('Cancelada');
              }}
            />
            <Botao variante="secundario" titulo="Manter OS" onPress={() => setConfirmando(false)} />
          </>
        ) : (
          <Botao
            variante="perigo"
            titulo={ACAO_STATUS.Cancelada}
            desabilitado={bloqueado}
            onPress={() => setConfirmando(true)}
          />
        )
      ) : null}
    </>
  );
}
