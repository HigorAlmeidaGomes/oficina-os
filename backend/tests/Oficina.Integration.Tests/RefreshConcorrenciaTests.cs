using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oficina.Adapters.Data;
using Oficina.Application.Dtos;
using Oficina.Application.Services;
using Oficina.Domain.Exceptions;
using Oficina.Domain.Ports;

namespace Oficina.Integration.Tests;

/// <summary>
/// Testes de concorrência do refresh token na API real: reuso e rotação simultâneos, cancelamento da requisição e
/// bloqueio transacional por família de tokens.
/// </summary>
/// <param name="fixture">Fixture compartilhada da API e do banco. Não nula.</param>
[Collection(ColecaoApi.Nome)]
public class RefreshConcorrenciaTests(ApiFixture fixture)
{
    /// <summary>
    /// Enquanto uma rotação está pausada no meio da transação, com o bloqueio da família já obtido, um reuso do
    /// token antigo deve esperar. Ao liberar a rotação, o reuso deve falhar com NaoAutorizadoException, a família
    /// deve ficar sem tokens ativos e o token novo também deixar de valer.
    /// </summary>
    [Fact]
    public async Task Reuso_durante_rotacao_espera_e_revoga_o_token_novo()
    {
        var (t1, t2) = await SessaoRotacionadaAsync();
        using var pausa = new Pausa();
        await using var escopoA = fixture.Api.Services.CreateAsyncScope();
        await using var escopoB = fixture.Api.Services.CreateAsyncScope();
        var tokensPausados = new TokensComPausa(escopoA.ServiceProvider.GetRequiredService<IServicoDeTokens>(), pausa);

        // A troca T2 -> T3 para no meio da transação, já com o bloqueio da família.
        var rotacao = Task.Run(() => Servico(escopoA, tokensPausados).RenovarAsync(new RefreshRequest(t2), default));
        Assert.True(pausa.Alcancada.Wait(TimeSpan.FromSeconds(20)));

        var reuso = Task.Run(() => Servico(escopoB).RenovarAsync(new RefreshRequest(t1), default));
        await Task.Delay(1000);
        Assert.False(reuso.IsCompleted);

        pausa.Liberar.Set();
        var t3 = (await rotacao).RefreshToken;
        await Assert.ThrowsAsync<NaoAutorizadoException>(() => reuso);

        Assert.Equal(0, await TokensVivosAsync(t1));
        await using var escopo = fixture.Api.Services.CreateAsyncScope();
        await Assert.ThrowsAsync<NaoAutorizadoException>(() =>
            Servico(escopo).RenovarAsync(new RefreshRequest(t3), default));
    }

    /// <summary>
    /// Reuso e rotação disparados ao mesmo tempo, repetidos 15 vezes, devem sempre deixar a família sem nenhum
    /// token ativo: o reuso responde 401 e a rotação responde 200 ou 401.
    /// </summary>
    [Fact]
    public async Task Reuso_e_rotacao_simultaneos_nunca_deixam_token_vivo()
    {
        var http = fixture.Api.CreateClient();

        for (var i = 0; i < 15; i++)
        {
            var (t1, t2) = await SessaoRotacionadaAsync();

            var respostas = await Task.WhenAll(
                http.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = t2 }),
                http.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = t1 }));

            Assert.Equal(HttpStatusCode.Unauthorized, respostas[1].StatusCode);
            Assert.Contains(respostas[0].StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Unauthorized });
            Assert.Equal(0, await TokensVivosAsync(t1));
        }
    }

    /// <summary>
    /// Mesmo com a requisição cancelada, a revogação por reuso deve ser concluída: o refresh falha com
    /// NaoAutorizadoException e a família fica sem tokens ativos.
    /// </summary>
    [Fact]
    public async Task Cancelamento_da_requisicao_nao_impede_a_revogacao_por_reuso()
    {
        var (t1, _) = await SessaoRotacionadaAsync();
        await using var escopo = fixture.Api.Services.CreateAsyncScope();

        await Assert.ThrowsAsync<NaoAutorizadoException>(() =>
            Servico(escopo).RenovarAsync(new RefreshRequest(t1), new CancellationToken(canceled: true)));

        Assert.Equal(0, await TokensVivosAsync(t1));
    }

    /// <summary>
    /// Faz login e uma rotação. Retorna o token inicial (T1), já rotacionado, e o token novo (T2) emitido pela
    /// rotação.
    /// </summary>
    /// <returns>Tupla (T1, T2) com os dois refresh tokens em claro.</returns>
    private async Task<(string T1, string T2)> SessaoRotacionadaAsync()
    {
        var http = fixture.Api.CreateClient();
        var t1 = (await fixture.EntrarAsync(http)).GetProperty("refreshToken").GetString()!;
        var resposta = await http.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = t1 });
        resposta.EnsureSuccessStatusCode();
        return (t1, (await resposta.LerAsync()).GetProperty("refreshToken").GetString()!);
    }

    /// <summary>Conta os refresh tokens ainda não revogados da família à qual pertence o token informado.</summary>
    /// <param name="tokenDaFamilia">Refresh token em claro de algum membro da família.</param>
    /// <returns>Quantidade de tokens ativos da família.</returns>
    private async Task<int> TokensVivosAsync(string tokenDaFamilia)
    {
        await using var escopo = fixture.Api.Services.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<OficinaDbContext>();
        var hash = escopo.ServiceProvider.GetRequiredService<IServicoDeTokens>().CalcularHash(tokenDaFamilia);
        var familia = (await db.RefreshTokens.SingleAsync(t => t.TokenHash == hash)).FamiliaId;
        return await db.RefreshTokens.CountAsync(t => t.FamiliaId == familia && t.RevogadoEm == null);
    }

    /// <summary>
    /// Cria o serviço de autenticação com as dependências do escopo informado, para chamar a lógica diretamente.
    /// </summary>
    /// <param name="escopo">Escopo de DI de onde vêm as dependências.</param>
    /// <param name="tokens">Serviço de tokens alternativo, por exemplo com pausa. Nulo usa o serviço do escopo.</param>
    /// <returns>AutenticacaoService pronto para uso.</returns>
    private static AutenticacaoService Servico(AsyncServiceScope escopo, IServicoDeTokens? tokens = null)
    {
        var s = escopo.ServiceProvider;
        return new AutenticacaoService(s.GetRequiredService<IUsuarioRepository>(),
            s.GetRequiredService<IRefreshTokenRepository>(), s.GetRequiredService<IUnidadeDeTrabalho>(),
            s.GetRequiredService<IHashSenha>(), tokens ?? s.GetRequiredService<IServicoDeTokens>(), TimeProvider.System);
    }
}
