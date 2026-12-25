namespace Oficina.Domain.Ports;

/// <summary>Resultado paginado de uma consulta.</summary>
/// <typeparam name="T">Tipo dos itens da página.</typeparam>
/// <param name="Itens">Itens da página atual, na ordem da consulta.</param>
/// <param name="Total">Quantidade total de registros que atendem ao filtro, em todas as páginas.</param>
public sealed record Pagina<T>(IReadOnlyList<T> Itens, int Total);
