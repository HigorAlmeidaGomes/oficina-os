using Oficina.Domain.Enums;
using Oficina.Domain.Exceptions;
using Oficina.Domain.Helpers;

namespace Oficina.Domain.Entities;

/// <summary>
/// Peça ou serviço lançado em uma ordem de serviço, com quantidade e valor unitário validados.
/// </summary>
public class ItemOS
{
    /// <summary>Quantidade máxima aceita por item (até 3 casas decimais).</summary>
    public const decimal QuantidadeMaxima = 999_999.999m;

    /// <summary>Valor unitário máximo aceito por item (até 2 casas decimais).</summary>
    public const decimal ValorUnitarioMaximo = 9_999_999.99m;

    /// <summary>Construtor sem parâmetros usado pelo EF Core para materializar a entidade.</summary>
    private ItemOS() { }

    /// <summary>
    /// Cria um item de OS. Chamado apenas pela própria <see cref="OrdemServico"/>, que garante o estado da OS.
    /// </summary>
    /// <param name="ordemServicoId">Id da OS dona do item (já validado pela OS).</param>
    /// <param name="tipo">Natureza do item: peça ou mão de obra.</param>
    /// <param name="descricao">Descrição do item. Obrigatória, até 200 caracteres.</param>
    /// <param name="quantidade">Quantidade maior que zero, no máximo <see cref="QuantidadeMaxima"/> e com até
    /// 3 casas decimais.</param>
    /// <param name="valorUnitario">Valor unitário de zero até <see cref="ValorUnitarioMaximo"/>, com até 2 casas
    /// decimais.</param>
    /// <exception cref="ValidacaoException">
    /// Lançada quando tipo, descrição, quantidade ou valor unitário são inválidos.
    /// </exception>
    internal ItemOS(Guid ordemServicoId, TipoItem tipo, string? descricao, decimal quantidade, decimal valorUnitario)
    {
        OrdemServicoId = ordemServicoId;
        Tipo = ValidacaoHelper.Enumerado(tipo, "tipo");
        Descricao = ValidacaoHelper.Texto(descricao, "descricao", 200);

        if (quantidade <= 0 || quantidade > QuantidadeMaxima || !quantidade.TemNoMaximoCasas(3))
            throw new ValidacaoException("quantidade",
                "A quantidade deve ser maior que zero, com até 3 casas decimais.");
        if (valorUnitario < 0 || valorUnitario > ValorUnitarioMaximo || !valorUnitario.TemNoMaximoCasas(2))
            throw new ValidacaoException("valorUnitario",
                "O valor unitário não pode ser negativo e aceita até 2 casas decimais.");

        Quantidade = quantidade;
        ValorUnitario = valorUnitario;
    }

    /// <summary>Identificador único do item (gerado na criação).</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Id da ordem de serviço à qual o item pertence.</summary>
    public Guid OrdemServicoId { get; private set; }

    /// <summary>Natureza do item (peça ou mão de obra).</summary>
    public TipoItem Tipo { get; private set; }

    /// <summary>Descrição do item lançado.</summary>
    public string Descricao { get; private set; } = null!;

    /// <summary>Quantidade lançada, sempre maior que zero.</summary>
    public decimal Quantidade { get; private set; }

    /// <summary>Valor unitário do item, não negativo.</summary>
    public decimal ValorUnitario { get; private set; }

    /// <summary>Quantidade x valor unitário, arredondado para centavos.</summary>
    public decimal Subtotal => (Quantidade * ValorUnitario).ArredondarCentavos();
}
