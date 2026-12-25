import { ActivityIndicator, StyleSheet, Text, View } from 'react-native';

import { useCores } from '@/theme';
import { interpretarErro } from '@/utils/problemDetails';

import { Botao } from './Botao';
import { Texto } from './Texto';

/**
 * Indicador de carregamento centralizado.
 *
 * @returns View com o indicador.
 */
export function Carregando() {
  const cores = useCores();
  return (
    <View style={estilos.centro}>
      <ActivityIndicator size="large" color={cores.primaria} accessibilityLabel="Carregando" />
    </View>
  );
}

/**
 * Mensagem centralizada para listas sem itens.
 *
 * @param props - propriedades da mensagem.
 * @param props.mensagem - texto exibido.
 * @returns View com a mensagem.
 */
export function Vazio({ mensagem }: { mensagem: string }) {
  return (
    <View style={estilos.centro}>
      <Texto tipo="suave" style={estilos.mensagem}>
        {mensagem}
      </Texto>
    </View>
  );
}

/**
 * Aviso em caixa com borda. Com erro, usa a cor de perigo.
 *
 * @param props - propriedades do aviso.
 * @param props.mensagem - texto do aviso.
 * @param props.erro - true para destacar como erro.
 * @returns View com role de alerta.
 */
export function Aviso({ mensagem, erro }: { mensagem: string; erro?: boolean }) {
  const cores = useCores();
  return (
    <View
      accessibilityRole="alert"
      style={[
        estilos.aviso,
        erro ? { borderColor: cores.perigo } : { borderColor: cores.borda, backgroundColor: cores.avisoFundo },
      ]}>
      <Text style={{ color: erro ? cores.perigo : cores.texto, fontSize: 16 }}>{mensagem}</Text>
    </View>
  );
}

/**
 * Mostra a falha de uma carga de dados e um botão para tentar de novo.
 *
 * @param props - propriedades da falha.
 * @param props.erro - erro capturado na carga.
 * @param props.onTentar - ação do botão Tentar novamente.
 * @returns View com o aviso e o botão.
 */
export function FalhaCarregamento({ erro, onTentar }: { erro: unknown; onTentar: () => void }) {
  return (
    <View style={estilos.centro}>
      <Aviso erro mensagem={interpretarErro(erro).mensagem} />
      <Botao titulo="Tentar novamente" onPress={onTentar} />
    </View>
  );
}

/**
 * Mensagem geral de um envio, omitida quando o erro já aparece junto de um campo do formulário.
 *
 * @param props - propriedades do erro de envio.
 * @param props.erro - erro da mutação, ou nada quando não houve falha.
 * @param props.campos - nomes dos campos que já exibem o erro. Padrão: lista vazia.
 * @returns Aviso com a mensagem, ou null quando não há erro ou todos os erros já aparecem nos campos.
 */
export function ErroEnvio({ erro, campos = [] }: { erro: unknown; campos?: string[] }) {
  if (!erro) return null;
  const { mensagem, campos: comErro } = interpretarErro(erro);
  const nomes = Object.keys(comErro);
  if (nomes.length > 0 && nomes.every((nome) => campos.includes(nome))) return null;
  return <Aviso erro mensagem={mensagem} />;
}

const estilos = StyleSheet.create({
  centro: { padding: 24, gap: 16, alignItems: 'stretch', justifyContent: 'center' },
  mensagem: { textAlign: 'center' },
  aviso: { borderWidth: 1.5, borderRadius: 10, padding: 12 },
});
