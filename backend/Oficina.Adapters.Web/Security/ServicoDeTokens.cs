using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Oficina.Domain.Entities;
using Oficina.Domain.Ports;

namespace Oficina.Adapters.Web.Security;

/// <summary>
/// Emite tokens JWT de acesso assinados com HMAC-SHA256 e refresh tokens opacos. Só o hash SHA-256 do refresh token
/// é guardado.
/// </summary>
/// <param name="opcoes">Opções do JWT: emissor, audiência, chave e validades. Não nulo.</param>
/// <param name="relogio">Fonte de tempo UTC, injetada para permitir testes determinísticos. Não nulo.</param>
public sealed class ServicoDeTokens(IOptions<OpcoesJwt> opcoes, TimeProvider relogio) : IServicoDeTokens
{
    /// <summary>Cópia das opções JWT lidas uma vez na construção.</summary>
    private readonly OpcoesJwt _jwt = opcoes.Value;

    /// <summary>
    /// Gera um token JWT de acesso com as claims sub, name, role e jti (identificador único do token), válido pelo
    /// tempo de MinutosAcesso.
    /// </summary>
    /// <param name="usuario">Usuário autenticado. Não nulo.</param>
    /// <returns>Token de acesso com o texto do JWT e a data de expiração.</returns>
    public TokenDeAcesso GerarAcesso(Usuario usuario)
    {
        var agora = relogio.GetUtcNow();
        var expira = agora.AddMinutes(_jwt.MinutosAcesso);
        var descritor = new SecurityTokenDescriptor
        {
            Issuer = _jwt.Emissor,
            Audience = _jwt.Audiencia,
            IssuedAt = agora.UtcDateTime,
            NotBefore = agora.UtcDateTime,
            Expires = expira.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", usuario.Id.ToString()),
                new Claim("name", usuario.Nome),
                new Claim("role", usuario.Perfil.ToString()),
                new Claim("jti", Guid.NewGuid().ToString("N"))
            ]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Chave)), SecurityAlgorithms.HmacSha256)
        };

        return new TokenDeAcesso(new JsonWebTokenHandler().CreateToken(descritor), expira);
    }

    /// <summary>
    /// Gera um refresh token aleatório de 32 bytes, em Base64Url, e o hash SHA-256 que será armazenado. O valor em
    /// claro é entregue ao cliente e não é guardado.
    /// </summary>
    /// <returns>Novo refresh token com o valor em claro, o hash e a data de expiração.</returns>
    public NovoRefreshToken GerarRefresh()
    {
        var valor = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        return new NovoRefreshToken(valor, CalcularHash(valor), relogio.GetUtcNow().AddDays(_jwt.DiasRefresh));
    }

    /// <summary>Calcula o hash SHA-256 de um refresh token, em hexadecimal maiúsculo.</summary>
    /// <param name="refreshToken">Valor em claro do refresh token. Não nulo.</param>
    /// <returns>Hash SHA-256 em hexadecimal.</returns>
    public string CalcularHash(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
}
