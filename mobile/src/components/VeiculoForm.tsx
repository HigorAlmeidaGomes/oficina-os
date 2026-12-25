import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';

import { chaves } from '@/services/chaves';
import { criarVeiculo } from '@/services/veiculoService';
import type { Veiculo } from '@/types/api';
import { interpretarInteiro } from '@/utils/decimal';
import { interpretarErro } from '@/utils/problemDetails';

import { Botao } from './Botao';
import { Campo } from './Campo';
import { ErroEnvio } from './Estados';

/**
 * Propriedades do formulário de veículo.
 */
interface Props {
  /**
   * Identificador do cliente dono do veículo.
   */
  clienteId: string;
  /**
   * Chamada com o veículo cadastrado.
   */
  onCriado: (veiculo: Veiculo) => void;
}

/**
 * Formulário de cadastro de veículo. Ano e quilometragem são opcionais; quando preenchidos, precisam ser
 * inteiros.
 * A validação é local, antes do envio.
 *
 * @param props - propriedades do formulário.
 * @param props.clienteId - cliente dono do veículo.
 * @param props.onCriado - chamada com o veículo cadastrado.
 * @returns Campos, mensagens de erro e botão de salvar.
 */
export function VeiculoForm({ clienteId, onCriado }: Props) {
  const [marca, setMarca] = useState('');
  const [modelo, setModelo] = useState('');
  const [placaOuSerie, setPlaca] = useState('');
  const [ano, setAno] = useState('');
  const [quilometragem, setKm] = useState('');
  const [errosLocais, setErrosLocais] = useState<Record<string, string>>({});
  const queryClient = useQueryClient();

  const envio = useMutation({
    mutationFn: criarVeiculo,
    /**
     * Após o cadastro, invalida a lista de veículos e chama onCriado.
     *
     * @param veiculo - veículo recém-cadastrado.
     */
    async onSuccess(veiculo) {
      await queryClient.invalidateQueries({ queryKey: chaves.veiculos.todos });
      onCriado(veiculo);
    },
  });
  const erros = { ...(envio.error ? interpretarErro(envio.error).campos : {}), ...errosLocais };

  /**
   * Valida ano e quilometragem. Se houver erro, mostra as mensagens; senão, envia o cadastro.
   */
  function salvar() {
    const numeros = { ano: interpretarInteiro(ano), quilometragem: interpretarInteiro(quilometragem) };
    const invalidos: Record<string, string> = {};
    if (ano.trim() && numeros.ano === null) invalidos.ano = 'Informe o ano com quatro dígitos.';
    if (quilometragem.trim() && numeros.quilometragem === null) invalidos.quilometragem = 'Informe um número inteiro.';
    setErrosLocais(invalidos);
    if (Object.keys(invalidos).length === 0) {
      envio.mutate({ clienteId, marca, modelo, placaOuSerie, ...numeros });
    }
  }

  return (
    <>
      <Campo rotulo="Marca" value={marca} onChangeText={setMarca} erro={erros.marca} maxLength={100} />
      <Campo rotulo="Modelo" value={modelo} onChangeText={setModelo} erro={erros.modelo} maxLength={100} />
      <Campo
        rotulo="Placa ou número de série"
        value={placaOuSerie}
        onChangeText={setPlaca}
        erro={erros.placaOuSerie}
        autoCapitalize="characters"
        autoCorrect={false}
        maxLength={50}
      />
      <Campo rotulo="Ano (opcional)" value={ano} onChangeText={setAno} erro={erros.ano} keyboardType="number-pad" maxLength={4} />
      <Campo
        rotulo="Quilometragem (opcional)"
        value={quilometragem}
        onChangeText={setKm}
        erro={erros.quilometragem}
        keyboardType="number-pad"
        maxLength={11}
      />
      <ErroEnvio erro={envio.error} campos={['marca', 'modelo', 'placaOuSerie', 'ano', 'quilometragem']} />
      <Botao titulo="Salvar veículo" carregando={envio.isPending} onPress={salvar} />
    </>
  );
}
