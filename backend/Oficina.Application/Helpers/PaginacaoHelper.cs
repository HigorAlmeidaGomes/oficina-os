using Oficina.Application.Dtos;
using Oficina.Domain.Ports;

namespace Oficina.Application.Helpers;

/// <summary>Normalização de paginação (página e tamanho) e montagem do envelope de resposta paginada.</summary>
public static class PaginacaoHelper
{
    /// <summary>Tamanho de página usado quando o cliente não informa um valor.</summary>
    public const int TamanhoPadrao = 20;

    /// <summary>Maior tamanho de página aceito; valores acima são reduzidos a este limite.</summary>
    public const int TamanhoMaximo = 100;

    /// <summary>Maior número de página aceito, para evitar consultas com deslocamento absurdo.</summary>
    private const int PaginaMaxima = 1_000_000;

    /// <summary>Ajusta página e tamanho aos limites, consulta e monta o envelope de resposta.</summary>
    /// <typeparam name="T">Tipo dos registros retornados pela consulta.</typeparam>
    /// <typeparam name="TSaida">Tipo dos itens após o mapeamento para a resposta da API.</typeparam>
    /// <param name="pagina">Número da página pedido pelo cliente; nulo ou menor que 1 vira 1 e acima de 1.000.000 vira
    /// 1.000.000.</param>
    /// <param name="tamanhoPagina">Tamanho pedido; nulo vira <see cref="TamanhoPadrao"/> e o valor é limitado entre 1 e
    /// <see cref="TamanhoMaximo"/>.</param>
    /// <param name="consultar">Função que recebe o número da página e o tamanho já ajustados e retorna a página de
    /// registros.</param>
    /// <param name="mapear">Função que converte cada registro para o tipo de saída.</param>
    /// <returns>Envelope com os itens mapeados, a página e o tamanho efetivamente usados, e o total de
    /// registros.</returns>
    public static async Task<PaginaResponse<TSaida>> ListarAsync<T, TSaida>(int? pagina, int? tamanhoPagina,
        Func<int, int, Task<Pagina<T>>> consultar, Func<T, TSaida> mapear)
    {
        var numero = Math.Clamp(pagina ?? 1, 1, PaginaMaxima);
        var tamanho = Math.Clamp(tamanhoPagina ?? TamanhoPadrao, 1, TamanhoMaximo);
        var resultado = await consultar(numero, tamanho);

        return new PaginaResponse<TSaida>(resultado.Itens.Select(mapear).ToList(), numero, tamanho, resultado.Total);
    }
}
