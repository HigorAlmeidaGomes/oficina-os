using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;

namespace Oficina.Integration.Tests;

/// <summary>
/// Testes do limite de tamanho do corpo da requisição. A API roda em outro processo, com o limite real do Kestrel,
/// e é derrubada ao fim dos testes.
/// </summary>
/// <param name="fixture">Fixture compartilhada, usada para configuração e autenticação. Não nula.</param>
[Collection(ColecaoApi.Nome)]
public sealed class LimiteDeCorpoTests(ApiFixture fixture) : IAsyncLifetime
{
    /// <summary>Processo da API iniciado para os testes.</summary>
    private Process _api = null!;
    /// <summary>Cliente HTTP apontado para o endereço do processo da API.</summary>
    private HttpClient _http = null!;

    /// <summary>
    /// Inicia a API em outro processo, na porta livre escolhida pelo sistema e no ambiente Testing, com a
    /// configuração da fixture. Aguarda até 30 s a linha "Now listening on" para obter o endereço.
    /// </summary>
    public async Task InitializeAsync()
    {
        var inicio = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardOutput = true,
            UseShellExecute = false
        };
        inicio.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Oficina.Adapters.Web.dll"));
        inicio.ArgumentList.Add("--urls=http://127.0.0.1:0"); // porta livre escolhida pelo sistema
        inicio.Environment["ASPNETCORE_ENVIRONMENT"] = "Testing";
        foreach (var (chave, valor) in fixture.Configuracao())
            inicio.Environment[chave] = valor;

        _api = Process.Start(inicio)!;
        var endereco = new TaskCompletionSource<string>();
        _api.OutputDataReceived += (_, e) =>
        {
            const string marca = "Now listening on: ";
            if (e.Data?.IndexOf(marca, StringComparison.Ordinal) is { } i and >= 0)
                endereco.TrySetResult(e.Data[(i + marca.Length)..].Trim());
        };
        _api.BeginOutputReadLine();
        _http = new HttpClient { BaseAddress = new Uri(await endereco.Task.WaitAsync(TimeSpan.FromSeconds(30))) };
    }

    /// <summary>Derruba o processo da API e libera o cliente HTTP.</summary>
    public async Task DisposeAsync()
    {
        _http?.Dispose();
        _api.Kill(entireProcessTree: true);
        await _api.WaitForExitAsync();
        _api.Dispose();
    }

    /// <summary>
    /// Corpo acima de 4096 bytes em login ou refresh deve ser recusado com 413, tanto com Content-Length quanto em
    /// partes (chunked).
    /// </summary>
    /// <param name="rota">Rota de autenticação testada.</param>
    /// <param name="emPartes">true envia o corpo em partes (chunked); false envia com Content-Length.</param>
    [Theory]
    [InlineData("/api/auth/login", false)]
    [InlineData("/api/auth/login", true)]
    [InlineData("/api/auth/refresh", false)]
    [InlineData("/api/auth/refresh", true)]
    public async Task Autenticacao_recusa_corpo_acima_de_4096_bytes(string rota, bool emPartes)
    {
        var resposta = await EnviarAsync(rota, 5000, emPartes);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, resposta.StatusCode);
    }

    /// <summary>
    /// Corpo acima de 256 KB em rota autenticada deve ser recusado com 413. Abaixo do limite (100 KB), a requisição
    /// chega à validação e responde 400.
    /// </summary>
    /// <param name="emPartes">true envia o corpo em partes (chunked); false envia com Content-Length.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Demais_rotas_recusam_corpo_acima_de_256_KB(bool emPartes)
    {
        await fixture.AutenticarAsync(_http);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge,
            (await EnviarAsync("/api/clientes", 300 * 1024, emPartes)).StatusCode);
        // Abaixo do limite, o corpo chega à validação.
        Assert.Equal(HttpStatusCode.BadRequest, (await EnviarAsync("/api/clientes", 100 * 1024, emPartes)).StatusCode);
    }

    /// <summary>
    /// Envia um POST com corpo JSON contendo o campo nome com o tamanho indicado. Em partes, usa transferência
    /// chunked, sem Content-Length, para que o limite seja aplicado durante a leitura.
    /// </summary>
    /// <param name="rota">Rota de destino do POST.</param>
    /// <param name="tamanho">Tamanho, em caracteres, do valor de nome.</param>
    /// <param name="emPartes">true usa transferência chunked; false envia com Content-Length.</param>
    /// <returns>Resposta HTTP recebida.</returns>
    private async Task<HttpResponseMessage> EnviarAsync(string rota, int tamanho, bool emPartes)
    {
        var corpo = $"{{\"nome\":\"{new string('a', tamanho)}\"}}";
        var pedido = new HttpRequestMessage(HttpMethod.Post, rota)
        {
            Content = new StringContent(corpo, Encoding.UTF8, "application/json")
        };
        // Sem Content-Length, o limite precisa ser aplicado durante a leitura.
        pedido.Headers.TransferEncodingChunked = emPartes;
        // Permite receber a recusa antes de enviar o corpo inteiro.
        pedido.Headers.ExpectContinue = true;
        return await _http.SendAsync(pedido);
    }
}
