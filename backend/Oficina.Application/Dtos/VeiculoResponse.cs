using Oficina.Domain.Entities;

namespace Oficina.Application.Dtos;

/// <summary>Representação de um veículo/equipamento para a API.</summary>
/// <param name="Id">Identificador do veículo/equipamento.</param>
/// <param name="ClienteId">Id do cliente dono do bem.</param>
/// <param name="Modelo">Modelo do veículo/equipamento.</param>
/// <param name="Marca">Marca do veículo/equipamento.</param>
/// <param name="PlacaOuSerie">Placa ou número de série normalizado.</param>
/// <param name="Ano">Ano de fabricação; nulo quando não informado.</param>
/// <param name="Quilometragem">Quilometragem atual; nulo quando não informada.</param>
public sealed record VeiculoResponse(Guid Id, Guid ClienteId, string Modelo, string Marca, string PlacaOuSerie,
    int? Ano, int? Quilometragem)
{
    /// <summary>
    /// Converte a entidade de domínio <see cref="VeiculoEquipamento"/> para a resposta da API.
    /// </summary>
    /// <param name="v">Veículo/equipamento de domínio a ser convertido. Não pode ser nulo.</param>
    /// <returns>Representação do veículo/equipamento para a API.</returns>
    public static VeiculoResponse De(VeiculoEquipamento v) =>
        new(v.Id, v.ClienteId, v.Modelo, v.Marca, v.PlacaOuSerie, v.Ano, v.Quilometragem);
}
