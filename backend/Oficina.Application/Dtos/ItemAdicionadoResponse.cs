namespace Oficina.Application.Dtos;

/// <summary>Resposta ao lançar um item na ordem de serviço, com o total atualizado da OS.</summary>
/// <param name="Item">Item recém-lançado.</param>
/// <param name="ValorTotal">Valor total da OS após a inclusão do item.</param>
public sealed record ItemAdicionadoResponse(ItemResponse Item, decimal ValorTotal);
