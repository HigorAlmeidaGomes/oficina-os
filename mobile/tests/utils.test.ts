import { AxiosError, type AxiosResponse } from 'axios';

import { interpretarDecimal, interpretarInteiro, interpretarQuantidade, quantidadeAmbigua } from '@/utils/decimal';
import { formatarDocumento, interpretarDataHora } from '@/utils/formato';
import { interpretarErro } from '@/utils/problemDetails';

/**
 * Cria um AxiosError com a resposta HTTP simulada, para testar interpretarErro sem rede.
 *
 * @param status - código HTTP da resposta.
 * @param data - corpo da resposta.
 * @returns AxiosError com o status e o corpo informados.
 */
const erroHttp = (status: number, data: unknown) =>
  new AxiosError('erro', String(status), undefined, {}, { status, data } as AxiosResponse);

/**
 * Cenário: valores em formato pt-BR (vírgula decimal, ponto de milhar), com ou sem prefixo R$.
 * Resultado esperado: cada texto vira o número indicado.
 */
it.each([
  ['1,5', 1.5],
  ['120,50', 120.5],
  ['1.234,56', 1234.56],
  ['R$ 1.234,56', 1234.56],
  ['1.500', 1500],
  ['12.5', 12.5],
  ['7', 7],
])('interpreta "%s" como %d', (texto, esperado) => {
  expect(interpretarDecimal(texto)).toBe(esperado);
});

/**
 * Cenário: entradas vazias, com letras, com dois separadores decimais, negativas ou em notação científica.
 * Resultado esperado: nenhuma vira número; interpretarDecimal devolve null.
 */
it.each(['', 'abc', '1,2,3', '1,234.56', '12.34,5', '-1', '1e3'])('rejeita "%s"', (texto) => {
  expect(interpretarDecimal(texto)).toBeNull();
});

/**
 * Cenário: 45.000 (milhar) e 1,5 (decimal).
 * Resultado esperado: 45.000 vira 45000 e 1,5 é recusado como inteiro.
 */
it('só aceita inteiro onde se espera inteiro', () => {
  expect(interpretarInteiro('45.000')).toBe(45000);
  expect(interpretarInteiro('1,5')).toBeNull();
});

/**
 * Cenário: resposta 400 com erros por campo, incluindo a chave '$.ano' de desserialização.
 * Resultado esperado: documento recebe a mensagem da API e ano recebe 'Valor inválido.'
 */
it('mostra erros do ProblemDetails por campo', () => {
  const erro = interpretarErro(erroHttp(400, { errors: { Documento: ['CPF ou CNPJ inválido.'], '$.ano': ['x'] } }));

  expect(erro.campos).toEqual({ documento: 'CPF ou CNPJ inválido.', ano: 'Valor inválido.' });
});

/**
 * Cenário: 409 com detail, 409 sem corpo, 429, 500 com detail e erro de rede.
 * Resultado esperado: 409 usa o detail da API; 409 sem corpo e 429 usam texto fixo; o 500 não expõe o detail;
 * sem rede, avisa falta de conexão.
 */
it('usa o detail no 409 e mensagem própria no 429, 500 e sem rede', () => {
  expect(interpretarErro(erroHttp(409, { detail: 'Já existe um cliente com este documento.' })).mensagem).toBe(
    'Já existe um cliente com este documento.',
  );
  expect(interpretarErro(erroHttp(409, {})).mensagem).toContain('conflita');
  expect(interpretarErro(erroHttp(429, {})).mensagem).toContain('Muitas tentativas');
  expect(interpretarErro(erroHttp(500, { detail: 'interno' })).mensagem).not.toContain('interno');
  expect(interpretarErro(new AxiosError('Network Error')).mensagem).toContain('Sem conexão');
});

/**
 * Cenário: CPF numérico, CNPJ alfanumérico e texto fora do formato.
 * Resultado esperado: os documentos recebem pontuação; o texto desconhecido volta igual.
 */
it('formata CPF e CNPJ, inclusive alfanumérico, sem perder caracteres', () => {
  expect(formatarDocumento('12345678909')).toBe('123.456.789-09');
  expect(formatarDocumento('12ABC34501DE35')).toBe('12.ABC.345/01DE-35');
  expect(formatarDocumento('outro')).toBe('outro');
});

/**
 * Cenário: data com hora válida, data inexistente (31/02) e data em ISO.
 * Resultado esperado: a data local vira o ISO correspondente; a data inexistente e o formato ISO são
 * recusados.
 */
it('converte data local e recusa data inexistente', () => {
  expect(interpretarDataHora('05/01/2027 14:30')).toBe(new Date(2027, 0, 5, 14, 30).toISOString());
  expect(interpretarDataHora('31/02/2027')).toBeNull();
  expect(interpretarDataHora('2027-01-05')).toBeNull();
});

/**
 * Quantidade recusa o formato ambíguo; dinheiro e quilometragem o leem como milhar,
 * exceto quando começa por zero ("0.500" é sempre decimal).
 * Cenário: textos com ponto e vírgula, em diferentes combinações.
 * Resultado esperado: cada função devolve o valor indicado na tabela, ou null quando não se aplica.
 */
it.each([
  ['0.500', 0.5, 0.5, null],
  ['1.250', null, 1250, 1250],
  ['1,250', 1.25, 1.25, null],
  ['1.250,5', 1250.5, 1250.5, null],
  ['1.500', null, 1500, 1500],
])('"%s": quantidade %p, dinheiro %p, quilometragem %p', (texto, quantidade, dinheiro, km) => {
  expect(interpretarQuantidade(texto)).toBe(quantidade);
  expect(interpretarDecimal(texto)).toBe(dinheiro);
  expect(interpretarInteiro(texto)).toBe(km);
});

/**
 * Cenário: 1.250 (ambíguo), 0.500 e 1,250.
 * Resultado esperado: só 1.250 é marcado como ambíguo.
 */
it('só marca como ambíguo o ponto que pode ser milhar', () => {
  expect(quantidadeAmbigua('1.250')).toBe(true);
  expect(quantidadeAmbigua('0.500')).toBe(false);
  expect(quantidadeAmbigua('1,250')).toBe(false);
});
