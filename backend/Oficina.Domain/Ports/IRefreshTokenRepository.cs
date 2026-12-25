using Oficina.Domain.Entities;

namespace Oficina.Domain.Ports;

/// <summary>Porta de persistência dos refresh tokens, com operações de rotação e revogação.</summary>
public interface IRefreshTokenRepository
{
    /// <summary>Obtém um refresh token pelo hash do valor apresentado.</summary>
    /// <param name="tokenHash">Hash calculado a partir do refresh token recebido.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O registro do token, ou nulo quando não existe.</returns>
    Task<RefreshToken?> ObterPorHashAsync(string tokenHash, CancellationToken ct);
    /// <summary>
    /// Serializa rotação e revogação de uma família até o fim da transação atual, que deve estar aberta.
    /// </summary>
    /// <param name="familiaId">Id da família de tokens a bloquear.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Tarefa concluída quando o bloqueio é obtido.</returns>
    Task BloquearFamiliaAsync(Guid familiaId, CancellationToken ct);
    /// <summary>Revoga o token de forma atômica; retorna falso se ele já estava revogado.</summary>
    /// <param name="id">Identificador do refresh token a revogar.</param>
    /// <param name="agora">Instante da revogação, gravado em <see cref="RefreshToken.RevogadoEm"/>.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Verdadeiro quando esta chamada revogou o token; falso quando ele já estava revogado.</returns>
    Task<bool> TentarRevogarAsync(Guid id, DateTimeOffset agora, CancellationToken ct);
    /// <summary>Revoga todos os tokens de uma família (sessão).</summary>
    /// <param name="familiaId">Id da família de tokens a revogar.</param>
    /// <param name="agora">Instante da revogação.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Tarefa concluída quando a revogação termina.</returns>
    Task RevogarFamiliaAsync(Guid familiaId, DateTimeOffset agora, CancellationToken ct);
    /// <summary>Registra um refresh token novo para ser gravado no próximo salvamento.</summary>
    /// <param name="token">Registro do token a ser incluído. Não pode ser nulo.</param>
    void Adicionar(RefreshToken token);
}
