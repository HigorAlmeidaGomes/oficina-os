import { QueryClientProvider } from '@tanstack/react-query';
import { DarkTheme, DefaultTheme, Stack, ThemeProvider } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { useEffect } from 'react';
import { useColorScheme, View } from 'react-native';

import { Carregando } from '@/components/Estados';
import { useSessao } from '@/hooks/useSessao';
import { sessao as gerenciador } from '@/services/api';
import { queryClient } from '@/services/queryClient';
import { useCores } from '@/theme';

/**
 * Layout raiz do app. Mostra carregamento até a sessão salva ser lida; depois, as telas protegidas (com
 * sessão) ou o login.
 *
 * @returns Árvore de providers e rotas, ou o indicador de carregamento.
 */
export default function LayoutRaiz() {
  const { carregada, sessao } = useSessao();
  const escuro = useColorScheme() === 'dark';
  const cores = useCores();
  const base = escuro ? DarkTheme : DefaultTheme;

  useEffect(() => {
    void gerenciador.carregar();
  }, []);

  if (!carregada) {
    return (
      <View style={{ flex: 1, justifyContent: 'center', backgroundColor: cores.fundo }}>
        <Carregando />
      </View>
    );
  }

  return (
    <QueryClientProvider client={queryClient}>
      <ThemeProvider
        value={{
          ...base,
          colors: {
            ...base.colors,
            primary: cores.primaria,
            background: cores.fundo,
            card: cores.superficie,
            text: cores.texto,
            border: cores.borda,
          },
        }}>
        <Stack>
          <Stack.Protected guard={!!sessao}>
            <Stack.Screen name="(tabs)" options={{ headerShown: false, title: 'Início' }} />
            <Stack.Screen name="os/[id]" options={{ title: 'Ordem de serviço' }} />
            <Stack.Screen name="cliente/[id]" options={{ title: 'Cliente' }} />
          </Stack.Protected>
          <Stack.Protected guard={!sessao}>
            <Stack.Screen name="(auth)/login" options={{ headerShown: false }} />
          </Stack.Protected>
        </Stack>
        <StatusBar style="auto" />
      </ThemeProvider>
    </QueryClientProvider>
  );
}
