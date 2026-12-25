const moeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const numero = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 3 });

/**
 * Formata um valor em reais (R$) no padrão pt-BR.
 *
 * @param valor - valor monetário.
 * @returns Texto formatado, como "R$ 1.234,56".
 */
export const formatarMoeda = (valor: number) => moeda.format(valor);
/**
 * Formata um número no padrão pt-BR, com até três casas decimais.
 *
 * @param valor - número a formatar.
 * @returns Texto formatado.
 */
export const formatarNumero = (valor: number) => numero.format(valor);

/**
 * Completa um número com zero à esquerda até dois dígitos.
 *
 * @param n - número a formatar.
 * @returns Texto com pelo menos dois dígitos.
 */
const doisDigitos = (n: number) => String(n).padStart(2, '0');

/**
 * Formata uma data ISO como dd/mm/aaaa hh:mm, no fuso do aparelho.
 *
 * @param iso - data em formato ISO 8601.
 * @returns Texto no formato dd/mm/aaaa hh:mm.
 */
export function formatarDataHora(iso: string): string {
  const d = new Date(iso);
  return `${doisDigitos(d.getDate())}/${doisDigitos(d.getMonth() + 1)}/${d.getFullYear()} ${doisDigitos(d.getHours())}:${doisDigitos(d.getMinutes())}`;
}

/**
 * dd/mm/aaaa ou dd/mm/aaaa hh:mm no fuso do aparelho, convertido para ISO em UTC.
 * Sem hora, assume 18:00. Retorna null se a data não existir.
 *
 * @param texto - data digitada pelo usuário.
 * @returns Data em ISO 8601 (UTC), ou null se o texto for inválido ou a data não existir.
 */
export function interpretarDataHora(texto: string): string | null {
  const m = /^(\d{2})\/(\d{2})\/(\d{4})(?:\s+(\d{2}):(\d{2}))?$/.exec(texto.trim());
  if (!m) return null;
  const [dia, mes, ano, hora, minuto] = [m[1], m[2], m[3], m[4] ?? '18', m[5] ?? '00'].map(Number) as [
    number,
    number,
    number,
    number,
    number,
  ];
  const d = new Date(ano, mes - 1, dia, hora, minuto);
  const existe =
    d.getFullYear() === ano && d.getMonth() === mes - 1 && d.getDate() === dia && hora < 24 && minuto < 60;
  return existe ? d.toISOString() : null;
}

/**
 * CPF (11 dígitos) ou CNPJ, numérico ou alfanumérico (14). A validação dos dígitos é da API.
 *
 * @param documento - CPF ou CNPJ digitado, com ou sem pontuação.
 * @returns Documento formatado; se não reconhecido, o texto original.
 */
export function formatarDocumento(documento: string): string {
  const d = documento.replace(/[.\-/\s]/g, '').toUpperCase();
  if (/^\d{11}$/.test(d)) return d.replace(/(...)(...)(...)(..)/, '$1.$2.$3-$4');
  if (/^[0-9A-Z]{14}$/.test(d)) return d.replace(/(..)(...)(...)(....)(..)/, '$1.$2.$3/$4-$5');
  return documento;
}
