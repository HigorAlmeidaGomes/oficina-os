using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Oficina.Application.Dtos;
using Oficina.Application.Services;

namespace Oficina.Adapters.Web.Controllers;

/// <summary>
/// Endpoints públicos de autenticação em /api/auth: login com login e senha, e renovação de sessão por refresh
/// token. Limitados por taxa de requisições por IP e por tamanho de corpo.
/// </summary>
/// <param name="autenticacao">
/// Serviço de autenticação que valida credenciais e emite ou rotaciona tokens. Não nulo.
/// </param>
[ApiController]
[AllowAnonymous]
[Route("api/auth")]
[RequestSizeLimit(LimiteDoCorpo)]
public sealed class AuthController(AutenticacaoService autenticacao) : ControllerBase
{
    /// <summary>Nome da política de limite de taxa aplicada ao login.</summary>
    public const string PoliticaLogin = "login";
    /// <summary>Nome da política de limite de taxa aplicada à renovação de sessão.</summary>
    public const string PoliticaRefresh = "refresh";
    /// <summary>Limite, em bytes, do corpo das requisições de autenticação (4 KB).</summary>
    private const int LimiteDoCorpo = 4096;

    /// <summary>Autentica o usuário com login e senha e devolve um par de tokens (acesso e refresh).</summary>
    /// <param name="request">Dados de login: login e senha. Não nulo.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Resposta com o token de acesso, o refresh token e as datas de expiração.</returns>
    /// <response code="200">Credenciais válidas; tokens emitidos.</response>
    /// <response code="400">Corpo ausente ou JSON inválido.</response>
    /// <response code="401">Login ou senha inválidos ou não informados.</response>
    /// <response code="413">Corpo acima de 4 KB.</response>
    /// <response code="429">Limite de tentativas de login excedido para o IP.</response>
    [HttpPost("login")]
    [EnableRateLimiting(PoliticaLogin)]
    public Task<AutenticacaoResponse> Login(LoginRequest request, CancellationToken ct) =>
        autenticacao.EntrarAsync(request, ct);

    /// <summary>
    /// Renova a sessão: troca um refresh token válido por um novo par de tokens. O refresh anterior é revogado
    /// (rotação).
    /// </summary>
    /// <param name="request">Dados com o refresh token atual. Não nulo.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Resposta com novos tokens de acesso e refresh e suas datas de expiração.</returns>
    /// <response code="200">Refresh token válido; sessão renovada.</response>
    /// <response code="400">Corpo ausente ou JSON inválido.</response>
    /// <response code="401">
    /// Refresh token não informado, inválido, expirado ou já utilizado. A família de tokens é revogada no reuso.
    /// </response>
    /// <response code="413">Corpo acima de 4 KB.</response>
    /// <response code="429">Limite de renovações excedido para o IP.</response>
    [HttpPost("refresh")]
    [EnableRateLimiting(PoliticaRefresh)]
    public Task<AutenticacaoResponse> Refresh(RefreshRequest request, CancellationToken ct) =>
        autenticacao.RenovarAsync(request, ct);
}
