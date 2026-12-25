using Oficina.Domain.Entities;

namespace Oficina.Domain.Ports;

/// <summary>Porta de persistência dos clientes.</summary>
public interface IClienteRepository
{
    /// <summary>Obtém um cliente pelo identificador.</summary>
    /// <param name="id">Identificador do cliente.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O cliente encontrado, ou nulo quando não existe.</returns>
    Task<Cliente?> ObterAsync(Guid id, CancellationToken ct);

    /// <summary>Lista clientes paginados, com busca opcional.</summary>
    /// <param name="busca">Texto para filtrar clientes; nulo para não filtrar.</param>
    /// <param name="pagina">Número da página, a partir de 1.</param>
    /// <param name="tamanho">Quantidade de registros por página.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>A página de clientes e o total de registros que atendem ao filtro.</returns>
    Task<Pagina<Cliente>> ListarAsync(string? busca, int pagina, int tamanho, CancellationToken ct);

    /// <summary>Verifica se um documento já está cadastrado para outro cliente.</summary>
    /// <param name="documento">Número do documento, sem máscara.</param>
    /// <param name="ignorarId">Id do cliente a desconsiderar na busca (ex.: o próprio cliente em edição); nulo para
    /// considerar todos.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Verdadeiro quando o documento já está em uso por outro cliente.</returns>
    Task<bool> DocumentoEmUsoAsync(string documento, Guid? ignorarId, CancellationToken ct);

    /// <summary>Verifica se o cliente possui ordens de serviço ou veículos vinculados.</summary>
    /// <param name="id">Identificador do cliente.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Verdadeiro quando há vínculos que impedem a exclusão do cliente.</returns>
    Task<bool> PossuiVinculosAsync(Guid id, CancellationToken ct);

    /// <summary>Registra um cliente novo para ser gravado no próximo salvamento.</summary>
    /// <param name="cliente">Cliente a ser incluído. Não pode ser nulo.</param>
    void Adicionar(Cliente cliente);

    /// <summary>Marca um cliente para remoção no próximo salvamento.</summary>
    /// <param name="cliente">Cliente a ser removido. Não pode ser nulo.</param>
    void Remover(Cliente cliente);
}
