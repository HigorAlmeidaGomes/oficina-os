using Oficina.Domain.Entities;

namespace Oficina.Domain.Ports;

/// <summary>Porta de persistência dos usuários.</summary>
public interface IUsuarioRepository
{
    /// <summary>Obtém um usuário pelo identificador.</summary>
    /// <param name="id">Identificador do usuário.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O usuário encontrado, ou nulo quando não existe.</returns>
    Task<Usuario?> ObterAsync(Guid id, CancellationToken ct);

    /// <summary>Obtém um usuário pelo login.</summary>
    /// <param name="login">Login já normalizado (minúsculas, sem espaços nas extremidades).</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O usuário encontrado, ou nulo quando o login não existe.</returns>
    Task<Usuario?> ObterPorLoginAsync(string login, CancellationToken ct);

    /// <summary>Registra um usuário novo para ser gravado no próximo salvamento.</summary>
    /// <param name="usuario">Usuário a ser incluído. Não pode ser nulo.</param>
    void Adicionar(Usuario usuario);
}
