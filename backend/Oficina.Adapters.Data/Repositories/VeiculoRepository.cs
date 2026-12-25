using Microsoft.EntityFrameworkCore;
using Oficina.Adapters.Data.Helpers;
using Oficina.Domain.Entities;
using Oficina.Domain.Ports;

namespace Oficina.Adapters.Data.Repositories;

/// <summary>
/// Repositório EF Core de VeiculoEquipamento: consulta por id, listagem paginada com filtros, verificações de
/// duplicidade e de vínculo, e inclusão/remoção.
/// </summary>
/// <param name="db">Contexto EF Core usado para as consultas e alterações. Não nulo.</param>
public sealed class VeiculoRepository(OficinaDbContext db) : IVeiculoRepository
{
    /// <summary>Busca um veículo pelo identificador.</summary>
    /// <param name="id">Identificador do veículo.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Veículo encontrado ou null se não existir.</returns>
    public Task<VeiculoEquipamento?> ObterAsync(Guid id, CancellationToken ct) =>
        db.Veiculos.FirstOrDefaultAsync(v => v.Id == id, ct);

    /// <summary>
    /// Lista veículos paginados, ordenados por placa/série e id. Filtra por cliente, se informado; com busca,
    /// compara a placa/série normalizada ou o texto em modelo e marca.
    /// </summary>
    /// <param name="clienteId">Cliente dono dos veículos. Nulo não aplica filtro.</param>
    /// <param name="busca">Termo de busca. Nulo ou somente espaços não aplica filtro.</param>
    /// <param name="pagina">Número da página, começando em 1.</param>
    /// <param name="tamanho">Quantidade de itens por página.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Página de veículos e o total de registros que atendem ao filtro.</returns>
    public Task<Pagina<VeiculoEquipamento>> ListarAsync(Guid? clienteId, string? busca, int pagina, int tamanho,
        CancellationToken ct)
    {
        var consulta = db.Veiculos.AsNoTracking();

        if (clienteId is { } id)
            consulta = consulta.Where(v => v.ClienteId == id);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var texto = ConsultaHelper.Contem(busca.Trim());
            var placa = ConsultaHelper.ContemPlaca(busca);
            consulta = consulta.Where(v => EF.Functions.ILike(v.PlacaOuSerie, placa, ConsultaHelper.Escape)
                                           || EF.Functions.ILike(v.Modelo, texto, ConsultaHelper.Escape)
                                           || EF.Functions.ILike(v.Marca, texto, ConsultaHelper.Escape));
        }

        return consulta.PaginarAsync(pagina, tamanho, q => q.OrderBy(v => v.PlacaOuSerie).ThenBy(v => v.Id), ct);
    }

    /// <summary>Verifica se a placa ou série já pertence a outro veículo.</summary>
    /// <param name="placaOuSerie">Placa ou série já normalizada para o formato gravado.</param>
    /// <param name="ignorarId">Identificador do veículo a desconsiderar. Nulo considera todos.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>true se outro veículo usa a placa ou série; false caso contrário.</returns>
    public Task<bool> PlacaEmUsoAsync(string placaOuSerie, Guid? ignorarId, CancellationToken ct) =>
        db.Veiculos.AnyAsync(v => v.PlacaOuSerie == placaOuSerie && v.Id != ignorarId, ct);

    /// <summary>Indica se há ordens de serviço vinculadas ao veículo, o que impede a remoção.</summary>
    /// <param name="id">Identificador do veículo.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>true se houver ao menos uma ordem vinculada; false caso contrário.</returns>
    public Task<bool> PossuiOrdensAsync(Guid id, CancellationToken ct) => db.Ordens.AnyAsync(o => o.VeiculoId == id, ct);

    /// <summary>Registra um novo veículo no contexto; a gravação ocorre ao salvar a unidade de trabalho.</summary>
    /// <param name="veiculo">Veículo a incluir. Não nulo.</param>
    public void Adicionar(VeiculoEquipamento veiculo) => db.Veiculos.Add(veiculo);
    /// <summary>Marca um veículo para remoção no contexto; a exclusão ocorre ao salvar a unidade de trabalho.</summary>
    /// <param name="veiculo">Veículo a remover. Não nulo.</param>
    public void Remover(VeiculoEquipamento veiculo) => db.Veiculos.Remove(veiculo);
}
