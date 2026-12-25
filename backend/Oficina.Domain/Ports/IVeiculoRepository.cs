using Oficina.Domain.Entities;

namespace Oficina.Domain.Ports;

/// <summary>Porta de persistência dos veículos e equipamentos.</summary>
public interface IVeiculoRepository
{
    /// <summary>Obtém um veículo/equipamento pelo identificador.</summary>
    /// <param name="id">Identificador do veículo/equipamento.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O veículo/equipamento encontrado, ou nulo quando não existe.</returns>
    Task<VeiculoEquipamento?> ObterAsync(Guid id, CancellationToken ct);

    /// <summary>Lista veículos/equipamentos paginados, com filtros opcionais por cliente e texto.</summary>
    /// <param name="clienteId">Id do cliente para filtrar; nulo para todos os clientes.</param>
    /// <param name="busca">Texto para filtrar; nulo para não filtrar.</param>
    /// <param name="pagina">Número da página, a partir de 1.</param>
    /// <param name="tamanho">Quantidade de registros por página.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>A página de veículos/equipamentos e o total de registros que atendem ao filtro.</returns>
    Task<Pagina<VeiculoEquipamento>> ListarAsync(Guid? clienteId, string? busca, int pagina, int tamanho, CancellationToken ct);

    /// <summary>Verifica se uma placa ou número de série já está cadastrado para outro veículo.</summary>
    /// <param name="placaOuSerie">Placa ou série já normalizada (sem espaços nem hífens, em maiúsculas).</param>
    /// <param name="ignorarId">Id do veículo a desconsiderar na busca; nulo para considerar todos.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Verdadeiro quando a placa ou série já está em uso.</returns>
    Task<bool> PlacaEmUsoAsync(string placaOuSerie, Guid? ignorarId, CancellationToken ct);

    /// <summary>Verifica se o veículo/equipamento possui ordens de serviço vinculadas.</summary>
    /// <param name="id">Identificador do veículo/equipamento.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Verdadeiro quando há ordens vinculadas, o que impede a exclusão.</returns>
    Task<bool> PossuiOrdensAsync(Guid id, CancellationToken ct);

    /// <summary>Registra um veículo/equipamento novo para ser gravado no próximo salvamento.</summary>
    /// <param name="veiculo">Veículo/equipamento a ser incluído. Não pode ser nulo.</param>
    void Adicionar(VeiculoEquipamento veiculo);

    /// <summary>Marca um veículo/equipamento para remoção no próximo salvamento.</summary>
    /// <param name="veiculo">Veículo/equipamento a ser removido. Não pode ser nulo.</param>
    void Remover(VeiculoEquipamento veiculo);
}
