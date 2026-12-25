namespace Oficina.Application.Dtos;

/// <summary>Credenciais recebidas para autenticação.</summary>
/// <param name="Login">Login do usuário. Obrigatório.</param>
/// <param name="Senha">Senha em texto puro, usada somente para verificação. Obrigatória.</param>
public sealed record LoginRequest(string? Login, string? Senha);
