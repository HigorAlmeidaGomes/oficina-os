namespace Oficina.Domain.Helpers;

/// <summary>
/// Conferência dos dígitos verificadores de CPF e CNPJ. Recebe o número sem máscara e em maiúsculas.
/// Para criar um documento, use <see cref="ValueObjects.Documento"/>.
/// </summary>
public static class DocumentoHelper
{
    /// <summary>Pesos do cálculo dos dígitos verificadores do CNPJ, da esquerda para a direita (13 posições).</summary>
    private static readonly int[] PesosCnpj = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    /// <summary>
    /// Confere um CPF: 11 dígitos numéricos, não todos iguais, com os dois dígitos verificadores corretos.
    /// </summary>
    /// <param name="numero">CPF sem máscara. Não pode ser nulo.</param>
    /// <returns>Verdadeiro quando o CPF é válido; falso caso contrário.</returns>
    public static bool CpfValido(string numero)
    {
        if (numero.Length != 11 || !numero.All(char.IsAsciiDigit) || numero.Distinct().Count() == 1)
            return false;

        for (var posicao = 9; posicao <= 10; posicao++)
        {
            var soma = 0;
            for (var i = 0; i < posicao; i++)
                soma += (numero[i] - '0') * (posicao + 1 - i);

            if (numero[posicao] - '0' != soma * 10 % 11 % 10)
                return false;
        }

        return true;
    }

    /// <summary>
    /// CNPJ numérico ou alfanumérico: 12 posições [0-9A-Z] e 2 dígitos verificadores numéricos. Cada caractere
    /// vale o código ASCII menos 48.
    /// </summary>
    /// <param name="numero">CNPJ sem máscara, em maiúsculas. Não pode ser nulo.</param>
    /// <returns>Verdadeiro quando o CNPJ tem formato e dígitos verificadores válidos; falso caso contrário.</returns>
    public static bool CnpjValido(string numero)
    {
        if (numero.Length != 14
            || !numero.All(c => char.IsAsciiDigit(c) || char.IsAsciiLetterUpper(c))
            || !numero.Skip(12).All(char.IsAsciiDigit)
            || numero.Distinct().Count() == 1)
            return false;

        for (var posicao = 12; posicao <= 13; posicao++)
        {
            var soma = 0;
            for (var i = 0; i < posicao; i++)
                soma += (numero[i] - '0') * PesosCnpj[PesosCnpj.Length - posicao + i];

            var resto = soma % 11;
            if (numero[posicao] - '0' != (resto < 2 ? 0 : 11 - resto))
                return false;
        }

        return true;
    }
}
