using Oficina.Domain.Helpers;

namespace Oficina.Domain.Tests;

/// <summary>Testes do contrato de entrada dos validadores de CPF e CNPJ, que exigem o número já normalizado.</summary>
public class DocumentoHelperTests
{
    /// <summary>
    /// Os dígitos verificadores são cobertos pelos testes de Documento. Aqui, o contrato de entrada normalizada: os
    /// validadores de CPF e CNPJ aceitam só o número já sem máscara.
    /// </summary>
    /// <param name="numero">Número com máscara ou letras minúsculas, que não é aceito pelos validadores.</param>
    [Theory]
    [InlineData("529.982.247-25")]
    [InlineData("11.222.333/0001-81")]
    [InlineData("12abc34501de35")]
    public void Exige_numero_normalizado(string numero)
    {
        Assert.False(DocumentoHelper.CpfValido(numero));
        Assert.False(DocumentoHelper.CnpjValido(numero));
    }

    /// <summary>
    /// CPF e CNPJ não se confundem: um número de 11 dígitos não é CNPJ válido e um número alfanumérico não é CPF
    /// válido.
    /// </summary>
    [Fact]
    public void Cpf_e_cnpj_nao_se_confundem()
    {
        Assert.False(DocumentoHelper.CnpjValido("52998224725"));
        Assert.False(DocumentoHelper.CpfValido("12ABC34501DE35"));
    }
}
