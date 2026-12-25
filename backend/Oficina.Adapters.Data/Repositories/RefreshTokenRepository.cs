using Microsoft.EntityFrameworkCore;
using Oficina.Domain.Entities;
using Oficina.Domain.Ports;

namespace Oficina.Adapters.Data.Repositories;

/// <summary>
/// Repositório EF Core de RefreshToken: consulta por hash, revogação condicional e revogação de família de tokens.
/// </summary>
/// <param name="db">Contexto EF Core usado para as consultas e alterações. Não nulo.</param>
public sealed class RefreshTokenRepository(OficinaDbContext db) : IRefreshTokenRepository
{
    /// <summary>Busca um refresh token pelo hash do seu valor. A consulta não rastreia alterações.</summary>
    /// <param name="tokenHash">Hash do token. O valor em claro nunca é armazenado.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Token encontrado ou null se não existir.</returns>
    public Task<RefreshToken?> ObterPorHashAsync(string tokenHash, CancellationToken ct) =>
        db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);

    /// <summary>
    /// Obtém um bloqueio transacional do PostgreSQL por família de tokens, serializando rotações concorrentes. O
    /// bloqueio é liberado ao fim da transação, por isso exige transação ativa.
    /// </summary>
    /// <param name="familiaId">Identificador da família de tokens a bloquear.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <exception cref="InvalidOperationException">Quando não há transação ativa no contexto.</exception>
    public async Task BloquearFamiliaAsync(Guid familiaId, CancellationToken ct)
    {
        // Fora de uma transação o bloqueio seria liberado logo após o comando.
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("O bloqueio de família exige uma transação ativa.");

        var chave = $"refresh-familia:{familiaId:N}";
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({chave}, 0))", ct);
    }

    /// <summary>Revoga um token somente se ainda não estiver revogado, em atualização condicional e atômica.</summary>
    /// <param name="id">Identificador do token.</param>
    /// <param name="agora">Momento da revogação, gravado em RevogadoEm.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>true se esta chamada revogou o token; false se ele já estava revogado ou não existe.</returns>
    public async Task<bool> TentarRevogarAsync(Guid id, DateTimeOffset agora, CancellationToken ct) =>
        await db.RefreshTokens.Where(t => t.Id == id && t.RevogadoEm == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevogadoEm, agora), ct) == 1;

    /// <summary>
    /// Revoga todos os tokens ainda ativos da família. Usado quando há reuso de um token já rotacionado.
    /// </summary>
    /// <param name="familiaId">Identificador da família de tokens.</param>
    /// <param name="agora">Momento da revogação, gravado em RevogadoEm.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    public Task RevogarFamiliaAsync(Guid familiaId, DateTimeOffset agora, CancellationToken ct) =>
        db.RefreshTokens.Where(t => t.FamiliaId == familiaId && t.RevogadoEm == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevogadoEm, agora), ct);

    /// <summary>
    /// Registra um novo refresh token no contexto; a gravação ocorre ao salvar a unidade de trabalho.
    /// </summary>
    /// <param name="token">Refresh token a incluir. Não nulo.</param>
    public void Adicionar(RefreshToken token) => db.RefreshTokens.Add(token);
}
