namespace Oficina.Application.Dtos;

/// <summary>Refresh token recebido para renovar a sessão.</summary>
/// <param name="RefreshToken">Valor em texto puro do refresh token. Obrigatório.</param>
public sealed record RefreshRequest(string? RefreshToken);
