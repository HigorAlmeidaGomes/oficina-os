using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oficina.Adapters.Data;
using Oficina.Domain.Enums;
using Oficina.Domain.Exceptions;
using Oficina.Domain.Ports;

namespace Oficina.Integration.Tests;

/// <summary>
/// Testes de integração do fluxo de ordens de serviço pela API real: ciclo completo de status, entradas inválidas e
/// concorrência de alteração.
/// </summary>
/// <param name="fixture">Fixture compartilhada da API e do banco. Não nula.</param>
[Collection(ColecaoApi.Nome)]
public class OrdemServicoTests(ApiFixture fixture)
{
    /// <summary>
    /// Percorre a ordem do status Aberta até Entregue pela API: valida as transições oferecidas, bloqueia execução
    /// sem item e novos itens após a conclusão, soma os valores dos itens (181,00 + 150,00 = 331,00) e confere as
    /// buscas por nome e por placa com status.
    /// </summary>
    [Fact]
    public async Task Fluxo_completo()
    {
        var http = await fixture.ClienteAutenticadoAsync();
        var nome = $"Carlos {Guid.NewGuid():N}";
        var (cliente, veiculo) = await http.CriarClienteComVeiculoAsync(nome);
        var ordem = await http.AbrirOrdemAsync(cliente, veiculo);
        var rota = $"/api/os/{ordem.Id()}";

        Assert.Equal("Aberta", ordem.GetProperty("status").GetString());
        Assert.True(ordem.GetProperty("numeroSequencial").GetInt32() > 0);
        Assert.Equal(["EmDiagnostico", "Cancelada"], Proximos(ordem));

        await MudarAsync(http, rota, "EmDiagnostico");
        var atualizada = await (await http.PutAsJsonAsync(rota, new
        {
            relatoCliente = "Barulho ao frear",
            diagnosticoTecnico = "Pastilhas gastas",
            previsaoEntrega = "2027-01-05T17:00:00-03:00"
        })).LerAsync();
        Assert.Equal("Pastilhas gastas", atualizada.GetProperty("diagnosticoTecnico").GetString());
        await MudarAsync(http, rota, "AguardandoAprovacao");

        var semItem = await http.PatchAsJsonAsync($"{rota}/status", new { status = "EmExecucao" });
        Assert.Equal(HttpStatusCode.Conflict, semItem.StatusCode);

        var item = await http.PostAsJsonAsync($"{rota}/itens",
            new { tipo = "Peca", descricao = "Pastilha", quantidade = 2, valorUnitario = 90.50 });
        Assert.Equal(HttpStatusCode.Created, item.StatusCode);
        Assert.Equal(181.00m, (await item.LerAsync()).GetProperty("valorTotal").GetDecimal());
        var segundo = await (await http.PostAsJsonAsync($"{rota}/itens",
            new { tipo = "MaoDeObra", descricao = "Troca", quantidade = 1.5, valorUnitario = 100 })).LerAsync();
        Assert.Equal(331.00m, segundo.GetProperty("valorTotal").GetDecimal());

        await MudarAsync(http, rota, "EmExecucao");
        await MudarAsync(http, rota, "Concluida");
        var itemTardio = await http.PostAsJsonAsync($"{rota}/itens",
            new { tipo = "Peca", descricao = "X", quantidade = 1, valorUnitario = 1 });
        Assert.Equal(HttpStatusCode.Conflict, itemTardio.StatusCode);
        var entregue = await MudarAsync(http, rota, "Entregue");
        Assert.Empty(Proximos(entregue));
        var cancelar = await http.PatchAsJsonAsync($"{rota}/status", new { status = "Cancelada" });
        Assert.Equal(HttpStatusCode.Conflict, cancelar.StatusCode);

        var detalhe = await (await http.GetAsync(rota)).LerAsync();
        Assert.Equal(nome, detalhe.GetProperty("cliente").GetProperty("nome").GetString());
        Assert.Equal("Gol", detalhe.GetProperty("veiculo").GetProperty("modelo").GetString());
        Assert.Equal(2, detalhe.GetProperty("itens").GetArrayLength());
        Assert.Equal(0, detalhe.GetProperty("checklist").GetArrayLength());
        Assert.Equal(0, detalhe.GetProperty("fotos").GetArrayLength());
        Assert.Equal(331.00m, detalhe.GetProperty("valorTotal").GetDecimal());

        var placa = veiculo.GetProperty("placaOuSerie").GetString()!;
        foreach (var busca in new[] { nome, $"{placa[..3]}-{placa[3..]}".ToLowerInvariant() })
        {
            var lista = await (await http.GetAsync($"/api/os?status=Entregue&busca={Uri.EscapeDataString(busca)}")).LerAsync();
            Assert.Equal(1, lista.GetProperty("total").GetInt32());
            Assert.Equal(331.00m, lista.GetProperty("itens")[0].GetProperty("valorTotal").GetDecimal());
        }

        var outroStatus = await (await http.GetAsync($"/api/os?status=Aberta&busca={Uri.EscapeDataString(nome)}")).LerAsync();
        Assert.Equal(0, outroStatus.GetProperty("total").GetInt32());
    }

