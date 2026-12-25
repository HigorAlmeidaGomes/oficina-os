/**
 * Converte um número digitado em pt-BR. Vírgula é o separador decimal e ponto separa milhar
 * ("1.234,56"). Sem vírgula, grupos de três dígitos são milhar ("1.234"), desde que o primeiro não
 * comece por zero; um ponto isolado é aceito como decimal ("12.5", "0.500"), porque alguns teclados
 * não oferecem vírgula.
 * Retorna null quando o texto não é um número inequívoco.
 *
 * @param texto - valor digitado pelo usuário.
 * @returns Número interpretado, ou null se o texto for inválido.
 */
export function interpretarDecimal(texto: string): number | null {
  const limpo = texto.replace(/R\$/g, '').replace(/\s/g, '');
  if (/^(\d+|[1-9]\d{0,2}(\.\d{3})+)(,\d+)?$/.test(limpo)) {
    return Number(limpo.replace(/\./g, '').replace(',', '.'));
  }
  if (/^\d+\.\d+$/.test(limpo)) return Number(limpo);
  return null;
}

/**
 * Com três casas decimais, "1.250" tanto pode ser mil duzentos e cinquenta quanto um e um quarto.
 * Como um item não pode ser removido, a quantidade nesse formato é recusada em vez de adivinhada.
 *
 * @param texto - valor digitado pelo usuário.
 * @returns true se o texto está no formato ambíguo de três casas decimais.
 */
export const quantidadeAmbigua = (texto: string) => /^[1-9]\d{0,2}\.\d{3}$/.test(texto.replace(/\s/g, ''));

/**
 * Interpreta uma quantidade. Recusa o formato ambíguo em vez de adivinhar.
 *
 * @param texto - valor digitado pelo usuário.
 * @returns Número interpretado, ou null se for ambíguo ou inválido.
 */
export const interpretarQuantidade = (texto: string) =>
  quantidadeAmbigua(texto) ? null : interpretarDecimal(texto);

/**
 * Interpreta o texto como inteiro.
 *
 * @param texto - valor digitado pelo usuário.
 * @returns Inteiro, ou null se não for número ou tiver parte decimal.
 */
export function interpretarInteiro(texto: string): number | null {
  const valor = interpretarDecimal(texto);
  return valor !== null && Number.isInteger(valor) ? valor : null;
}
