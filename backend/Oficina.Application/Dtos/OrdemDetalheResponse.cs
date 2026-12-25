using Oficina.Domain.Entities;
using Oficina.Domain.Enums;

namespace Oficina.Application.Dtos;

/// <summary>Representação completa de uma ordem de serviço para a API, com itens, checklist e fotos.</summary>
/// <param name="Id">Identificador da OS.</param>
/// <param name="NumeroSequencial">Número sequencial legível da OS.</param>
/// <param name="Status">Status atual da OS.</param>
/// <param name="ProximosStatus">Transições aceitas neste momento, já filtradas pelas regras de domínio.</param>
/// <param name="RelatoCliente">Relato do cliente.</param>
/// <param name="DiagnosticoTecnico">Diagnóstico técnico; nulo enquanto não informado.</param>
/// <param name="PrevisaoEntrega">Previsão de entrega em UTC; nulo quando não definida.</param>
/// <param name="CriadoEm">Instante de abertura da OS.</param>
/// <param name="AtualizadoEm">Instante da última alteração.</param>
/// <param name="ValorTotal">Soma dos subtotais de todos os itens.</param>
/// <param name="Cliente">Cliente dono da OS.</param>
/// <param name="Veiculo">Veículo/equipamento atendido.</param>
/// <param name="Itens">Itens lançados, ordenados por descrição e depois por identificador.</param>
/// <param name="Checklist">Itens do checklist da OS.</param>
/// <param name="Fotos">Fotos de evidência da OS.</param>
public sealed record OrdemDetalheResponse(Guid Id, int NumeroSequencial, StatusOS Status,
    IReadOnlyList<StatusOS> ProximosStatus, string RelatoCliente, string? DiagnosticoTecnico,
    DateTimeOffset? PrevisaoEntrega, DateTimeOffset CriadoEm, DateTimeOffset AtualizadoEm, decimal ValorTotal,
    ClienteResponse Cliente, VeiculoResponse Veiculo, IReadOnlyList<ItemResponse> Itens,
    IReadOnlyList<ChecklistResponse> Checklist, IReadOnlyList<FotoResponse> Fotos)
{
    /// <summary>
    /// Converte a OS de domínio para a resposta detalhada da API. Exige que cliente e veículo estejam carregados.
    /// </summary>
    /// <param name="o">Ordem de serviço de domínio, com <see cref="OrdemServico.Cliente"/> e
    /// <see cref="OrdemServico.Veiculo"/> preenchidos.</param>
    /// <returns>Representação detalhada da OS para a API.</returns>
    /// <exception cref="NullReferenceException">
    /// Lançada se cliente ou veículo não foram carregados na OS (o operador <c>!</c> é usado sem verificação).
    /// </exception>
    public static OrdemDetalheResponse De(OrdemServico o) => new(o.Id, o.NumeroSequencial, o.Status, o.ProximosStatus,
        o.RelatoCliente, o.DiagnosticoTecnico, o.PrevisaoEntrega, o.CriadoEm, o.AtualizadoEm, o.ValorTotal,
        ClienteResponse.De(o.Cliente!), VeiculoResponse.De(o.Veiculo!),
        o.Itens.OrderBy(i => i.Descricao).ThenBy(i => i.Id).Select(ItemResponse.De).ToList(),
        o.Checklist.Select(c => new ChecklistResponse(c.Id, c.Categoria, c.Descricao, c.Status, c.Observacao)).ToList(),
        o.Fotos.Select(f => new FotoResponse(f.Id, f.UrlArquivo, f.Etapa, f.Legenda)).ToList());
}
