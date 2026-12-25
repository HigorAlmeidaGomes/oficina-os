namespace Oficina.Domain.Helpers;

/// <summary>Operações comuns sobre textos.</summary>
public static class TextoHelper
{
    /// <summary>Verifica se há caractere nulo, que o PostgreSQL não aceita em colunas de texto.</summary>
    /// <param name="texto">Texto a ser conferido.</param>
    /// <returns>Verdadeiro quando o texto contém o caractere '\0'.</returns>
    public static bool ContemCaractereNulo(this string texto) => texto.Contains('\0');

    /// <summary>
    /// Mantém somente os dígitos ASCII (0 a 9) do texto.
    /// </summary>
    /// <param name="texto">Texto de origem. Não pode ser nulo.</param>
    /// <returns>Sequência com apenas os dígitos encontrados, na mesma ordem (pode ser vazia).</returns>
    public static string SomenteDigitos(this string texto) =>
        new(texto.Where(char.IsAsciiDigit).ToArray());

    /// <summary>Mantém letras e dígitos ASCII, com as letras em maiúsculas.</summary>
    /// <param name="texto">Texto de origem. Não pode ser nulo.</param>
    /// <returns>Texto apenas com letras e dígitos ASCII, em maiúsculas (pode ser vazio).</returns>
    public static string SomenteLetrasEDigitos(this string texto) =>
        new(texto.Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
}
