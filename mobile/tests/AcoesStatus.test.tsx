import { fireEvent, render, screen } from '@testing-library/react-native';

import { AcoesStatus } from '@/components/os/AcoesStatus';
import type { StatusOS } from '@/types/api';

/**
 * Renderiza AcoesStatus com os dados informados e devolve o mock de onAlterar, para conferir as chamadas.
 *
 * @param status - status atual da OS.
 * @param proximosStatus - status que a API aceita a seguir.
 * @param semItens - true para simular OS sem itens. Padrão false.
 * @returns Promise com o jest.Mock de onAlterar.
 */
async function montar(status: StatusOS, proximosStatus: StatusOS[], semItens = false) {
  const onAlterar = jest.fn();
  await render(
    <AcoesStatus
      status={status}
      proximosStatus={proximosStatus}
      semItens={semItens}
      bloqueado={false}
      onAlterar={onAlterar}
    />,
  );
  return onAlterar;
}

/**
 * Cenário: OS Aberta com próximos status EmDiagnostico e Cancelada.
 * Resultado esperado: só dois botões aparecem, e tocar em Iniciar diagnóstico chama onAlterar com
 * EmDiagnostico.
 * Importa porque a tela não pode mostrar ações que a API não liberou.
 */
it('mostra só os botões que vieram em proximosStatus', async () => {
  const onAlterar = await montar('Aberta', ['EmDiagnostico', 'Cancelada']);

  expect(screen.getAllByRole('button')).toHaveLength(2);
  await fireEvent.press(screen.getByRole('button', { name: 'Iniciar diagnóstico' }));
  expect(onAlterar).toHaveBeenCalledWith('EmDiagnostico');
});

/**
 * Cenário: OS AguardandoAprovacao sem itens, com próximos status apenas Cancelada.
 * Resultado esperado: o aviso pedindo peça ou serviço aparece e não há botão Aprovar e executar.
 */
it('explica por que não dá para executar sem itens', async () => {
  await montar('AguardandoAprovacao', ['Cancelada'], true);

  expect(screen.getByText(/adicione ao menos uma peça ou serviço/)).toBeTruthy();
  expect(screen.queryByRole('button', { name: 'Aprovar e executar' })).toBeNull();
});

/**
 * Cenário: OS Aberta com Cancelada disponível.
 * Resultado esperado: tocar em Cancelar OS não chama onAlterar; só a confirmação envia Cancelada.
 * Importa porque cancelar é irreversível.
 */
it('só cancela depois da confirmação', async () => {
  const onAlterar = await montar('Aberta', ['Cancelada']);

  await fireEvent.press(screen.getByRole('button', { name: 'Cancelar OS' }));
  expect(onAlterar).not.toHaveBeenCalled();
  await fireEvent.press(screen.getByRole('button', { name: 'Confirmar cancelamento' }));
  expect(onAlterar).toHaveBeenCalledWith('Cancelada');
});

/**
 * Cenário: OS Entregue, sem próximos status.
 * Resultado esperado: nenhum botão é renderizado.
 */
it('sem próximos status não há botões', async () => {
  await montar('Entregue', []);

  expect(screen.queryByRole('button')).toBeNull();
});
