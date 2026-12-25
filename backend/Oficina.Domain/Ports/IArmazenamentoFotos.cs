namespace Oficina.Domain.Ports;

/// <summary>Porta de armazenamento dos arquivos de fotos de evidência (implementada pelo adaptador de
/// storage).</summary>
public interface IArmazenamentoFotos
{
    /// <summary>Salva o conteúdo com nome gerado e retorna esse nome.</summary>
    /// <param name="conteudo">Fluxo com o conteúdo binário da foto. Não pode ser nulo.</param>
    /// <param name="extensao">Extensão do arquivo, ex.: <c>.jpg</c>.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Nome do arquivo gerado pelo armazenamento, usado depois em <see cref="AbrirAsync"/> e
    /// <see cref="RemoverAsync"/>.</returns>
    Task<string> SalvarAsync(Stream conteudo, string extensao, CancellationToken ct);

    /// <summary>Abre para leitura o arquivo armazenado com o nome informado.</summary>
    /// <param name="nomeArquivo">Nome do arquivo retornado por <see cref="SalvarAsync"/>.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Fluxo de leitura do arquivo, ou nulo quando o arquivo não existe.</returns>
    Task<Stream?> AbrirAsync(string nomeArquivo, CancellationToken ct);

    /// <summary>Remove o arquivo armazenado com o nome informado.</summary>
    /// <param name="nomeArquivo">Nome do arquivo a ser removido.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Tarefa concluída quando a remoção termina.</returns>
    Task RemoverAsync(string nomeArquivo, CancellationToken ct);
}
