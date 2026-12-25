using Oficina.Domain.Enums;

namespace Oficina.Application.Dtos;

/// <summary>Dados recebidos para lançar um item (peça ou serviço) em uma ordem de serviço.</summary>
/// <param name="Tipo">Natureza do item: peça ou mão de obra. Obrigatório.</param>
/// <param name="Descricao">Descrição do item. Obrigatória, até 200 caracteres.</param>
/// <param name="Quantidade">Quantidade maior que zero, com até 3 casas decimais. Obrigatória.</param>
/// <param name="ValorUnitario">Valor unitário não negativo, com até 2 casas decimais. Obrigatório.</param>
public sealed record AdicionarItemRequest(TipoItem? Tipo, string? Descricao, decimal? Quantidade, decimal? ValorUnitario);
