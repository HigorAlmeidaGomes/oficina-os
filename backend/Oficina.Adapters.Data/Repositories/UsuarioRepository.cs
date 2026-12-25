using Microsoft.EntityFrameworkCore;
using Oficina.Domain.Entities;
using Oficina.Domain.Ports;

namespace Oficina.Adapters.Data.Repositories;

/// <summary>Repositório EF Core de Usuario: consultas por id e por login e inclusão.</summary>
/// <param name="db">Contexto EF Core usado para as consultas e alterações. Não nulo.</param>
public sealed class UsuarioRepository(OficinaDbContext db) : IUsuarioRepository
{
    /// <summary>Busca um usuário pelo identificador.</summary>
    /// <param name="id">Identificador do usuário.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Usuário encontrado ou null se não existir.</returns>
    public Task<Usuario?> ObterAsync(Guid id, CancellationToken ct) => db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct);

    /// <summary>Busca um usuário pelo login, com comparação exata.</summary>
    /// <param name="login">Login já normalizado (minúsculas, sem espaços nas extremidades). Não nulo.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Usuário encontrado ou null se não existir.</returns>
    public Task<Usuario?> ObterPorLoginAsync(string login, CancellationToken ct) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.Login == login, ct);

    /// <summary>Registra um novo usuário no contexto; a gravação ocorre ao salvar a unidade de trabalho.</summary>
    /// <param name="usuario">Usuário a incluir. Não nulo.</param>
    public void Adicionar(Usuario usuario) => db.Usuarios.Add(usuario);
}
