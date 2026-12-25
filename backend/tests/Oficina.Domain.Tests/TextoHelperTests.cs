using Oficina.Domain.Helpers;

namespace Oficina.Domain.Tests;

/// <summary>Testes dos helpers de texto usados na validação e normalização de entradas.</summary>
public class TextoHelperTests
{
    /// <summary>
    /// Texto com caractere nulo em qualquer posição deve ser detectado. Texto vazio ou sem nulo deve resultar em
    /// false.
    /// </summary>
    /// <param name="texto">Texto a verificar.</param>
    /// <param name="esperado">Resultado esperado: true se houver caractere nulo.</param>
    [Theory]
    [InlineData("", false)]
    [InlineData("abc", false)]
    [InlineData("a\0c", true)]
    [InlineData("\0", true)]
    public void Detecta_caractere_nulo(string texto, bool esperado) =>
        Assert.Equal(esperado, texto.ContemCaractereNulo());

    /// <summary>
    /// Ao filtrar somente dígitos, apenas os dígitos ASCII de 0 a 9 são mantidos. Separadores e o dígito
    /// arábico-indico (U+0661) são descartados.
    /// </summary>
    [Fact]
    public void Filtra_somente_digitos_ascii() =>
        Assert.Equal("6299990000", "(62) 9999-0000 ramal \u0661".SomenteDigitos());

    /// <summary>
    /// Ao filtrar letras e dígitos, mantém letras ASCII e dígitos em maiúsculas, descartando pontuação e letras
    /// acentuadas (como é).
    /// </summary>
    [Fact]
    public void Filtra_letras_e_digitos_em_maiusculas() =>
        Assert.Equal("12ABC34501DE35", " 12.abc.345/01dé-e35 ".SomenteLetrasEDigitos());
}
