using Oficina.Domain.Enums;
using Oficina.Domain.Helpers;

namespace Oficina.Domain.Entities;

/// <summary>
/// Item do checklist de uma ordem de serviço (categoria, descrição e resultado da verificação).
/// </summary>
public class ChecklistItem
{
    /// <summary>Construtor sem parâmetros usado pelo EF Core para materializar a entidade.</summary>
    private ChecklistItem() { }

    /// <summary>
    /// Cria um item de checklist validando identificador, textos e status.
    /// </summary>
    /// <param name="ordemServicoId">Id da OS à qual o item pertence. Não pode ser vazio.</param>
    /// <param name="categoria">Categoria do item (ex.: freios). Obrigatória, até 80 caracteres.</param>
    /// <param name="descricao">Descrição da verificação. Obrigatória, até 200 caracteres.</param>
    /// <param name="status">Resultado da verificação. Deve ser um valor válido do enum.</param>
    /// <param name="observacao">Observação livre opcional, até 1000 caracteres; nulo ou vazio vira nulo.</param>
    /// <exception cref="Oficina.Domain.Exceptions.ValidacaoException">
    /// Lançada quando algum campo é inválido ou excede o tamanho máximo.
    /// </exception>
    public ChecklistItem(Guid ordemServicoId, string? categoria, string? descricao, StatusChecklist status,
        string? observacao = null)
    {
        OrdemServicoId = ValidacaoHelper.Identificador(ordemServicoId, "ordemServicoId");
        Categoria = ValidacaoHelper.Texto(categoria, "categoria", 80);
        Descricao = ValidacaoHelper.Texto(descricao, "descricao", 200);
        Status = ValidacaoHelper.Enumerado(status, "status");
        Observacao = ValidacaoHelper.TextoOpcional(observacao, "observacao", 1000);
    }

    /// <summary>Identificador único do item (gerado na criação).</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Id da ordem de serviço à qual o item pertence.</summary>
    public Guid OrdemServicoId { get; private set; }

    /// <summary>Categoria do item de checklist.</summary>
    public string Categoria { get; private set; } = null!;

    /// <summary>Descrição da verificação realizada.</summary>
    public string Descricao { get; private set; } = null!;

    /// <summary>Resultado da verificação (OK, atenção, crítico ou não aplicável).</summary>
    public StatusChecklist Status { get; private set; }

    /// <summary>Observação livre complementar; nulo quando não informada.</summary>
    public string? Observacao { get; private set; }
}
