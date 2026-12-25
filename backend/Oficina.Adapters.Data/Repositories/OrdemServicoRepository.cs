using Microsoft.EntityFrameworkCore;
using Oficina.Adapters.Data.Helpers;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Ports;

namespace Oficina.Adapters.Data.Repositories;

/// <summary>
/// Repositório EF Core de OrdemServico: busca completa com relações, listagem paginada com filtros e inclusão.
/// </summary>
/// <param name="db">Contexto EF Core usado para as consultas e alterações. Não nulo.</param>
public sealed class OrdemServicoRepository(OficinaDbContext db) : IOrdemServicoRepository
{
    /// <summary>
    /// Busca uma ordem com cliente, veículo, itens, checklist e fotos carregados em consultas separadas.
    /// </summary>
    /// <param name="id">Identificador da ordem de serviço.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Ordem completa ou null se não existir.</returns>
    public Task<OrdemServico?> ObterCompletaAsync(Guid id, CancellationToken ct) =>
        db.Ordens
            .Include(o => o.Cliente)
            .Include(o => o.Veiculo)
            .Include(o => o.Itens)
            .Include(o => o.Checklist)
            .Include(o => o.Fotos)
            .AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Id == id, ct);

    /// <summary>
    /// Lista ordens paginadas, da mais recente para a mais antiga (NumeroSequencial decrescente). Filtra por status
    /// e, com busca, pelo nome do cliente ou pela placa/série do veículo.
    /// </summary>
    /// <param name="status">Status a filtrar. Nulo não aplica filtro.</param>
    /// <param name="busca">
    /// Termo buscado no nome do cliente e na placa/série. Nulo ou somente espaços não aplica filtro.
    /// </param>
    /// <param name="pagina">Número da página, começando em 1.</param>
    /// <param name="tamanho">Quantidade de itens por página.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Página de ordens, com cliente, veículo e itens carregados, e o total de registros do filtro.</returns>
    public Task<Pagina<OrdemServico>> ListarAsync(StatusOS? status, string? busca, int pagina, int tamanho,
        CancellationToken ct)
    {
        var consulta = db.Ordens.AsNoTracking();

        if (status is { } s)
            consulta = consulta.Where(o => o.Status == s);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var nome = ConsultaHelper.Contem(busca.Trim());
            var placa = ConsultaHelper.ContemPlaca(busca);
            consulta = consulta.Where(o => EF.Functions.ILike(o.Cliente!.Nome, nome, ConsultaHelper.Escape)
                                           || EF.Functions.ILike(o.Veiculo!.PlacaOuSerie, placa, ConsultaHelper.Escape));
        }

        return consulta.PaginarAsync(pagina, tamanho,
            q => q.OrderByDescending(o => o.NumeroSequencial)
                .Include(o => o.Cliente)
                .Include(o => o.Veiculo)
                .Include(o => o.Itens)
                .AsSplitQuery(), ct);
    }

    /// <summary>Registra uma nova ordem no contexto; a gravação ocorre ao salvar a unidade de trabalho.</summary>
    /// <param name="ordem">Ordem de serviço a incluir. Não nula.</param>
    public void Adicionar(OrdemServico ordem) => db.Ordens.Add(ordem);
}
