using Microsoft.EntityFrameworkCore;
using Oficina.Adapters.Data.Helpers;
using Oficina.Domain.Entities;
using Oficina.Domain.Ports;

namespace Oficina.Adapters.Data.Repositories;

/// <summary>
/// Repositório EF Core de Cliente: consultas por id, listagem paginada com busca, verificação de duplicidade e de
/// vínculos, e inclusão/remoção no contexto.
/// </summary>
/// <param name="db">Contexto EF Core usado para as consultas e alterações. Não nulo.</param>
public sealed class ClienteRepository(OficinaDbContext db) : IClienteRepository
{
    /// <summary>Busca um cliente pelo identificador.</summary>
    /// <param name="id">Identificador do cliente.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Cliente encontrado ou null se não existir.</returns>
    public Task<Cliente?> ObterAsync(Guid id, CancellationToken ct) =>
        db.Clientes.FirstOrDefaultAsync(c => c.Id == id, ct);

    /// <summary>
    /// Lista clientes paginados, ordenados por nome e id. Com busca, se o termo for um documento válido filtra por
    /// documento igual ou nome parecido; caso contrário filtra por nome (contém, sem diferenciar maiúsculas).
    /// </summary>
    /// <param name="busca">Termo de busca (nome ou documento). Nulo ou somente espaços não aplica filtro.</param>
    /// <param name="pagina">Número da página, começando em 1.</param>
    /// <param name="tamanho">Quantidade de itens por página.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Página de clientes e o total de registros que atendem ao filtro.</returns>
    public Task<Pagina<Cliente>> ListarAsync(string? busca, int pagina, int tamanho, CancellationToken ct)
    {
        var consulta = db.Clientes.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim();
            var nome = ConsultaHelper.Contem(termo);

            if (Domain.ValueObjects.Documento.TentarCriar(termo, out var documento))
            {
                consulta = consulta.Where(c => c.Documento == documento || EF.Functions.ILike(c.Nome, nome, ConsultaHelper.Escape));
            }
            else
            {
                consulta = consulta.Where(c => EF.Functions.ILike(c.Nome, nome, ConsultaHelper.Escape));
            }
        }

        return consulta.PaginarAsync(pagina, tamanho, q => q.OrderBy(c => c.Nome).ThenBy(c => c.Id), ct);
    }

    /// <summary>
    /// Verifica se o documento já pertence a outro cliente. Compara com o valor gravado, sem validar nem
    /// normalizar.
    /// </summary>
    /// <param name="documento">CPF ou CNPJ já normalizado: sem máscara e em maiúsculas.</param>
    /// <param name="ignorarId">
    /// Identificador do cliente a desconsiderar, usado em alteração. Nulo considera todos os clientes.
    /// </param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>true se outro cliente já usa o documento; false caso contrário.</returns>
    public Task<bool> DocumentoEmUsoAsync(string documento, Guid? ignorarId, CancellationToken ct)
    {
        var valor = Oficina.Domain.ValueObjects.Documento.DoArmazenamento(documento);
        return db.Clientes.AnyAsync(c => c.Documento == valor && c.Id != ignorarId, ct);
    }

    /// <summary>Indica se o cliente tem veículos ou ordens de serviço vinculados, o que impede a remoção.</summary>
    /// <param name="id">Identificador do cliente.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>true se houver ao menos um veículo ou ordem vinculada; false caso contrário.</returns>
    public async Task<bool> PossuiVinculosAsync(Guid id, CancellationToken ct) =>
        await db.Veiculos.AnyAsync(v => v.ClienteId == id, ct) || await db.Ordens.AnyAsync(o => o.ClienteId == id, ct);

    /// <summary>Registra um novo cliente no contexto; a gravação ocorre ao salvar a unidade de trabalho.</summary>
    /// <param name="cliente">Cliente a incluir. Não nulo.</param>
    public void Adicionar(Cliente cliente) => db.Clientes.Add(cliente);
    /// <summary>Marca um cliente para remoção no contexto; a exclusão ocorre ao salvar a unidade de trabalho.</summary>
    /// <param name="cliente">Cliente a remover. Não nulo.</param>
    public void Remover(Cliente cliente) => db.Clientes.Remove(cliente);
}
