namespace Oficina.Application.Dtos;

/// <summary>Resposta paginada genérica de uma listagem.</summary>
/// <typeparam name="T">Tipo dos itens da página.</typeparam>
/// <param name="Itens">Itens da página atual.</param>
/// <param name="Pagina">Número da página retornada, a partir de 1.</param>
/// <param name="TamanhoPagina">Quantidade máxima de registros por página.</param>
/// <param name="Total">Total de registros que atendem ao filtro, em todas as páginas.</param>
public sealed record PaginaResponse<T>(IReadOnlyList<T> Itens, int Pagina, int TamanhoPagina, int Total);
