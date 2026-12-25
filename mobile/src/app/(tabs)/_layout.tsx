import { Ionicons } from '@expo/vector-icons';
import { Tabs } from 'expo-router/js-tabs';
import { Pressable, Text } from 'react-native';

import { sair } from '@/services/authService';
import { ALVO_TOQUE, useCores } from '@/theme';

/**
 * Botão Sair no cabeçalho das abas. Encerra a sessão ao tocar.
 *
 * @returns Pressable com o texto Sair.
 */
function BotaoSair() {
  const cores = useCores();
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel="Sair da conta"
      onPress={() => void sair()}
      style={{ minHeight: ALVO_TOQUE, minWidth: ALVO_TOQUE, justifyContent: 'center', paddingHorizontal: 16 }}>
      <Text style={{ color: cores.primaria, fontSize: 16, fontWeight: '700' }}>Sair</Text>
    </Pressable>
  );
}

/**
 * Nome válido de ícone da biblioteca Ionicons.
 */
type Icone = keyof typeof Ionicons.glyphMap;

/**
 * Cria o componente de ícone de uma aba com o nome informado.
 *
 * @param nome - nome do ícone Ionicons.
 * @returns Componente que desenha o ícone da aba.
 */
function icone(nome: Icone) {
  /**
   * Componente de ícone da aba. A cor vem do tema das abas e é sempre uma string.
   *
   * @param props - cor e tamanho enviados pela aba.
   * @param props.color - cor do ícone, vinda do tema das abas.
   * @param props.size - tamanho do ícone.
   * @returns Ionicons com o nome da aba.
   */
  return function IconeDaAba({ color, size }: { color: unknown; size: number }) {
    return <Ionicons name={nome} color={color as string} size={size} />;
  };
}

/**
 * Layout das abas: Fila de OS, Nova OS e Clientes, com o botão Sair no cabeçalho.
 *
 * @returns Tabs configuradas.
 */
export default function LayoutAbas() {
  return (
    <Tabs screenOptions={{ headerRight: () => <BotaoSair /> }}>
      <Tabs.Screen name="index" options={{ title: 'Fila de OS', tabBarIcon: icone('list') }} />
      <Tabs.Screen name="nova-os" options={{ title: 'Nova OS', tabBarIcon: icone('add-circle') }} />
      <Tabs.Screen name="clientes" options={{ title: 'Clientes', tabBarIcon: icone('people') }} />
    </Tabs>
  );
}
