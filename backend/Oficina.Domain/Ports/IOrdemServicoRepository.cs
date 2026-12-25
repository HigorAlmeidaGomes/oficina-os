using Oficina.Domain.Entities;
using Oficina.Domain.Enums;

namespace Oficina.Domain.Ports;

/// <summary>Porta de persistência das ordens de serviço.</summary>
public interface IOrdemServicoRepository
{
    /// <summary>OS com cliente, veículo, itens, checklist e fotos.</summary>
    /// <param name="id">Identificador da ordem de serviço.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>A OS com os agregados carregados, ou nulo quando não existe.</returns>
    Task<OrdemServico?> ObterCompletaAsync(Guid id, CancellationToken ct);

    /// <summary>Lista ordens de serviço paginadas, com filtros opcionais por status e texto.</summary>
    /// <param name="status">Status para filtrar; nulo para todos os status.</param>
    /// <param name="busca">Texto para filtrar; nulo para não filtrar.</param>
    /// <param name="pagina">Número da página, a partir de 1.</param>
    /// <param name="tamanho">Quantidade de registros por página.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>A página de ordens de serviço e o total de registros que atendem ao filtro.</returns>
    Task<Pagina<OrdemServico>> ListarAsync(StatusOS? status, string? busca, int pagina, int tamanho, CancellationToken ct);

    /// <summary>Registra uma nova OS para ser gravada no próximo salvamento.</summary>
    /// <param name="ordem">Ordem de serviço a ser incluída. Não pode ser nula.</param>
    void Adicionar(OrdemServico ordem);
}
