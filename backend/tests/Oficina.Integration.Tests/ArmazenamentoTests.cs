using Oficina.Adapters.Storage;
using Oficina.Domain.Exceptions;

namespace Oficina.Integration.Tests;

/// <summary>Testes de integração do armazenamento local de fotos, com uma pasta temporária por teste.</summary>
public sealed class ArmazenamentoTests : IDisposable
{
    /// <summary>Pasta temporária exclusiva de cada teste, criada na construção e removida no Dispose.</summary>
    private readonly string _pasta = Directory.CreateTempSubdirectory("oficina-fotos-").FullName;

    /// <summary>
    /// Foto salva recebe nome gerado (32 hexadecimais e extensão em minúsculas), pode ser lida com o tamanho
    /// original e depois removida. Após a remoção, abrir o arquivo devolve null.
    /// </summary>
    [Fact]
    public async Task Salva_com_nome_gerado_le_e_remove()
    {
        var armazenamento = new ArmazenamentoFotosLocal(_pasta);
        var nome = await armazenamento.SalvarAsync(new MemoryStream([1, 2, 3]), ".JPG", default);

        Assert.Matches("^[0-9a-f]{32}\\.jpg$", nome);
        await using (var conteudo = await armazenamento.AbrirAsync(nome, default))
            Assert.Equal(3, conteudo!.Length);

        await armazenamento.RemoverAsync(nome, default);
        Assert.Null(await armazenamento.AbrirAsync(nome, default));
    }

    /// <summary>
    /// Nomes fora do formato gerado (caminhos relativos, caminho absoluto do Windows e nome simples) devem ser
    /// recusados com ValidacaoException, impedindo leitura fora da pasta.
    /// </summary>
    /// <param name="nome">Nome de arquivo informado pelo teste.</param>
    [Theory]
    [InlineData("../segredo.jpg")]
    [InlineData("..\\segredo.jpg")]
    [InlineData("C:\\Windows\\win.ini")]
    [InlineData("foto.jpg")]
    public async Task Recusa_nome_externo(string nome) =>
        await Assert.ThrowsAsync<ValidacaoException>(() => new ArmazenamentoFotosLocal(_pasta).AbrirAsync(nome, default));

    /// <summary>
    /// Extensões fora de jpg, jpeg, png e webp, como .exe ou um caminho com .., devem ser recusadas com
    /// ValidacaoException.
    /// </summary>
    /// <param name="extensao">Extensão informada pelo teste.</param>
    [Theory]
    [InlineData(".exe")]
    [InlineData("/../x.jpg")]
    public async Task Recusa_extensao(string extensao) =>
        await Assert.ThrowsAsync<ValidacaoException>(() =>
            new ArmazenamentoFotosLocal(_pasta).SalvarAsync(new MemoryStream(), extensao, default));

    /// <summary>Remove a pasta temporária do teste.</summary>
    public void Dispose() => Directory.Delete(_pasta, true);
}
