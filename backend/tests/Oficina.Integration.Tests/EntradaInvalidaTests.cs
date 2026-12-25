using System.Net;
using System.Net.Http.Json;

namespace Oficina.Integration.Tests;

/// <summary>
/// Testes de entrada inválida na API: caractere nulo em buscas e campos retorna 400 com erro no campo; CNPJ
/// alfanumérico é cadastrado normalizado e encontrado pela busca.
/// </summary>
/// <param name="fixture">Fixture compartilhada da API e do banco. Não nula.</param>
[Collection(ColecaoApi.Nome)]
public class EntradaInvalidaTests(ApiFixture fixture)
{
    /// <summary>
    /// Busca com caractere nulo em clientes, veículos ou ordens deve retornar 400 com erro no campo busca.
    /// </summary>
    /// <param name="rota">Rota com a busca a testar.</param>
    [Theory]
    [InlineData("/api/clientes?busca=a%00b")]
    [InlineData("/api/veiculos?busca=%00")]
    [InlineData("/api/os?busca=abc%00")]
    public async Task Busca_com_caractere_nulo_retorna_400(string rota)
    {
        var http = await fixture.ClienteAutenticadoAsync();

        var resposta = await http.GetAsync(rota);

        await resposta.DeveRecusarCampoAsync("busca");
    }

    /// <summary>
    /// Campos com caractere nulo (nome, telefone, documento, placa/série, diagnóstico e descrição de item) devem
    /// ser recusados com 400 e erro no campo correspondente.
    /// </summary>
    [Fact]
    public async Task Campos_com_caractere_nulo_retornam_400()
    {
        var http = await fixture.ClienteAutenticadoAsync();
        var (cliente, veiculo) = await http.CriarClienteComVeiculoAsync();
        var rota = $"/api/os/{(await http.AbrirOrdemAsync(cliente, veiculo)).Id()}";

        async Task RecusaAsync(HttpMethod metodo, string url, object corpo, string campo)
        {
            var resposta = await http.SendAsync(new HttpRequestMessage(metodo, url) { Content = JsonContent.Create(corpo) });
            await resposta.DeveRecusarCampoAsync(campo);
        }

        var cpf = Dados.Cpf();
        await RecusaAsync(HttpMethod.Post, "/api/clientes", new { nome = "a\0", telefone = "62999990000", documento = cpf }, "nome");
        await RecusaAsync(HttpMethod.Post, "/api/clientes", new { nome = "a", telefone = "629999\09000", documento = cpf }, "telefone");
        await RecusaAsync(HttpMethod.Post, "/api/clientes", new { nome = "a", telefone = "62999990000", documento = cpf + "\0" }, "documento");
        await RecusaAsync(HttpMethod.Post, "/api/veiculos",
            new { clienteId = cliente.Id(), modelo = "m", marca = "m", placaOuSerie = "AB\0C" }, "placaOuSerie");
        await RecusaAsync(HttpMethod.Put, rota, new { relatoCliente = "ok", diagnosticoTecnico = "a\0b" }, "diagnosticoTecnico");
        await RecusaAsync(HttpMethod.Post, $"{rota}/itens",
            new { tipo = "Peca", descricao = "a\0", quantidade = 1, valorUnitario = 1 }, "descricao");
    }

    /// <summary>
    /// CNPJ alfanumérico é cadastrado em maiúsculas e sem máscara, encontrado pela busca com e sem máscara, e um
    /// segundo cadastro com o mesmo documento retorna 409.
    /// </summary>
    [Fact]
    public async Task Cnpj_alfanumerico_e_cadastrado_e_encontrado_pela_busca()
    {
        var http = await fixture.ClienteAutenticadoAsync();

        var criacao = await http.PostAsJsonAsync("/api/clientes",
            new { nome = "Empresa Alfanumérica", telefone = "6233330000", documento = "12.abc.345/01de-35" });
        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        Assert.Equal("12ABC34501DE35", (await criacao.LerAsync()).GetProperty("documento").GetString());

        foreach (var busca in new[] { "12ABC34501DE35", "12.abc.345/01DE-35" })
        {
            var lista = await (await http.GetAsync($"/api/clientes?busca={Uri.EscapeDataString(busca)}")).LerAsync();
            Assert.Equal(1, lista.GetProperty("total").GetInt32());
        }

        var repetido = await http.PostAsJsonAsync("/api/clientes",
            new { nome = "Outra", telefone = "6233330000", documento = "12ABC34501DE35" });
        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
    }
}
