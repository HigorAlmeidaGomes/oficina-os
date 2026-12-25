using System.Net.Http.Json;
using System.Text.Json;

namespace Oficina.Integration.Tests;

/// <summary>
/// Utilitários de teste: CPF e placa sintéticos, leitura de respostas JSON, asserts de validação e criação de
/// cliente, veículo e ordem de serviço pela API.
/// </summary>
internal static class Dados
{
    /// <summary>
    /// Contador que gera os nove dígitos-base de cada CPF. Começa em 100.000.000 e é incrementado a cada chamada de
    /// Cpf.
    /// </summary>
    private static int _sequencia = 100_000_000;

    /// <summary>CPF sintético com dígitos verificadores válidos, único por chamada.</summary>
    /// <returns>CPF de 11 dígitos com verificadores válidos, distinto a cada chamada dentro do processo.</returns>
    public static string Cpf()
    {
        var digitos = Interlocked.Increment(ref _sequencia).ToString();
        for (var n = 0; n < 2; n++)
        {
            var soma = digitos.Select((c, i) => (c - '0') * (digitos.Length + 1 - i)).Sum();
            digitos += (soma * 10 % 11 % 10).ToString();
        }

        return digitos;
    }

    /// <summary>Gera uma placa sintética única: T seguido de 6 caracteres hexadecimais maiúsculos.</summary>
    /// <returns>Placa com 7 caracteres.</returns>
    public static string Placa() => "T" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    /// <summary>Lê o corpo da resposta como JSON.</summary>
    /// <param name="resposta">Resposta HTTP a ler. Não nula.</param>
    /// <returns>Corpo JSON da resposta como JsonElement.</returns>
    public static async Task<JsonElement> LerAsync(this HttpResponseMessage resposta) =>
        await resposta.Content.ReadFromJsonAsync<JsonElement>();

    /// <summary>Confirma um 400 com erro no campo informado.</summary>
    /// <param name="resposta">Resposta HTTP a verificar. Não nula.</param>
    /// <param name="campo">Nome do campo que deve aparecer no dicionário de erros.</param>
    public static async Task DeveRecusarCampoAsync(this HttpResponseMessage resposta, string campo)
    {
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.True((await resposta.LerAsync()).GetProperty("errors").TryGetProperty(campo, out _), campo);
    }

    /// <summary>Lê o identificador (GUID) da propriedade id de um elemento JSON.</summary>
    /// <param name="elemento">Elemento JSON com a propriedade id.</param>
    /// <returns>Identificador lido do elemento.</returns>
    public static Guid Id(this JsonElement elemento) => elemento.GetProperty("id").GetGuid();

    /// <summary>Cria, pela API, um cliente com CPF sintético e um veículo vinculado a ele.</summary>
    /// <param name="http">Cliente HTTP autenticado usado nas requisições.</param>
    /// <param name="nome">Nome do cliente criado.</param>
    /// <returns>Tupla com o cliente e o veículo criados, em JSON.</returns>
    public static async Task<(JsonElement Cliente, JsonElement Veiculo)> CriarClienteComVeiculoAsync(
        this HttpClient http, string nome = "Cliente Teste")
    {
        var cliente = await (await http.PostAsJsonAsync("/api/clientes",
            new { nome, telefone = "62999990000", documento = Cpf() })).LerAsync();
        var veiculo = await (await http.PostAsJsonAsync("/api/veiculos",
            new { clienteId = cliente.Id(), modelo = "Gol", marca = "VW", placaOuSerie = Placa() })).LerAsync();
        return (cliente, veiculo);
    }

    /// <summary>
    /// Abre, pela API, uma ordem de serviço para o cliente e o veículo informados, e confirma o status 201.
    /// </summary>
    /// <param name="http">Cliente HTTP autenticado usado na requisição.</param>
    /// <param name="cliente">Cliente JSON retornado pela criação.</param>
    /// <param name="veiculo">Veículo JSON retornado pela criação.</param>
    /// <returns>Corpo JSON da ordem criada.</returns>
    public static async Task<JsonElement> AbrirOrdemAsync(this HttpClient http, JsonElement cliente, JsonElement veiculo)
    {
        var resposta = await http.PostAsJsonAsync("/api/os",
            new { clienteId = cliente.Id(), veiculoId = veiculo.Id(), relatoCliente = "Barulho" });
        Assert.Equal(System.Net.HttpStatusCode.Created, resposta.StatusCode);
        return await resposta.LerAsync();
    }
}
