using System.Globalization;
using Oficina.Domain.Helpers;

namespace Oficina.Domain.Tests;

/// <summary>Testes das extensões de decimal usadas em valores monetários.</summary>
public class DecimalHelperTests
{
    /// <summary>
    /// Verifica se um valor tem no máximo N casas decimais. Zeros finais não contam: 1,2300 tem no máximo 2 casas,
    /// mas 1,234 não.
    /// </summary>
    /// <param name="valor">Valor decimal informado como texto, com ponto como separador.</param>
    /// <param name="casas">Quantidade máxima de casas decimais testada.</param>
    /// <param name="esperado">Resultado esperado: true se o valor cabe no limite de casas.</param>
    [Theory]
    [InlineData("1.2300", 2, true)]
    [InlineData("1.234", 2, false)]
    [InlineData("1.234", 3, true)]
    [InlineData("-0.001", 2, false)]
    public void Confere_casas_decimais(string valor, int casas, bool esperado) =>
        Assert.Equal(esperado, Converter(valor).TemNoMaximoCasas(casas));

    /// <summary>
    /// Arredondamento para centavos vai para longe do zero: 0,005 vira 0,01 e -0,005 vira -0,01. Abaixo de meio
    /// centavo, o valor vira zero.
    /// </summary>
    /// <param name="valor">Valor decimal de entrada, como texto.</param>
    /// <param name="esperado">Valor esperado após o arredondamento, como texto.</param>
    [Theory]
    [InlineData("0.005", "0.01")]
    [InlineData("0.025", "0.03")]
    [InlineData("-0.005", "-0.01")]
    [InlineData("0.0049", "0.00")]
    public void Arredonda_centavos_para_longe_do_zero(string valor, string esperado) =>
        Assert.Equal(Converter(esperado), Converter(valor).ArredondarCentavos());

    /// <summary>Converte texto decimal com ponto como separador, independentemente da cultura do sistema.</summary>
    /// <param name="valor">Texto decimal a converter.</param>
    /// <returns>Valor decimal convertido.</returns>
    private static decimal Converter(string valor) => decimal.Parse(valor, CultureInfo.InvariantCulture);
}
