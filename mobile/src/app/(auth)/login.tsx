import { useMutation } from '@tanstack/react-query';
import { useState } from 'react';
import { KeyboardAvoidingView, ScrollView, StyleSheet } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';

import { Botao } from '@/components/Botao';
import { Campo } from '@/components/Campo';
import { ErroEnvio } from '@/components/Estados';
import { Texto } from '@/components/Texto';
import { entrar } from '@/services/authService';
import { useCores } from '@/theme';

/**
 * Tela de login. Ao entrar, a sessão é gravada e o layout raiz troca para as abas.
 *
 * @returns SafeAreaView com os campos de login e senha e o botão Entrar.
 */
export default function Login() {
  const cores = useCores();
  const [login, setLogin] = useState('');
  const [senha, setSenha] = useState('');
  const envio = useMutation({ mutationFn: entrar, gcTime: 0 });
  /**
   * Envia as credenciais, com o login sem espaços nas bordas.
   *
   * @returns Nada; dispara o envio da mutação.
   */
  const enviar = () => envio.mutate({ login: login.trim(), senha });

  return (
    <SafeAreaView style={[estilos.cheio, { backgroundColor: cores.fundo }]}>
      <KeyboardAvoidingView behavior="padding" style={estilos.cheio}>
        <ScrollView keyboardShouldPersistTaps="handled" contentContainerStyle={estilos.conteudo}>
          <Texto tipo="titulo">Oficina OS</Texto>
          <Campo
            rotulo="Login"
            value={login}
            onChangeText={setLogin}
            autoCapitalize="none"
            autoCorrect={false}
            autoComplete="username"
            returnKeyType="next"
          />
          <Campo
            rotulo="Senha"
            value={senha}
            onChangeText={setSenha}
            secureTextEntry
            autoCapitalize="none"
            autoComplete="current-password"
            onSubmitEditing={enviar}
          />
          <ErroEnvio erro={envio.error} />
          <Botao titulo="Entrar" carregando={envio.isPending} desabilitado={!login.trim() || !senha} onPress={enviar} />
        </ScrollView>
      </KeyboardAvoidingView>
    </SafeAreaView>
  );
}

const estilos = StyleSheet.create({
  cheio: { flex: 1 },
  conteudo: { flexGrow: 1, justifyContent: 'center', padding: 24, gap: 14 },
});
