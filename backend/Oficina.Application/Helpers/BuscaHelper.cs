using Oficina.Domain.Exceptions;
using Oficina.Domain.Helpers;

namespace Oficina.Application.Helpers;

/// <summary>Validação do texto de busca enviado pelo cliente da API, reutilizada pelos serviços de listagem.</summary>
public static class BuscaHelper
{
    /// <summary>Recusa o caractere nulo, que o banco não aceita.</summary>
    /// <param name="busca">Texto de busca informado; nulo significa que não há filtro.</param>
    /// <returns>O mesmo texto recebido, quando válido; nulo quando <paramref name="busca"/> é nulo.</returns>
    /// <exception cref="ValidacaoException">Lançada quando o texto contém caractere nulo.</exception>
    public static string? Validar(string? busca) =>
        busca is null || !busca.ContemCaractereNulo()
            ? busca
            : throw new ValidacaoException("busca", "A busca contém caracteres inválidos.");
}
