using Oficina.Domain.Exceptions;
using Oficina.Domain.Helpers;

namespace Oficina.Domain.Tests;

/// <summary>Testes dos helpers de validação de campos, que lançam ValidacaoException com o nome do campo.</summary>
public class ValidacaoHelperTests
{
    /// <summary>
    /// Texto é aparado e aceito quando cabe no limite depois do corte. Texto que ultrapassa o limite (4 caracteres
    /// com máximo 3) lança ValidacaoException com o nome do campo.
    /// </summary>
    [Fact]
    public void Texto_apara_e_respeita_o_limite_depois_de_aparar()
    {
        Assert.Equal("abc", ValidacaoHelper.Texto("  abc  ", "campo", 3));
        var erro = Assert.Throws<ValidacaoException>(() => ValidacaoHelper.Texto("abcd", "campo", 3));
        Assert.Equal("campo", erro.Campo);
    }

    /// <summary>
    /// Texto opcional em branco vira nulo. Texto com caractere nulo é recusado com ValidacaoException.
    /// </summary>
    [Fact]
    public void Texto_opcional_vazio_vira_nulo()
    {
        Assert.Null(ValidacaoHelper.TextoOpcional("   ", "campo", 3));
        Assert.Throws<ValidacaoException>(() => ValidacaoHelper.TextoOpcional("a\0", "campo", 3));
    }

    /// <summary>
    /// Valor obrigatório presente é devolvido, inclusive zero. Valor ausente (null) lança ValidacaoException com o
    /// campo e a mensagem padrão.
    /// </summary>
    [Fact]
    public void Obrigatorio_devolve_o_valor_ou_informa_o_campo()
    {
        Assert.Equal(0m, ValidacaoHelper.Obrigatorio<decimal>(0m, "valor"));

        var erro = Assert.Throws<ValidacaoException>(() => ValidacaoHelper.Obrigatorio<decimal>(null, "valor"));
        Assert.Equal("valor", erro.Campo);
        Assert.Equal("O campo 'valor' é obrigatório.", erro.Message);
    }

    /// <summary>Identificador Guid.Empty é recusado com ValidacaoException.</summary>
    [Fact]
    public void Identificador_vazio_e_recusado() =>
        Assert.Throws<ValidacaoException>(() => ValidacaoHelper.Identificador(Guid.Empty, "id"));
}
