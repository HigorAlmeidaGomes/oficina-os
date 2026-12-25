using Oficina.Domain.Enums;

namespace Oficina.Application.Dtos;

/// <summary>Representação de um item do checklist para a API.</summary>
/// <param name="Id">Identificador do item.</param>
/// <param name="Categoria">Categoria do item de checklist.</param>
/// <param name="Descricao">Descrição da verificação realizada.</param>
/// <param name="Status">Resultado da verificação.</param>
/// <param name="Observacao">Observação complementar; nulo quando não informada.</param>
public sealed record ChecklistResponse(Guid Id, string Categoria, string Descricao, StatusChecklist Status,
    string? Observacao);
