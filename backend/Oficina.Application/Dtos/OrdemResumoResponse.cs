using Oficina.Domain.Entities;
using Oficina.Domain.Enums;

namespace Oficina.Application.Dtos;

/// <summary>Representação resumida de uma ordem de serviço, usada em listagens.</summary>
/// <param name="Id">Identificador da OS.</param>
/// <param name="NumeroSequencial">Número sequencial legível da OS.</param>
/// <param name="Status">Status atual da OS.</param>
/// <param name="RelatoCliente">Relato do cliente.</param>
/// <param name="ClienteId">Id do cliente dono da OS.</param>
/// <param name="ClienteNome">Nome do cliente dono da OS.</param>
/// <param name="VeiculoId">Id do veículo/equipamento atendido.</param>
/// <param name="Marca">Marca do veículo/equipamento.</param>
/// <param name="Modelo">Modelo do veículo/equipamento.</param>
/// <param name="PlacaOuSerie">Placa ou número de série do veículo/equipamento.</param>
/// <param name="ValorTotal">Soma dos subtotais dos itens da OS.</param>
/// <param name="PrevisaoEntrega">Previsão de entrega em UTC; nulo quando não definida.</param>
/// <param name="CriadoEm">Instante de abertura da OS.</param>
public sealed record OrdemResumoResponse(Guid Id, int NumeroSequencial, StatusOS Status, string RelatoCliente,
    Guid ClienteId, string ClienteNome, Guid VeiculoId, string Marca, string Modelo, string PlacaOuSerie,
    decimal ValorTotal, DateTimeOffset? PrevisaoEntrega, DateTimeOffset CriadoEm)
{
    /// <summary>
    /// Converte a OS de domínio para o resumo da API. Exige que cliente e veículo estejam carregados.
    /// </summary>
    /// <param name="o">Ordem de serviço de domínio, com cliente e veículo preenchidos.</param>
    /// <returns>Representação resumida da OS para a API.</returns>
    /// <exception cref="NullReferenceException">
    /// Lançada se cliente ou veículo não foram carregados na OS (o operador <c>!</c> é usado sem verificação).
    /// </exception>
    public static OrdemResumoResponse De(OrdemServico o) => new(o.Id, o.NumeroSequencial, o.Status, o.RelatoCliente,
        o.ClienteId, o.Cliente!.Nome, o.VeiculoId, o.Veiculo!.Marca, o.Veiculo.Modelo, o.Veiculo.PlacaOuSerie,
        o.ValorTotal, o.PrevisaoEntrega, o.CriadoEm);
}
