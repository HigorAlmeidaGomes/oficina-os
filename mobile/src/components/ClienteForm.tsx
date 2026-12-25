import { useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';

import { chaves } from '@/services/chaves';
import { criarCliente } from '@/services/clienteService';
import type { Cliente } from '@/types/api';
import { interpretarErro } from '@/utils/problemDetails';

import { Botao } from './Botao';
import { Campo } from './Campo';
import { ErroEnvio } from './Estados';

/**
 * Formulário de cadastro de cliente: nome, telefone e CPF ou CNPJ. Ao salvar, envia o cadastro.
 * O documento é enviado em maiúsculas. Erros de campo vêm da API.
 *
 * @param props - propriedades do formulário.
 * @param props.onCriado - chamada com o cliente cadastrado.
 * @returns Campos, mensagem de erro e botão de salvar.
 */
export function ClienteForm({ onCriado }: { onCriado: (cliente: Cliente) => void }) {
  const [nome, setNome] = useState('');
  const [telefone, setTelefone] = useState('');
  const [documento, setDocumento] = useState('');
  const queryClient = useQueryClient();

  const envio = useMutation({
    mutationFn: criarCliente,
    /**
     * Após o cadastro, invalida a lista de clientes e chama onCriado.
     *
     * @param cliente - cliente recém-cadastrado.
     */
    async onSuccess(cliente) {
      await queryClient.invalidateQueries({ queryKey: chaves.clientes.todos });
      onCriado(cliente);
    },
  });
  const erros = envio.error ? interpretarErro(envio.error).campos : {};

  return (
    <>
      <Campo rotulo="Nome" value={nome} onChangeText={setNome} erro={erros.nome} autoCapitalize="words" maxLength={150} />
      <Campo rotulo="Telefone" value={telefone} onChangeText={setTelefone} erro={erros.telefone} keyboardType="phone-pad" maxLength={25} />
      {/* CNPJ pode ter letras: teclado comum e nada é removido. A API valida os dígitos. */}
      <Campo
        rotulo="CPF ou CNPJ"
        value={documento}
        onChangeText={setDocumento}
        erro={erros.documento}
        autoCapitalize="characters"
        autoCorrect={false}
        maxLength={18}
      />
      <ErroEnvio erro={envio.error} campos={['nome', 'telefone', 'documento']} />
      <Botao
        titulo="Salvar cliente"
        carregando={envio.isPending}
        onPress={() => envio.mutate({ nome, telefone, documento: documento.toUpperCase() })}
      />
    </>
  );
}
