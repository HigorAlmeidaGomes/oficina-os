using System.Text.RegularExpressions;
using Oficina.Domain.Exceptions;
using Oficina.Domain.Ports;

namespace Oficina.Adapters.Storage;

/// <summary>
/// Armazena fotos em um diretório local, com nomes gerados pelo servidor. Os nomes são validados antes de qualquer
/// acesso, o que impede path traversal.
/// </summary>
/// <param name="diretorio">
/// Caminho do diretório de armazenamento. Pode ser relativo; é resolvido para caminho absoluto na construção. Não
/// nulo.
/// </param>
public sealed partial class ArmazenamentoFotosLocal(string diretorio) : IArmazenamentoFotos
{
    /// <summary>Extensões de imagem aceitas, em minúsculas, com ponto inicial.</summary>
    private static readonly string[] ExtensoesPermitidas = [".jpg", ".jpeg", ".png", ".webp"];
    /// <summary>Caminho absoluto do diretório de armazenamento, resolvido na construção.</summary>
    private readonly string _diretorio = Path.GetFullPath(diretorio);

    /// <summary>
    /// Grava o conteúdo em um arquivo novo cujo nome é gerado pelo servidor (GUID sem hífens mais a extensão
    /// normalizada). Aceita somente jpg, jpeg, png e webp.
    /// </summary>
    /// <param name="conteudo">Fluxo com a imagem. É copiado integralmente para o arquivo. Não nulo.</param>
    /// <param name="extensao">
    /// Extensão do arquivo original, com ponto inicial (ex.: .jpg). A comparação ignora maiúsculas.
    /// </param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Nome do arquivo gerado, a ser guardado no registro da foto.</returns>
    /// <exception cref="ValidacaoException">Quando a extensão não é suportada.</exception>
    public async Task<string> SalvarAsync(Stream conteudo, string extensao, CancellationToken ct)
    {
        var normalizada = extensao.ToLowerInvariant();
        if (!ExtensoesPermitidas.Contains(normalizada))
            throw new ValidacaoException("arquivo", "Formato de imagem não suportado.");

        Directory.CreateDirectory(_diretorio);
        var nome = $"{Guid.NewGuid():N}{normalizada}";
        await using var destino = new FileStream(Path.Combine(_diretorio, nome), FileMode.CreateNew, FileAccess.Write);
        await conteudo.CopyToAsync(destino, ct);
        return nome;
    }

    /// <summary>Abre para leitura o arquivo com o nome informado.</summary>
    /// <param name="nomeArquivo">Nome gerado por SalvarAsync. Nomes em outro formato são recusados.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Fluxo de leitura, que o chamador deve descartar; null se o arquivo não existir.</returns>
    /// <exception cref="ValidacaoException">Quando o nome não segue o formato gerado pelo servidor.</exception>
    public Task<Stream?> AbrirAsync(string nomeArquivo, CancellationToken ct)
    {
        var caminho = Caminho(nomeArquivo);
        return Task.FromResult<Stream?>(File.Exists(caminho) ? File.OpenRead(caminho) : null);
    }

    /// <summary>Remove o arquivo, se existir. Não é erro se o arquivo já tiver sido removido.</summary>
    /// <param name="nomeArquivo">Nome gerado por SalvarAsync.</param>
    /// <param name="ct">Token de cancelamento da operação. Não é usado pela remoção síncrona.</param>
    /// <exception cref="ValidacaoException">Quando o nome não segue o formato gerado pelo servidor.</exception>
    public Task RemoverAsync(string nomeArquivo, CancellationToken ct)
    {
        var caminho = Caminho(nomeArquivo);
        if (File.Exists(caminho))
            File.Delete(caminho);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Resolve o caminho completo de um nome de arquivo gerado pelo servidor. Só aceita o formato de SalvarAsync, o
    /// que impede path traversal.
    /// </summary>
    /// <param name="nomeArquivo">Nome informado pelo chamador. Não nulo.</param>
    /// <returns>Caminho completo dentro do diretório de armazenamento.</returns>
    /// <exception cref="ValidacaoException">Quando o nome não segue o formato gerado pelo servidor.</exception>
    private string Caminho(string nomeArquivo) =>
        NomeGerado().IsMatch(nomeArquivo)
            ? Path.Combine(_diretorio, nomeArquivo)
            : throw new ValidacaoException("arquivo", "Nome de arquivo inválido.");

    /// <summary>
    /// Expressão regular que reconhece nomes gerados: 32 dígitos hexadecimais minúsculos, ponto e extensão
    /// permitida.
    /// </summary>
    /// <returns>Regex que valida o formato do nome, compilada em tempo de build pelo gerador de código.</returns>
    [GeneratedRegex(@"\A[0-9a-f]{32}\.(jpg|jpeg|png|webp)\z")]
    private static partial Regex NomeGerado();
}
