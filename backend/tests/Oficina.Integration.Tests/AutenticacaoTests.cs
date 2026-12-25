using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oficina.Adapters.Data;

namespace Oficina.Integration.Tests;

/// <summary>
/// Testes de autenticação na API real: 401 sem token ou com token adulterado, login e refresh com rotação e
/// revogação de família, limites de taxa e partida sem segredos obrigatórios.
/// </summary>
/// <param name="fixture">Fixture compartilhada da API e do banco. Não nula.</param>
[Collection(ColecaoApi.Nome)]
public class AutenticacaoTests(ApiFixture fixture)
{
    /// <summary>
    /// Endpoints protegidos chamados sem token devem responder 401 com corpo application/problem+json, tanto na
    /// leitura quanto na criação.
    /// </summary>
    /// <param name="metodo">Método HTTP da requisição.</param>
    /// <param name="rota">Rota protegida testada.</param>
    [Theory]
    [InlineData("GET", "/api/clientes")]
    [InlineData("GET", "/api/veiculos")]
    [InlineData("GET", "/api/os")]
    [InlineData("POST", "/api/os")]
    public async Task Sem_token_retorna_401_problem_details(string metodo, string rota)
    {
        var resposta = await fixture.Api.CreateClient().SendAsync(new HttpRequestMessage(new HttpMethod(metodo), rota));

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);
    }

    /// <summary>
    /// Token de acesso com a assinatura alterada deve ser recusado com 401 ao consultar um endpoint protegido.
    /// </summary>
    [Fact]
    public async Task Token_adulterado_retorna_401()
    {
        var http = fixture.Api.CreateClient();
        var token = (await fixture.EntrarAsync(http)).GetProperty("accessToken").GetString()!;
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token[..^4] + "AAAA");

        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/clientes")).StatusCode);
    }

    /// <summary>
    /// O endpoint /health deve responder 200 sem autenticação, e o Swagger não deve ser servido fora de Development
    /// (ambiente Testing).
    /// </summary>
    [Fact]
    public async Task Health_e_anonimo_e_swagger_fica_fora_de_development()
    {
        var http = fixture.Api.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/health")).StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, (await http.GetAsync("/swagger/v1/swagger.json")).StatusCode);
    }

    /// <summary>Login com senha errada, usuário inexistente ou campos nulos deve responder 401.</summary>
    /// <param name="login">Login enviado, possivelmente inexistente ou nulo.</param>
    /// <param name="senha">Senha enviada, possivelmente errada ou nula.</param>
    [Theory]
    [InlineData("teste", "senha-errada")]
    [InlineData("inexistente", "senha-errada")]
    [InlineData(null, null)]
    public async Task Login_invalido_retorna_401(string? login, string? senha)
    {
        var resposta = await fixture.Api.CreateClient().PostAsJsonAsync("/api/auth/login", new { login, senha });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    /// <summary>
    /// Login válido devolve o perfil do usuário (Tecnico) e o refresh token, mas o banco guarda apenas o hash: o
    /// valor em claro não existe em RefreshTokens.
    /// </summary>
    [Fact]
    public async Task Login_retorna_tokens_e_usuario_e_guarda_so_o_hash()
    {
        var sessao = await fixture.EntrarAsync(fixture.Api.CreateClient());
        var refresh = sessao.GetProperty("refreshToken").GetString()!;

        Assert.Equal("Tecnico", sessao.GetProperty("usuario").GetProperty("perfil").GetString());

        await using var escopo = fixture.Api.Services.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<OficinaDbContext>();
        Assert.False(await db.RefreshTokens.AnyAsync(t => t.TokenHash == refresh));
    }

    /// <summary>
    /// Renovar rotaciona o refresh token, gerando um valor diferente. Reutilizar o token antigo revoga a família
    /// inteira: o antigo e o novo respondem 401, e outra sessão, de outra família, continua válida (200).
    /// </summary>
    [Fact]
    public async Task Refresh_rotaciona_e_reuso_revoga_a_familia()
    {
        var http = fixture.Api.CreateClient();
        var primeiro = (await fixture.EntrarAsync(http)).GetProperty("refreshToken").GetString();
        var outraSessao = (await fixture.EntrarAsync(http)).GetProperty("refreshToken").GetString();

        var renovado = await http.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = primeiro });
        Assert.Equal(HttpStatusCode.OK, renovado.StatusCode);
        var segundo = (await renovado.LerAsync()).GetProperty("refreshToken").GetString();
        Assert.NotEqual(primeiro, segundo);

        Assert.Equal(HttpStatusCode.Unauthorized, await RenovarAsync(http, primeiro));
        Assert.Equal(HttpStatusCode.Unauthorized, await RenovarAsync(http, segundo));
        Assert.Equal(HttpStatusCode.OK, await RenovarAsync(http, outraSessao));
    }

    /// <summary>
    /// Dois refresh simultâneos com o mesmo token devem gerar exatamente uma resposta 200 e uma 401, sem emitir
    /// duas sessões.
    /// </summary>
    [Fact]
    public async Task Refresh_simultaneo_nao_emite_duas_sessoes()
    {
        var http = fixture.Api.CreateClient();
        var token = (await fixture.EntrarAsync(http)).GetProperty("refreshToken").GetString();

        var respostas = await Task.WhenAll(RenovarAsync(http, token), RenovarAsync(http, token));

        Assert.Single(respostas, HttpStatusCode.OK);
        Assert.Single(respostas, HttpStatusCode.Unauthorized);
    }

    /// <summary>Refresh token inexistente deve responder 401.</summary>
    [Fact]
    public async Task Refresh_desconhecido_retorna_401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, await RenovarAsync(fixture.Api.CreateClient(), "nao-existe"));

    /// <summary>Com limite de 2 logins por minuto, a terceira tentativa deve responder 429 Too Many Requests.</summary>
    [Fact]
    public async Task Login_tem_limite_de_tentativas()
    {
        await using var api = fixture.CriarApi(loginsPorMinuto: 2);
        var http = api.CreateClient();
        var status = new List<HttpStatusCode>();

        for (var i = 0; i < 3; i++)
            status.Add((await http.PostAsJsonAsync("/api/auth/login", new { login = "x", senha = "y" })).StatusCode);

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], status);
    }

    /// <summary>
    /// O refresh tem limite próprio, de 3 por minuto e independente do limite de login: a quarta renovação responde
    /// 429.
    /// </summary>
    [Fact]
    public async Task Refresh_tem_limite_proprio()
    {
        await using var api = fixture.CriarApi(loginsPorMinuto: 1, refreshPorMinuto: 3);
        var http = api.CreateClient();
        await http.PostAsJsonAsync("/api/auth/login", new { login = "x", senha = "y" });
        var status = new List<HttpStatusCode>();

        for (var i = 0; i < 4; i++)
            status.Add(await RenovarAsync(http, "nao-existe"));

        Assert.Equal(
            [HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests],
            status);
    }

    /// <summary>Login com caractere nulo deve responder 401, sem erro de servidor.</summary>
    /// <param name="login">Login com caractere nulo.</param>
    /// <param name="senha">Senha informada no teste.</param>
    [Theory]
    [InlineData("te\0ste", "qualquer-senha")]
    [InlineData("\0", "qualquer-senha")]
    public async Task Login_com_caractere_nulo_retorna_401(string login, string senha)
    {
        var resposta = await fixture.Api.CreateClient().PostAsJsonAsync("/api/auth/login", new { login, senha });

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    /// <summary>
    /// A partida falha quando Jwt:Chave está vazia ou curta, ou quando ConnectionStrings:Oficina está vazia. A
    /// exceção deve citar a chave com problema.
    /// </summary>
    /// <param name="chave">Chave de configuração a invalidar.</param>
    /// <param name="valor">Valor inválido atribuído à chave.</param>
    [Theory]
    [InlineData("Jwt:Chave", "")]
    [InlineData("Jwt:Chave", "curta")]
    [InlineData("ConnectionStrings:Oficina", "")]
    public void Partida_falha_sem_segredo_obrigatorio(string chave, string valor)
    {
        using var api = fixture.CriarApi(10).WithWebHostBuilder(b => b.UseSetting(chave, valor));

        var erro = Assert.ThrowsAny<Exception>(() => api.CreateClient());
        Assert.Contains(chave, erro.ToString());
    }

    /// <summary>Envia um refresh token ao endpoint de renovação e devolve somente o status HTTP da resposta.</summary>
    /// <param name="http">Cliente HTTP usado na requisição.</param>
    /// <param name="refreshToken">Refresh token enviado. Pode ser nulo para testar a validação.</param>
    /// <returns>Status HTTP da resposta.</returns>
    private static async Task<HttpStatusCode> RenovarAsync(HttpClient http, string? refreshToken) =>
        (await http.PostAsJsonAsync("/api/auth/refresh", new { refreshToken })).StatusCode;
}
