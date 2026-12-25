namespace Oficina.Application.Dtos;

/// <summary>Dados recebidos para criar ou atualizar um veículo/equipamento.</summary>
/// <param name="ClienteId">Id do cliente dono do bem. Obrigatório.</param>
/// <param name="Modelo">Modelo, até 100 caracteres. Obrigatório.</param>
/// <param name="Marca">Marca, até 100 caracteres. Obrigatória.</param>
/// <param name="PlacaOuSerie">Placa ou número de série, até 50 caracteres. Obrigatório.</param>
/// <param name="Ano">Ano de fabricação entre 1900 e o ano atual + 1; opcional.</param>
/// <param name="Quilometragem">Quilometragem não negativa; opcional.</param>
public sealed record VeiculoRequest(Guid? ClienteId, string? Modelo, string? Marca, string? PlacaOuSerie, int? Ano,
    int? Quilometragem);
