using Oficina.Domain.Entities;
using Oficina.Domain.Exceptions;
using Oficina.Domain.ValueObjects;

namespace Oficina.Domain.Tests;

/// <summary>
/// Testes das regras de cadastro na camada de domínio: Documento (CPF e CNPJ), Cliente e VeiculoEquipamento.
/// </summary>
public class CadastroTests
{
    /// <summary>Instante fixo usado nos testes, para que os resultados não dependam do relógio.</summary>
    private static readonly DateTimeOffset Agora = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    /// <summary>
    /// Documento válido, com ou sem máscara, deve ser guardado somente com os caracteres normalizados: dígitos, ou
    /// dígitos e letras maiúsculas no CNPJ alfanumérico.
    /// </summary>
    /// <param name="entrada">Documento informado, com ou sem máscara.</param>
    /// <param name="esperado">Número normalizado esperado.</param>
    [Theory]
    [InlineData("529.982.247-25", "52998224725")]
    [InlineData("52998224725", "52998224725")]
    [InlineData("11.222.333/0001-81", "11222333000181")]
    [InlineData("12.ABC.345/01DE-35", "12ABC34501DE35")]
    [InlineData("12abc34501de35", "12ABC34501DE35")]
    public void Documento_valido_guarda_so_digitos(string entrada, string esperado) =>
        Assert.Equal(esperado, Documento.Criar(entrada).Numero);

    /// <summary>
    /// Documento nulo, vazio, com formato errado, com dígitos verificadores incorretos ou com caracteres inválidos
    /// deve ser recusado com ValidacaoException.
    /// </summary>
    /// <param name="entrada">Documento inválido informado. Pode ser nulo.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("52998224724")]
    [InlineData("11222333000180")]
    [InlineData("11111111111")]
    [InlineData("00000000000000")]
    [InlineData("529982247AB25")]
    [InlineData("12ABC34501DE34")]
    [InlineData("12ABC34501DE3A")]
    [InlineData("12ABC34501D\u00C935")]
    [InlineData("AAAAAAAAAAAAAA")]
    [InlineData("5299822472A")]
    [InlineData("52998224725\0")]
    public void Documento_invalido(string? entrada) =>
        Assert.Throws<ValidacaoException>(() => Documento.Criar(entrada));

    /// <summary>
    /// O texto de Documento não deve conter o início do número, evitando vazamento de dado pessoal em logs ou
    /// mensagens.
    /// </summary>
    [Fact]
    public void Documento_nao_aparece_em_texto() =>
        Assert.DoesNotContain("529", Documento.Criar("52998224725").ToString());

    /// <summary>
    /// Cliente com nome e telefone formatados deve ser criado com nome aparado e telefone somente com dígitos. Nome
    /// vazio ou telefone curto deve ser recusado com ValidacaoException.
    /// </summary>
    [Fact]
    public void Cliente_normaliza_telefone_e_exige_campos()
    {
        var cliente = new Cliente(" Maria ", "(62) 99999-0000", "529.982.247-25", Agora);

        Assert.Equal("Maria", cliente.Nome);
        Assert.Equal("62999990000", cliente.Telefone);
        Assert.Throws<ValidacaoException>(() => new Cliente("", "62999990000", "52998224725", Agora));
        Assert.Throws<ValidacaoException>(() => new Cliente("Maria", "123", "52998224725", Agora));
    }

    /// <summary>
    /// Placa é normalizada para maiúsculas, sem separadores e espaços. Placa inválida, ano abaixo de 1900 e
    /// quilometragem negativa devem ser recusados com ValidacaoException.
    /// </summary>
    [Fact]
    public void Veiculo_normaliza_placa_e_valida_ano_e_km()
    {
        var clienteId = Guid.NewGuid();
        var veiculo = new VeiculoEquipamento(clienteId, "Gol", "VW", " abc-1d23 ", 2027, 0, Agora);

        Assert.Equal("ABC1D23", veiculo.PlacaOuSerie);
        Assert.Throws<ValidacaoException>(() => new VeiculoEquipamento(clienteId, "Gol", "VW", "-", null, null, Agora));
        Assert.Throws<ValidacaoException>(() => new VeiculoEquipamento(clienteId, "Gol", "VW", "A1", 1899, null, Agora));
        Assert.Throws<ValidacaoException>(() => new VeiculoEquipamento(clienteId, "Gol", "VW", "A1", null, -1, Agora));
    }
}
