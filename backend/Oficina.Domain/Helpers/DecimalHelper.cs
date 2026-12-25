namespace Oficina.Domain.Helpers;

/// <summary>Precisão de valores e quantidades.</summary>
public static class DecimalHelper
{
    /// <summary>
    /// Verifica se o valor não tem casas decimais além do limite informado.
    /// </summary>
    /// <param name="valor">Valor decimal a ser conferido.</param>
    /// <param name="casas">Quantidade máxima de casas decimais permitida.</param>
    /// <returns>Verdadeiro quando arredondar para <paramref name="casas"/> casas não altera o valor.</returns>
    public static bool TemNoMaximoCasas(this decimal valor, int casas) => decimal.Round(valor, casas) == valor;

    /// <summary>
    /// Arredonda o valor para centavos, com arredondamento do ponto médio afastado de zero.
    /// </summary>
    /// <param name="valor">Valor decimal a ser arredondado.</param>
    /// <returns>O valor arredondado para duas casas decimais (ex.: 2,345 vira 2,35).</returns>
    public static decimal ArredondarCentavos(this decimal valor) =>
        decimal.Round(valor, 2, MidpointRounding.AwayFromZero);
}
