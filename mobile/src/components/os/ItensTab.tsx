import { useIsMutating, useMutation, useQueryClient } from '@tanstack/react-query';
import { isAxiosError } from 'axios';
import { useState } from 'react';

import { chaves } from '@/services/chaves';
import { adicionarItem } from '@/services/osService';
import type { OrdemDetalhe, TipoItem } from '@/types/api';
import { interpretarDecimal, interpretarQuantidade, quantidadeAmbigua } from '@/utils/decimal';
import { formatarMoeda, formatarNumero } from '@/utils/formato';
import { interpretarErro } from '@/utils/problemDetails';
import { osEncerrada } from '@/utils/status';

import { Botao } from '../Botao';
import { Campo } from '../Campo';
import { Cartao } from '../Cartao';
import { Chips } from '../Chips';
import { Aviso, ErroEnvio, Vazio } from '../Estados';
import { Texto } from '../Texto';

/**
 * Tipos de item para o seletor. valor é o enum da API; rotulo é o texto exibido.
 */
const TIPOS = [
  { valor: 'Peca' as TipoItem, rotulo: 'Peça' },
  { valor: 'MaoDeObra' as TipoItem, rotulo: 'Mão de obra' },
];

/**
 * Aba de itens da OS: total, lista de itens e formulário de novo item (se a OS não estiver encerrada).
 *
 * @param props - propriedades da aba.
 * @param props.ordem - OS com os itens.
 * @returns Fragmento com o total, a lista e o formulário.
 */
export function ItensTab({ ordem }: { ordem: OrdemDetalhe }) {
  return (
    <>
      <Texto tipo="titulo">Total: {formatarMoeda(ordem.valorTotal)}</Texto>
      {ordem.itens.length === 0 ? <Vazio mensagem="Nenhuma peça ou serviço lançado." /> : null}
      {ordem.itens.map((item) => (
        <Cartao key={item.id}>
          <Texto tipo="subtitulo">{item.descricao}</Texto>
          <Texto tipo="suave">
            {item.tipo === 'Peca' ? 'Peça' : 'Mão de obra'} · {formatarNumero(item.quantidade)} x{' '}
            {formatarMoeda(item.valorUnitario)}
          </Texto>
          <Texto>{formatarMoeda(item.subtotal)}</Texto>
        </Cartao>
      ))}
      {osEncerrada(ordem.status) ? null : <NovoItem ordemId={ordem.id} />}
    </>
  );
}

/**
 * Formulário para lançar uma peça ou serviço na OS. Valida quantidade e valor antes de enviar.
 *
 * @param props - propriedades do formulário.
 * @param props.ordemId - identificador da OS.
 * @returns Fragmento com os campos, os avisos e o botão.
 */
function NovoItem({ ordemId }: { ordemId: string }) {
  const [tipo, setTipo] = useState<TipoItem>('Peca');
  const [descricao, setDescricao] = useState('');
  const [quantidade, setQuantidade] = useState('1');
  const [valor, setValor] = useState('');
  const [errosLocais, setErrosLocais] = useState<Record<string, string>>({});
  const queryClient = useQueryClient();

  /**
   * Chave de mutação. Permite saber se há envio de item em andamento nesta OS.
   */
  const mutationKey = ['os', 'item', ordemId];
  const enviando = useIsMutating({ mutationKey }) > 0;

  /**
   * Recarrega a lista de OS e o detalhe desta OS após a mudança.
   * O total e os próximos status vêm da API.
   *
   * @returns Promise que resolve quando o detalhe foi recarregado.
   */
  const recarregar = () => {
    void queryClient.invalidateQueries({ queryKey: chaves.os.listas });
    return queryClient.invalidateQueries({ queryKey: chaves.os.detalhe(ordemId) });
  };

  const envio = useMutation({
    mutationKey,
    mutationFn: (dados: Parameters<typeof adicionarItem>[1]) => adicionarItem(ordemId, dados),
    /**
     * Após salvar, limpa o formulário e recarrega os dados.
     */
    async onSuccess() {
      setDescricao('');
      setQuantidade('1');
      setValor('');
      await recarregar();
    },
    // O item pode ter sido gravado mesmo sem a resposta chegar.
    onError: () => void recarregar(),
  });
  const semResposta = isAxiosError(envio.error) && !envio.error.response;
  const erros = { ...(envio.error ? interpretarErro(envio.error).campos : {}), ...errosLocais };

  /**
   * Valida quantidade e valor localmente. Se forem válidos, envia o item.
   */
  function adicionar() {
    const q = interpretarQuantidade(quantidade);
    const v = interpretarDecimal(valor);
    const invalidos: Record<string, string> = {};
    if (q === null) {
      invalidos.quantidade = quantidadeAmbigua(quantidade)
        ? 'Use vírgula para decimais (1,250) ou digite sem ponto (1250).'
        : 'Informe um número, por exemplo 1,5.';
    }
    if (v === null) invalidos.valorUnitario = 'Informe um valor, por exemplo 120,50.';
    setErrosLocais(invalidos);
    if (q !== null && v !== null) envio.mutate({ tipo, descricao, quantidade: q, valorUnitario: v });
  }

  return (
    <>
      <Texto tipo="subtitulo">Adicionar item</Texto>
      <Chips opcoes={TIPOS} selecionado={tipo} onSelecionar={setTipo} desabilitado={enviando} />
      <Campo rotulo="Descrição" value={descricao} onChangeText={setDescricao} editable={!enviando} erro={erros.descricao} maxLength={200} />
      <Campo rotulo="Quantidade" value={quantidade} onChangeText={setQuantidade} editable={!enviando} erro={erros.quantidade} keyboardType="decimal-pad" />
      <Campo rotulo="Valor unitário (R$)" value={valor} onChangeText={setValor} editable={!enviando} erro={erros.valorUnitario} keyboardType="decimal-pad" />
      {semResposta ? (
        <Aviso erro mensagem="Sem resposta do servidor: o item pode ter sido gravado. Confira a lista antes de reenviar." />
      ) : (
        <ErroEnvio erro={envio.error} campos={['descricao', 'quantidade', 'valorUnitario']} />
      )}
      <Botao titulo="Adicionar item" carregando={enviando} onPress={adicionar} />
    </>
  );
}
