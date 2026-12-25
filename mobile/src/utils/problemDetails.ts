import { isAxiosError } from 'axios';

/**
 * Erro normalizado para exibição na interface.
 */
export interface ErroApi {
  /**
   * Status HTTP. Ausente quando não houve resposta da API.
   */
  status?: number;
  /**
   * Texto principal exibido ao usuário.
   */
  mensagem: string;
  /** Primeira mensagem de cada campo, com o nome em camelCase. */
  campos: Record<string, string>;
}

/**
 * Corpo de erro devolvido pela API (formato ProblemDetails).
 */
interface ProblemDetails {
  /**
   * Mensagem de erro enviada pela API. Usada quando o status não é 5xx nem 429.
   */
  detail?: string;
  /**
   * Erros de validação por campo. A chave é o nome do campo; "$" indica erro de desserialização.
   */
  errors?: Record<string, string[]>;
}

/**
 * Converte qualquer erro, em geral do Axios, em mensagem amigável e erros por campo.
 * Sem resposta, indica falta de conexão. Status 5xx e 429 usam textos fixos; os demais usam o detail da API,
 * se houver.
 *
 * @param erro - erro capturado, de qualquer tipo.
 * @returns Erro normalizado com status (quando houver), mensagem e campos.
 */
export function interpretarErro(erro: unknown): ErroApi {
  if (!isAxiosError(erro)) {
    return { mensagem: erro instanceof Error ? erro.message : 'Erro inesperado.', campos: {} };
  }
  if (!erro.response) {
    return { mensagem: 'Sem conexão com o servidor. Verifique a rede e tente novamente.', campos: {} };
  }

  const status = erro.response.status;
  const corpo = (erro.response.data ?? {}) as ProblemDetails;
  const campos: Record<string, string> = {};

  for (const [chave, mensagens] of Object.entries(corpo.errors ?? {})) {
    const desserializacao = chave.startsWith('$');
    const nome = chave.replace(/^\$\.?/, '');
    const campo = nome.charAt(0).toLowerCase() + nome.slice(1);
    const mensagem = desserializacao ? 'Valor inválido.' : mensagens[0];
    if (mensagem) campos[campo] = mensagem;
  }

  const padrao: Record<number, string> = {
    400: Object.values(campos)[0] ?? 'Dados inválidos. Revise o que foi informado.',
    401: 'Sessão inválida. Entre novamente.',
    404: 'Registro não encontrado.',
    409: 'A operação conflita com o estado atual do registro. Atualize e tente novamente.',
    429: 'Muitas tentativas. Aguarde um minuto e tente novamente.',
  };

  let mensagem: string;
  if (status >= 500) mensagem = 'Erro no servidor. Tente novamente em instantes.';
  else if (status === 429) mensagem = padrao[429]!;
  else mensagem = corpo.detail ?? padrao[status] ?? 'Não foi possível concluir a operação.';

  return { status, mensagem, campos };
}
