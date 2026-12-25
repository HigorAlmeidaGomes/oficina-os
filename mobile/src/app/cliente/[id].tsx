import { useQuery } from '@tanstack/react-query';
import { useLocalSearchParams } from 'expo-router';
import { useState } from 'react';

import { Botao } from '@/components/Botao';
import { Cartao } from '@/components/Cartao';
import { Carregando, FalhaCarregamento } from '@/components/Estados';
import { Formulario } from '@/components/Formulario';
import { Texto } from '@/components/Texto';
import { VeiculoForm } from '@/components/VeiculoForm';
import { VeiculosDoCliente } from '@/components/VeiculosDoCliente';
import { chaves } from '@/services/chaves';
import { obterCliente } from '@/services/clienteService';
import { formatarDocumento } from '@/utils/formato';

/**
 * Tela de detalhe do cliente: dados, veículos e cadastro de novo veículo.
 *
 * @returns Formulário com os dados e a lista de veículos, ou o carregamento ou a falha.
 */
export default function DetalheCliente() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const [cadastrando, setCadastrando] = useState(false);
  const consulta = useQuery({ queryKey: chaves.clientes.detalhe(id), queryFn: () => obterCliente(id) });

  if (consulta.isPending) return <Carregando />;
  if (!consulta.data) return <FalhaCarregamento erro={consulta.error} onTentar={() => void consulta.refetch()} />;
  const cliente = consulta.data;

  return (
    <Formulario>
      <Cartao>
        <Texto tipo="titulo">{cliente.nome}</Texto>
        <Texto>{formatarDocumento(cliente.documento)}</Texto>
        <Texto tipo="suave">{cliente.telefone}</Texto>
      </Cartao>

      <Texto tipo="subtitulo">Veículos e equipamentos</Texto>
      {cadastrando ? (
        <>
          <VeiculoForm clienteId={id} onCriado={() => setCadastrando(false)} />
          <Botao variante="secundario" titulo="Cancelar" onPress={() => setCadastrando(false)} />
        </>
      ) : (
        <>
          <Botao titulo="Novo veículo ou equipamento" onPress={() => setCadastrando(true)} />
          <VeiculosDoCliente clienteId={id} />
        </>
      )}
    </Formulario>
  );
}
