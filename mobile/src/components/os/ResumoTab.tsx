import { useIsMutating, useMutation, useQueryClient } from '@tanstack/react-query';

import { chaves } from '@/services/chaves';
import { alterarStatus, atualizarOrdem } from '@/services/osService';
import type { OrdemDetalhe, StatusOS } from '@/types/api';
import { formatarDataHora, formatarDocumento, formatarMoeda } from '@/utils/formato';
import { interpretarErro } from '@/utils/problemDetails';
import { osEncerrada } from '@/utils/status';

import { Botao } from '../Botao';
import { Campo } from '../Campo';
import { Cartao } from '../Cartao';
import { Aviso, ErroEnvio } from '../Estados';
import { Texto } from '../Texto';
import { AcoesStatus } from './AcoesStatus';

/**
 * Propriedades da aba de resumo da OS.
 */
interface Props {
  ordem: OrdemDetalhe;
  /** Rascunho do diagnóstico, mantido pela tela para sobreviver à troca de aba. null = sem edição. */
  rascunho: string | null;
  /**
   * Atualiza o rascunho do diagnóstico. Null descarta o rascunho.
   */
  onRascunho: (texto: string | null) => void;
}

/**
 * Aba de resumo da OS: cliente, veículo, relato, diagnóstico e ações de status.
 *
 * @param props - propriedades da aba.
 * @param props.ordem - OS exibida.
 * @param props.rascunho - diagnóstico em edição, ou null.
 * @param props.onRascunho - atualiza o rascunho.
 * @returns Fragmento com os cartões, o diagnóstico e as ações.
 */
export function ResumoTab({ ordem, rascunho, onRascunho }: Props) {
  const queryClient = useQueryClient();

  /**
   * Coloca a OS atualizada no cache e invalida as listas.
   *
   * @param atualizada - OS devolvida pela API.
   */
  function aplicar(atualizada: OrdemDetalhe) {
    queryClient.setQueryData(chaves.os.detalhe(ordem.id), atualizada);
    void queryClient.invalidateQueries({ queryKey: chaves.os.listas });
  }
  /**
   * Recarrega o detalhe da OS. Usado após um conflito, pois o que está na tela pode estar velho.
   *
   * @returns Nada; dispara a recarga do detalhe.
   */
  const recarregar = () => void queryClient.invalidateQueries({ queryKey: chaves.os.detalhe(ordem.id) });

  // Vale também depois de trocar de aba, quando esta tela é montada de novo com o envio em voo.
  const mutationKey = ['os', 'gravar', ordem.id];
  const gravando = useIsMutating({ mutationKey }) > 0;

  const diagnostico = useMutation({
    mutationKey,
    mutationFn: (texto: string) =>
      atualizarOrdem(ordem.id, {
        relatoCliente: ordem.relatoCliente,
        diagnosticoTecnico: texto.trim() || null,
        previsaoEntrega: ordem.previsaoEntrega,
      }),
    /**
     * Limpa o rascunho e aplica a OS atualizada.
     *
     * @param atualizada - OS devolvida pela API.
     */
    onSuccess(atualizada) {
      onRascunho(null);
      aplicar(atualizada);
    },
    onError: recarregar,
  });

  const status = useMutation({
    mutationKey,
    mutationFn: (novo: StatusOS) => alterarStatus(ordem.id, novo),
    onSuccess: aplicar,
    onError: recarregar,
  });

  const encerrada = osEncerrada(ordem.status);
  const naoSalvo = rascunho !== null && rascunho.trim() !== (ordem.diagnosticoTecnico ?? '');
  /**
   * Descarta o rascunho e o erro do envio do diagnóstico.
   */
  const descartar = () => {
    onRascunho(null);
    diagnostico.reset();
  };
  const { cliente, veiculo } = ordem;

  return (
    <>
      <Cartao>
        <Texto tipo="subtitulo">{cliente.nome}</Texto>
        <Texto tipo="suave">
          {formatarDocumento(cliente.documento)} · {cliente.telefone}
        </Texto>
        <Texto>
          {veiculo.marca} {veiculo.modelo} · {veiculo.placaOuSerie}
        </Texto>
        <Texto tipo="suave">Aberta em {formatarDataHora(ordem.criadoEm)}</Texto>
        {ordem.previsaoEntrega ? (
          <Texto tipo="suave">Previsão: {formatarDataHora(ordem.previsaoEntrega)}</Texto>
        ) : null}
        <Texto tipo="subtitulo">Total: {formatarMoeda(ordem.valorTotal)}</Texto>
      </Cartao>

      <Cartao>
        <Texto tipo="suave">Relato do cliente</Texto>
        <Texto>{ordem.relatoCliente}</Texto>
      </Cartao>

      {encerrada ? (
        <Cartao>
          <Texto tipo="suave">Diagnóstico técnico</Texto>
          <Texto>{ordem.diagnosticoTecnico ?? 'Não informado.'}</Texto>
          {/* Encerrada por outra pessoa durante a edição: o texto não some em silêncio. */}
          {naoSalvo ? (
            <>
              <Aviso erro mensagem={`A OS foi encerrada e este texto não foi salvo: ${rascunho}`} />
              <Botao variante="secundario" titulo="Descartar alterações" onPress={descartar} />
            </>
          ) : null}
        </Cartao>
      ) : (
        <>
          <Campo
            rotulo="Diagnóstico técnico"
            value={rascunho ?? ordem.diagnosticoTecnico ?? ''}
            onChangeText={onRascunho}
            erro={diagnostico.error ? interpretarErro(diagnostico.error).campos.diagnosticoTecnico : undefined}
            multiline
            maxLength={4000}
            editable={!gravando}
          />
          <ErroEnvio erro={diagnostico.error} campos={['diagnosticoTecnico']} />
          {diagnostico.isSuccess && rascunho === null ? <Aviso mensagem="Diagnóstico salvo." /> : null}
          <Botao
            variante="secundario"
            titulo="Salvar diagnóstico"
            carregando={diagnostico.isPending}
            desabilitado={!naoSalvo || gravando}
            onPress={() => diagnostico.mutate(rascunho ?? '')}
          />
          {naoSalvo ? (
            <>
              <Aviso mensagem="Salve ou descarte o diagnóstico antes de mudar o status." />
              <Botao variante="secundario" titulo="Descartar alterações" desabilitado={gravando} onPress={descartar} />
            </>
          ) : null}
        </>
      )}

      <ErroEnvio erro={status.error} />
      <AcoesStatus
        status={ordem.status}
        proximosStatus={ordem.proximosStatus}
        semItens={ordem.itens.length === 0}
        bloqueado={gravando || (naoSalvo && !encerrada)}
        onAlterar={(novo) => status.mutate(novo)}
      />
    </>
  );
}
