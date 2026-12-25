using Oficina.Domain.Entities;

namespace Oficina.Application.Dtos;

/// <summary>Representação de um cliente para a API.</summary>
/// <param name="Id">Identificador do cliente.</param>
/// <param name="Nome">Nome do cliente.</param>
/// <param name="Telefone">Telefone normalizado, somente dígitos.</param>
/// <param name="Documento">CPF ou CNPJ sem máscara.</param>
/// <param name="CriadoEm">Instante de criação do cadastro.</param>
public sealed record ClienteResponse(Guid Id, string Nome, string Telefone, string Documento, DateTimeOffset CriadoEm)
{
    /// <summary>
    /// Converte a entidade de domínio <see cref="Cliente"/> para a resposta da API.
    /// </summary>
    /// <param name="c">Cliente de domínio a ser convertido. Não pode ser nulo.</param>
    /// <returns>Representação do cliente para a API.</returns>
    public static ClienteResponse De(Cliente c) => new(c.Id, c.Nome, c.Telefone, c.Documento.Numero, c.CriadoEm);
}
