using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oficina.Adapters.Data;
using Oficina.Domain.Entities;
using Oficina.Domain.Enums;
using Oficina.Domain.Ports;
using Testcontainers.PostgreSql;

namespace Oficina.Integration.Tests;

/// <summary>
/// Fixture compartilhada da API. Sobe um PostgreSQL em contêiner, aplica as migrations, cadastra um usuário de
/// teste com senha descartável e expõe clientes HTTP autenticados. Uma instância por coleção (ColecaoApi).
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    /// <summary>Contêiner PostgreSQL 16 descartável, iniciado em InitializeAsync.</summary>
    private readonly PostgreSqlContainer _banco = new PostgreSqlBuilder("postgres:16").Build();

    // Segredos descartáveis, gerados a cada execução.
    /// <summary>Chave JWT aleatória de 48 bytes em Base64, gerada a cada execução.</summary>
    private readonly string _chaveJwt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    /// <summary>Senha aleatória do usuário de teste, gerada a cada execução.</summary>
    public string Senha { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
    /// <summary>Login do usuário de teste.</summary>
    public const string Login = "teste";

    /// <summary>Fábrica da API em memória, configurada para usar o contêiner de banco.</summary>
    public WebApplicationFactory<Program> Api { get; private set; } = null!;

    /// <summary>
    /// Inicia o contêiner, sobe a API com limite de login alto, aplica as migrations e cadastra o usuário de teste
    /// (perfil Técnico) com a senha gerada.
    /// </summary>
    public async Task InitializeAsync()
    {
        await _banco.StartAsync();
        Api = CriarApi(loginsPorMinuto: 10_000);

        await using var escopo = Api.Services.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<OficinaDbContext>();
        await db.Database.MigrateAsync();
        var hash = escopo.ServiceProvider.GetRequiredService<IHashSenha>().Gerar(Senha);
        db.Usuarios.Add(new Usuario("Usuário de Teste", Login, hash, PerfilUsuario.Tecnico));
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Monta a configuração do contêiner (connection string e chave JWT) para os testes que precisam dela.
    /// </summary>
    /// <returns>Dicionário com as chaves ConnectionStrings__Oficina e Jwt__Chave.</returns>
    public IReadOnlyDictionary<string, string> Configuracao() => new Dictionary<string, string>
    {
        ["ConnectionStrings__Oficina"] = _banco.GetConnectionString(),
        ["Jwt__Chave"] = _chaveJwt
    };

    /// <summary>
    /// Cria uma nova fábrica da API apontada para o contêiner, com os limites de taxa informados e o ambiente
    /// Testing. O chamador deve descartá-la.
    /// </summary>
    /// <param name="loginsPorMinuto">Limite de logins por minuto por IP.</param>
    /// <param name="refreshPorMinuto">
    /// Limite de renovações de sessão por minuto por IP. O padrão alto evita interferir nos testes.
    /// </param>
    /// <returns>Nova fábrica da API.</returns>
    public WebApplicationFactory<Program> CriarApi(int loginsPorMinuto, int refreshPorMinuto = 10_000) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Testing");
            b.UseSetting("ConnectionStrings:Oficina", _banco.GetConnectionString());
            b.UseSetting("Jwt:Chave", _chaveJwt);
            b.UseSetting("RateLimit:LoginPorMinuto", loginsPorMinuto.ToString());
            b.UseSetting("RateLimit:RefreshPorMinuto", refreshPorMinuto.ToString());
        });

    /// <summary>Faz login com o usuário de teste e garante resposta de sucesso.</summary>
    /// <param name="cliente">Cliente HTTP usado na requisição de login.</param>
    /// <returns>Corpo JSON da resposta de login, com o accessToken da sessão.</returns>
    public async Task<JsonElement> EntrarAsync(HttpClient cliente)
    {
        var resposta = await cliente.PostAsJsonAsync("/api/auth/login", new { login = Login, senha = Senha });
        resposta.EnsureSuccessStatusCode();
        return await resposta.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Cria um cliente HTTP já autenticado com o token de acesso do usuário de teste.</summary>
    /// <returns>HttpClient com o cabeçalho Authorization Bearer.</returns>
    public async Task<HttpClient> ClienteAutenticadoAsync()
    {
        var cliente = Api.CreateClient();
        await AutenticarAsync(cliente);
        return cliente;
    }

    /// <summary>Faz login e grava o token de acesso no cabeçalho Authorization padrão do cliente informado.</summary>
    /// <param name="cliente">Cliente HTTP que passa a enviar o token nas requisições.</param>
    public async Task AutenticarAsync(HttpClient cliente)
    {
        var sessao = await EntrarAsync(cliente);
        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", sessao.GetProperty("accessToken").GetString());
    }

    /// <summary>Descarta a API e para o contêiner de banco.</summary>
    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        await _banco.DisposeAsync();
    }
}
