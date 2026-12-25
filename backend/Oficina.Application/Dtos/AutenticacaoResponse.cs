namespace Oficina.Application.Dtos;

/// <summary>Resposta de autenticação ou renovação de sessão, com os tokens emitidos.</summary>
/// <param name="AccessToken">Token de acesso para as chamadas à API.</param>
/// <param name="AccessTokenExpiraEm">Instante em que o token de acesso expira.</param>
/// <param name="RefreshToken">Refresh token em texto puro, entregue uma única vez para renovar a sessão.</param>
/// <param name="RefreshTokenExpiraEm">Instante em que o refresh token expira.</param>
/// <param name="Usuario">Dados públicos do usuário autenticado.</param>
public sealed record AutenticacaoResponse(string AccessToken, DateTimeOffset AccessTokenExpiraEm,
    string RefreshToken, DateTimeOffset RefreshTokenExpiraEm, UsuarioResponse Usuario);
