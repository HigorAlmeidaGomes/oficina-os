using System.Diagnostics.CodeAnalysis;
using Oficina.Domain.Exceptions;
using Oficina.Domain.Helpers;

namespace Oficina.Domain.ValueObjects;

/// <summary>
/// CPF ou CNPJ (numérico ou alfanumérico), armazenado sem máscara, em maiúsculas e com dígitos verificadores
/// conferidos.
/// </summary>
public sealed record Documento
{
    /// <summary>Cria a instância a partir de um número já validado.</summary>
    /// <param name="numero">Número do documento, sem máscara e já validado.</param>
    private Documento(string numero) => Numero = numero;

    /// <summary>Número do documento, sem máscara, em maiúsculas.</summary>
    public string Numero { get; }

    /// <summary>
    /// Cria um documento validando o CPF ou CNPJ informado.
    /// </summary>
    /// <param name="valor">CPF ou CNPJ, com ou sem máscara (pontos, barras, hífens ou espaços).</param>
    /// <returns>O documento validado e normalizado.</returns>
    /// <exception cref="ValidacaoException">Lançada quando o valor não é um CPF ou CNPJ válido.</exception>
    public static Documento Criar(string? valor) =>
        TentarCriar(valor, out var documento)
            ? documento
            : throw new ValidacaoException("documento", "CPF ou CNPJ inválido.");

    /// <summary>
    /// Tenta criar um documento sem lançar exceção.
    /// </summary>
    /// <param name="valor">CPF ou CNPJ, com ou sem máscara; nulo é tratado como vazio e rejeitado.</param>
    /// <param name="documento">Recebe o documento validado quando o retorno é verdadeiro; nulo caso contrário.</param>
    /// <returns>Verdadeiro quando o valor é um CPF ou CNPJ válido; falso caso contrário.</returns>
    public static bool TentarCriar(string? valor, [NotNullWhen(true)] out Documento? documento)
    {
        documento = null;
        var texto = valor?.Trim() ?? string.Empty;

        if (!texto.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '/' or ' '))
            return false;

        var numero = texto.SomenteLetrasEDigitos();
        if (!DocumentoHelper.CpfValido(numero) && !DocumentoHelper.CnpjValido(numero))
            return false;

        documento = new Documento(numero);
        return true;
    }

    /// <summary>Reconstrói um valor já validado (uso da persistência).</summary>
    /// <param name="numero">Número já validado e normalizado, vindo do armazenamento.</param>
    /// <returns>Instância do documento sem nova validação.</returns>
    public static Documento DoArmazenamento(string numero) => new(numero);

    // Não expõe o número em logs.
    /// <summary>Representação segura para logs, que não revela o número do documento.</summary>
    /// <returns>Texto fixo <c>Documento(***)</c>.</returns>
    public override string ToString() => "Documento(***)";
}
