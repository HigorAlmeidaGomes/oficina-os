import { router } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, View } from 'react-native';

import { Botao } from '@/components/Botao';
import { Campo } from '@/components/Campo';
import { ClienteForm } from '@/components/ClienteForm';
import { Formulario } from '@/components/Formulario';
import { ListaPaginada } from '@/components/ListaPaginada';
import { CartaoCliente } from '@/components/SeletorCliente';
import { useDebounce } from '@/hooks/useDebounce';
import { usePaginado } from '@/hooks/usePaginado';
import { chaves } from '@/services/chaves';
import { listarClientes } from '@/services/clienteService';
import { useCores } from '@/theme';
import type { Cliente } from '@/types/api';

/**
 * Abre a tela de detalhe do cliente.
 *
 * @param cliente - cliente a abrir.
 * @returns Resultado de router.push, sem uso.
 */
const abrir = (cliente: Cliente) => router.push({ pathname: '/cliente/[id]', params: { id: cliente.id } });

/**
 * Aba de clientes: busca com lista paginada e cadastro de novo cliente.
 *
 * @returns Formulário de cadastro ou a lista de clientes.
 */
export default function Clientes() {
  const cores = useCores();
  const [busca, setBusca] = useState('');
  const [cadastrando, setCadastrando] = useState(false);
  const termo = useDebounce(busca.trim());
  const consulta = usePaginado(chaves.clientes.lista(termo), (pagina) => listarClientes(termo, pagina));

  if (cadastrando) {
    return (
      <Formulario>
        <ClienteForm
          onCriado={(cliente) => {
            setCadastrando(false);
            abrir(cliente);
          }}
        />
        <Botao variante="secundario" titulo="Cancelar" onPress={() => setCadastrando(false)} />
      </Formulario>
    );
  }

  return (
    <View style={[estilos.cheio, { backgroundColor: cores.fundo }]}>
      <View style={estilos.topo}>
        <Campo rotulo="Buscar cliente" value={busca} onChangeText={setBusca} autoCorrect={false} />
        <Botao titulo="Novo cliente" onPress={() => setCadastrando(true)} />
      </View>
      <ListaPaginada
        consulta={consulta}
        vazio="Nenhum cliente encontrado."
        renderizar={(cliente) => <CartaoCliente cliente={cliente} onPress={() => abrir(cliente)} />}
      />
    </View>
  );
}

const estilos = StyleSheet.create({
  cheio: { flex: 1 },
  topo: { paddingHorizontal: 16, paddingTop: 12, gap: 10 },
});
