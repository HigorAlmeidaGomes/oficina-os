using Microsoft.EntityFrameworkCore;
using Oficina.Domain.Entities;
using Oficina.Domain.Ports;

namespace Oficina.Adapters.Data.Helpers;

/// <summary>Apoio às consultas dos repositórios.</summary>
public static class ConsultaHelper
{
    /// <summary>Caractere de escape dos padrões gerados aqui; informe-o ao ILIKE.</summary>
    public const string Escape = "\\";

    /// <summary>Padrão ILIKE "contém", escapando os curingas digitados pelo usuário.</summary>
    /// <param name="termo">Texto digitado pelo usuário, sem normalização prévia. Não deve ser nulo.</param>
    /// <returns>Padrão no formato %termo% com \, % e _ escapados, pronto para uso em ILIKE com Escape.</returns>
    public static string Contem(string termo) =>
        "%" + termo.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

    /// <summary>
    /// Padrão para placa ou série, normalizado como o valor gravado. Se nada sobrar da normalização, usa o termo
    /// como digitado.
    /// </summary>
    /// <param name="termo">Placa ou número de série digitado pelo usuário. Não deve ser nulo.</param>
    /// <returns>
    /// Padrão ILIKE com a placa/série normalizada; se a normalização resultar em vazio, usa o termo sem espaços nas
    /// extremidades.
    /// </returns>
    public static string ContemPlaca(string termo)
    {
        var normalizado = VeiculoEquipamento.NormalizarPlacaOuSerie(termo);
        return Contem(normalizado.Length == 0 ? termo.Trim() : normalizado);
    }

    /// <summary>
    /// Aplica ordenação, contagem total e paginação a uma consulta. Conta os registros antes de paginar e busca a
    /// página com Skip e Take.
    /// </summary>
    /// <typeparam name="T">Tipo da entidade consultada (classe de referência).</typeparam>
    /// <param name="consulta">Consulta base a paginar; é executada no banco. Não nulo.</param>
    /// <param name="pagina">Número da página, começando em 1. O deslocamento é (pagina - 1) × tamanho.</param>
    /// <param name="tamanho">Quantidade de itens por página.</param>
    /// <param name="ordenar">
    /// Função que aplica a ordenação à consulta antes da paginação. Deve ser determinística.
    /// </param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>
    /// Pagina&lt;T&gt; com os itens da página solicitada e o total de registros da consulta sem paginação.
    /// </returns>
    public static async Task<Pagina<T>> PaginarAsync<T>(this IQueryable<T> consulta, int pagina, int tamanho,
        Func<IQueryable<T>, IQueryable<T>> ordenar, CancellationToken ct) where T : class
    {
        var total = await consulta.CountAsync(ct);
        var itens = await ordenar(consulta).Skip((pagina - 1) * tamanho).Take(tamanho).ToListAsync(ct);
        return new Pagina<T>(itens, total);
    }
}