    /// <summary>
    /// Entradas inválidas na API de ordens retornam o status esperado: veículo de outro cliente (400), transição
    /// não permitida com ProblemDetails (409), status fora do enum ou ausente (400), item incompleto (400), status
    /// de filtro inválido (400), ordem inexistente (404) e método não permitido (405).
    /// </summary>
    [Fact]
    public async Task Entradas_invalidas()
    {
        var http = await fixture.ClienteAutenticadoAsync();
        var (cliente, veiculo) = await http.CriarClienteComVeiculoAsync();
        var (_, veiculoDeOutro) = await http.CriarClienteComVeiculoAsync();

        var alheio = await http.PostAsJsonAsync("/api/os",
            new { clienteId = cliente.Id(), veiculoId = veiculoDeOutro.Id(), relatoCliente = "x" });
        Assert.Equal(HttpStatusCode.BadRequest, alheio.StatusCode);

        var rota = $"/api/os/{(await http.AbrirOrdemAsync(cliente, veiculo)).Id()}";

        var salto = await http.PatchAsJsonAsync($"{rota}/status", new { status = "Entregue" });
        Assert.Equal(HttpStatusCode.Conflict, salto.StatusCode);
        Assert.Equal("application/problem+json", salto.Content.Headers.ContentType?.MediaType);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await http.PatchAsJsonAsync($"{rota}/status", new { status = 7 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await http.PatchAsJsonAsync($"{rota}/status", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await http.PostAsJsonAsync($"{rota}/itens", new { tipo = "Peca", descricao = "x", quantidade = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.GetAsync("/api/os?status=99")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync($"/api/os/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await http.DeleteAsync(rota)).StatusCode);
    }

    /// <summary>
    /// Oito aberturas simultâneas recebem números sequenciais distintos. Duas alterações concorrentes na mesma
    /// ordem: a segunda a salvar recebe ConflitoException pelo controle de versão, e a alteração perdida não chega
    /// ao banco.
    /// </summary>
    [Fact]
    public async Task Alteracao_concorrente_gera_conflito_e_numeros_nao_repetem()
    {
        var http = await fixture.ClienteAutenticadoAsync();
        var (cliente, veiculo) = await http.CriarClienteComVeiculoAsync();
        var ordens = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => http.AbrirOrdemAsync(cliente, veiculo)));
        Assert.Equal(8, ordens.Select(o => o.GetProperty("numeroSequencial").GetInt32()).Distinct().Count());

        await using var a = fixture.Api.Services.CreateAsyncScope();
        await using var b = fixture.Api.Services.CreateAsyncScope();
        var id = ordens[0].Id();
        var ordemA = await a.ServiceProvider.GetRequiredService<IOrdemServicoRepository>().ObterCompletaAsync(id, default);
        var ordemB = await b.ServiceProvider.GetRequiredService<IOrdemServicoRepository>().ObterCompletaAsync(id, default);

        ordemA!.AdicionarItem(TipoItem.Peca, "Filtro", 1, 10, DateTimeOffset.UtcNow);
        await a.ServiceProvider.GetRequiredService<IUnidadeDeTrabalho>().SalvarAsync(default);
        ordemB!.AvancarStatus(StatusOS.Cancelada, DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<ConflitoException>(() =>
            b.ServiceProvider.GetRequiredService<IUnidadeDeTrabalho>().SalvarAsync(default));

        var db = a.ServiceProvider.GetRequiredService<OficinaDbContext>();
        Assert.False(await db.Ordens.AnyAsync(o => o.Id == id && o.Status == StatusOS.Cancelada));
    }

    /// <summary>Lê a lista proximosStatus de uma ordem como vetor de textos.</summary>
    /// <param name="ordem">Corpo JSON da ordem.</param>
    /// <returns>Status possíveis como textos.</returns>
    private static string[] Proximos(JsonElement ordem) =>
        ordem.GetProperty("proximosStatus").EnumerateArray().Select(s => s.GetString()!).ToArray();

    /// <summary>Altera o status de uma ordem pela API e confirma que a resposta é 200 com o novo status.</summary>
    /// <param name="http">Cliente HTTP autenticado.</param>
    /// <param name="rota">Rota da ordem, como /api/os/{id}.</param>
    /// <param name="status">Novo status, pelo nome do enum.</param>
    /// <returns>Corpo JSON da ordem após a mudança.</returns>
    private static async Task<JsonElement> MudarAsync(HttpClient http, string rota, string status)
    {
        var resposta = await http.PatchAsJsonAsync($"{rota}/status", new { status });
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.LerAsync();
        Assert.Equal(status, corpo.GetProperty("status").GetString());
        return corpo;
    }
}
