using Oficina.Domain.Entities;

namespace Oficina.Domain.Ports;

/// <summary>Porta de emissão de tokens de acesso e refresh (implementada pela infraestrutura de
/// autenticação).</summary>
public interface IServicoDeTokens
{
    /// <summary>Gera um token de acesso para o usuário autenticado.</summary>
    /// <param name="usuario">Usuário autenticado, cujos dados vão no token. Não pode ser nulo.</param>
    /// <returns>O token de acesso e o instante de expiração.</returns>
    TokenDeAcesso GerarAcesso(Usuario usuario);

    /// <summary>Gera um novo refresh token com valor, hash e validade.</summary>
    /// <returns>O valor em texto puro (entregue ao cliente), o hash (armazenado) e a expiração.</returns>
    NovoRefreshToken GerarRefresh();

    /// <summary>Calcula o hash de um refresh token para consulta e armazenamento.</summary>
    /// <param name="refreshToken">Valor em texto puro do refresh token.</param>
    /// <returns>Hash do token, o mesmo formato armazenado em <see cref="RefreshToken.TokenHash"/>.</returns>
    string CalcularHash(string refreshToken);
}
