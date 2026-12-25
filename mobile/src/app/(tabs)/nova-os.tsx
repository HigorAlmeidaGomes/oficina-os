import { useMutation, useQueryClient } from '@tanstack/react-query';
import { router } from 'expo-router';
import { useState } from 'react';

import { Botao } from '@/components/Botao';
import { Campo } from '@/components/Campo';
import { Cartao } from '@/components/Cartao';
import { ClienteForm } from '@/components/ClienteForm';
import { ErroEnvio } from '@/components/Estados';
import { Formulario } from '@/components/Formulario';
import { SeletorCliente } from '@/components/SeletorCliente';
import { Texto } from '@/components/Texto';
import { VeiculoForm } from '@/components/VeiculoForm';
import { VeiculosDoCliente } from '@/components/VeiculosDoCliente';
import { chaves } from '@/services/chaves';
import { abrirOrdem } from '@/services/osService';
import type { Cliente, Veiculo } from '@/types/api';
import { interpretarDataHora } from '@/utils/formato';
import { interpretarErro } from '@/utils/problemDetails';

/**
 * Aba Nova OS, em três passos: escolhe o cliente, depois o veículo e, por fim, o relato e a previsão de
 * entrega.
 *
 * @returns Formulário do passo atual.
 */
export default function NovaOS() {
  const [cliente, setCliente] = useState<Cliente | null>(null);
  const [veiculo, setVeiculo] = useState<Veiculo | null>(null);
  const [cadastrando, setCadastrando] = useState(false);
  const [relato, setRelato] = useState('');
  const [previsao, setPrevisao] = useState('');
  const [erroPrevisao, setErroPrevisao] = useState<string>();
  const queryClient = useQueryClient();

  const envio = useMutation({
    mutationFn: abrirOrdem,
    /**
     * Após abrir a OS, grava a OS no cache, reinicia o fluxo e abre a tela da OS.
     *
     * @param ordem - OS criada.
     */
    onSuccess(ordem) {
      queryClient.setQueryData(chaves.os.detalhe(ordem.id), ordem);
      void queryClient.invalidateQueries({ queryKey: chaves.os.listas });
      reiniciar();
      router.push({ pathname: '/os/[id]', params: { id: ordem.id } });
    },
  });
  const erros = envio.error ? interpretarErro(envio.error).campos : {};

  /**
   * Limpa o fluxo e volta ao passo 1.
   */
  function reiniciar() {
    setCliente(null);
    setVeiculo(null);
    setCadastrando(false);
    setRelato('');
    setPrevisao('');
    setErroPrevisao(undefined);
    envio.reset();
  }

  /**
   * Valida a previsão de entrega e envia a abertura da OS.
   */
  function abrir() {
    if (!cliente || !veiculo) return;
    const data = previsao.trim() ? interpretarDataHora(previsao) : null;
    if (previsao.trim() && !data) {
      setErroPrevisao('Use dd/mm/aaaa ou dd/mm/aaaa hh:mm.');
      return;
    }
    setErroPrevisao(undefined);
    envio.mutate({ clienteId: cliente.id, veiculoId: veiculo.id, relatoCliente: relato, previsaoEntrega: data });
  }

  const passo = !cliente ? 1 : !veiculo ? 2 : 3;

  return (
    <Formulario>
      <Texto tipo="titulo">
        Passo {passo} de 3: {['Cliente', 'Veículo', 'Relato'][passo - 1]}
      </Texto>

      {cliente ? (
        <Cartao>
          <Texto tipo="subtitulo">{cliente.nome}</Texto>
          {veiculo ? (
            <Texto>
              {veiculo.marca} {veiculo.modelo} · {veiculo.placaOuSerie}
            </Texto>
          ) : null}
        </Cartao>
      ) : null}

      {!cliente ? (
        cadastrando ? (
          <>
            <ClienteForm
              onCriado={(novo) => {
                setCliente(novo);
                setCadastrando(false);
              }}
            />
            <Botao variante="secundario" titulo="Voltar para a busca" onPress={() => setCadastrando(false)} />
          </>
        ) : (
          <>
            <Botao variante="secundario" titulo="Novo cliente" onPress={() => setCadastrando(true)} />
            <SeletorCliente onSelecionar={setCliente} />
          </>
        )
      ) : !veiculo ? (
        <>
          {cadastrando ? (
            <>
              <VeiculoForm
                clienteId={cliente.id}
                onCriado={(novo) => {
                  setVeiculo(novo);
                  setCadastrando(false);
                }}
              />
              <Botao variante="secundario" titulo="Voltar para a lista" onPress={() => setCadastrando(false)} />
            </>
          ) : (
            <>
              <Botao variante="secundario" titulo="Novo veículo ou equipamento" onPress={() => setCadastrando(true)} />
              <VeiculosDoCliente clienteId={cliente.id} onSelecionar={setVeiculo} />
            </>
          )}
          <Botao variante="secundario" titulo="Trocar cliente" onPress={reiniciar} />
        </>
      ) : (
        <>
          <Campo
            rotulo="Relato do cliente"
            value={relato}
            onChangeText={setRelato}
            erro={erros.relatoCliente}
            multiline
            maxLength={2000}
          />
          <Campo
            rotulo="Previsão de entrega (opcional)"
            placeholder="dd/mm/aaaa hh:mm"
            value={previsao}
            onChangeText={setPrevisao}
            erro={erroPrevisao ?? erros.previsaoEntrega}
            keyboardType="numbers-and-punctuation"
            maxLength={16}
          />
          <ErroEnvio erro={envio.error} campos={['relatoCliente', 'previsaoEntrega']} />
          <Botao titulo="Abrir OS" carregando={envio.isPending} onPress={abrir} />
          <Botao
            variante="secundario"
            titulo="Trocar veículo"
            onPress={() => {
              setVeiculo(null);
              envio.reset();
            }}
          />
        </>
      )}
    </Formulario>
  );
}
