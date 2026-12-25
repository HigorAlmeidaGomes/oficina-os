using System.Net;
using System.Net.Http.Json;

namespace Oficina.Integration.Tests;

/// <summary>
/// Testes de integração do cadastro de clientes e veículos pela API real, incluindo busca, paginação, validação,
/// duplicidade e vínculos com ordens de serviço.
/// </summary>
/// <param name="fixture">Fixture compartilhada da API e do banco. Não nula.</param>
[Collection(ColecaoApi.Nome)]
public class CadastroTests(ApiFixture fixture)
{
    /// <summary>
    /// CRUD de cliente pela API: cadastro com cabeçalho Location, busca paginada (página 2 com tamanho 1), busca
    /// por documento, teto de 100 itens por página, busca com % tratada como texto, alteração e exclusão. Depois da
    /// exclusão, a consulta responde 404.
    /// </summary>
    [Fact]
    public async Task Crud_de_cliente_com_busca_e_paginacao()
    {
        var http = await fixture.ClienteAutenticadoAsync();
        var marca = Guid.NewGuid().ToString("N")[..8];
        var cpf = Dados.Cpf();

        var criacao = await http.PostAsJsonAsync("/api/clientes",
            new { nome = $"Ana {marca}", telefone = "(62) 98888-7777", documento = cpf });
        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        Assert.NotNull(criacao.Headers.Location);
        var id = (await criacao.LerAsync()).Id();

        await http.PostAsJsonAsync("/api/clientes",
            new { nome = $"Bia {marca}", telefone = "62988887777", documento = Dados.Cpf() });

        var pagina = await (await http.GetAsync($"/api/clientes?busca={marca}&pagina=2&tamanhoPagina=1")).LerAsync();
        Assert.Equal(2, pagina.GetProperty("total").GetInt32());
        Assert.Equal(2, pagina.GetProperty("pagina").GetInt32());
        Assert.Equal($"Bia {marca}", pagina.GetProperty("itens")[0].GetProperty("nome").GetString());

        var porDocumento = await (await http.GetAsync($"/api/clientes?busca={cpf}")).LerAsync();
        Assert.Equal(1, porDocumento.GetProperty("total").GetInt32());

        var teto = await (await http.GetAsync("/api/clientes?tamanhoPagina=9999")).LerAsync();
        Assert.Equal(100, teto.GetProperty("tamanhoPagina").GetInt32());

        var curinga = await (await http.GetAsync("/api/clientes?busca=%25")).LerAsync();
        Assert.Equal(0, curinga.GetProperty("total").GetInt32());

        var alterado = await http.PutAsJsonAsync($"/api/clientes/{id}",
            new { nome = "Ana Maria", telefone = "62911112222", documento = cpf });
        Assert.Equal(HttpStatusCode.OK, alterado.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/clientes/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync($"/api/clientes/{id}")).StatusCode);
    }

    /// <summary>
    /// Documento inválido retorna 400 com erro no campo documento. Tipo errado no corpo retorna 400 sem vazar nomes
    /// internos. Documento repetido e placa repetida (em minúsculas) retornam 409. Veículo com cliente inexistente
    /// retorna 400.
    /// </summary>
    [Fact]
    public async Task Validacao_e_duplicidade()
    {
        var http = await fixture.ClienteAutenticadoAsync();

        var invalido = await http.PostAsJsonAsync("/api/clientes",
            new { nome = "X", telefone = "62999990000", documento = "123" });
        await invalido.DeveRecusarCampoAsync("documento");

        var tipoErrado = await http.PostAsJsonAsync("/api/clientes", new { nome = 5 });
        Assert.Equal(HttpStatusCode.BadRequest, tipoErrado.StatusCode);
        Assert.DoesNotContain("Oficina.", await tipoErrado.Content.ReadAsStringAsync());

        var (cliente, veiculo) = await http.CriarClienteComVeiculoAsync();
        var documentoRepetido = await http.PostAsJsonAsync("/api/clientes",
            new { nome = "Y", telefone = "62999990000", documento = cliente.GetProperty("documento").GetString() });
        Assert.Equal(HttpStatusCode.Conflict, documentoRepetido.StatusCode);

        var placaRepetida = await http.PostAsJsonAsync("/api/veiculos", new
        {
            clienteId = cliente.Id(),
            modelo = "Uno",
            marca = "Fiat",
            placaOuSerie = veiculo.GetProperty("placaOuSerie").GetString()!.ToLowerInvariant()
        });
        Assert.Equal(HttpStatusCode.Conflict, placaRepetida.StatusCode);

        var semDono = await http.PostAsJsonAsync("/api/veiculos",
            new { clienteId = Guid.NewGuid(), modelo = "Uno", marca = "Fiat", placaOuSerie = Dados.Placa() });
        Assert.Equal(HttpStatusCode.BadRequest, semDono.StatusCode);
    }

    /// <summary>
    /// Veículos podem ser filtrados por cliente e alterados. Enquanto o veículo existe, o cliente não pode ser
    /// excluído (409). Depois de excluir o veículo, o cliente pode ser excluído (204).
    /// </summary>
    [Fact]
    public async Task Veiculos_filtram_por_cliente_e_sao_editaveis()
    {
        var http = await fixture.ClienteAutenticadoAsync();
        var (cliente, veiculo) = await http.CriarClienteComVeiculoAsync();

        var lista = await (await http.GetAsync($"/api/veiculos?clienteId={cliente.Id()}")).LerAsync();
        Assert.Equal(1, lista.GetProperty("total").GetInt32());

        var alterado = await http.PutAsJsonAsync($"/api/veiculos/{veiculo.Id()}", new
        {
            clienteId = cliente.Id(),
            modelo = "Polo",
            marca = "VW",
            placaOuSerie = Dados.Placa(),
            ano = 2022,
            quilometragem = 500
        });
        Assert.Equal("Polo", (await alterado.LerAsync()).GetProperty("modelo").GetString());

        Assert.Equal(HttpStatusCode.Conflict, (await http.DeleteAsync($"/api/clientes/{cliente.Id()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/veiculos/{veiculo.Id()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/clientes/{cliente.Id()}")).StatusCode);
    }

    /// <summary>
    /// Veículo e cliente com ordem de serviço aberta não podem ser excluídos (409), e o veículo não pode trocar de
    /// cliente (409).
    /// </summary>
    [Fact]
    public async Task Vinculo_com_os_impede_exclusao_e_troca_de_dono()
    {
        var http = await fixture.ClienteAutenticadoAsync();
        var (cliente, veiculo) = await http.CriarClienteComVeiculoAsync();
        var (outro, _) = await http.CriarClienteComVeiculoAsync();
        await http.AbrirOrdemAsync(cliente, veiculo);

        Assert.Equal(HttpStatusCode.Conflict, (await http.DeleteAsync($"/api/veiculos/{veiculo.Id()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await http.DeleteAsync($"/api/clientes/{cliente.Id()}")).StatusCode);

        var troca = await http.PutAsJsonAsync($"/api/veiculos/{veiculo.Id()}", new
        {
            clienteId = outro.Id(),
            modelo = "Gol",
            marca = "VW",
            placaOuSerie = veiculo.GetProperty("placaOuSerie").GetString()
        });
        Assert.Equal(HttpStatusCode.Conflict, troca.StatusCode);
    }
}
