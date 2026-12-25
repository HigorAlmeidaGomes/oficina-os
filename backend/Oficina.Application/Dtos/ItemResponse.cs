using Oficina.Domain.Entities;
using Oficina.Domain.Enums;

namespace Oficina.Application.Dtos;

/// <summary>Representação de um item lançado em uma ordem de serviço para a API.</summary>
/// <param name="Id">Identificador do item.</param>
/// <param name="Tipo">Natureza do item: peça ou mão de obra.</param>
/// <param name="Descricao">Descrição do item.</param>
/// <param name="Quantidade">Quantidade lançada.</param>
/// <param name="ValorUnitario">Valor unitário do item.</param>
/// <param name="Subtotal">Quantidade x valor unitário, arredondado para centavos.</param>
public sealed record ItemResponse(Guid Id, TipoItem Tipo, string Descricao, decimal Quantidade, decimal ValorUnitario,
    decimal Subtotal)
{
    /// <summary>
    /// Converte a entidade de domínio <see cref="ItemOS"/> para a resposta da API.
    /// </summary>
    /// <param name="i">Item de domínio a ser convertido. Não pode ser nulo.</param>
    /// <returns>Representação do item para a API.</returns>
    public static ItemResponse De(ItemOS i) =>
        new(i.Id, i.Tipo, i.Descricao, i.Quantidade, i.ValorUnitario, i.Subtotal);
}
