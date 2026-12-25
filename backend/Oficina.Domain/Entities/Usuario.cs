using Oficina.Domain.Enums;
using Oficina.Domain.Helpers;

namespace Oficina.Domain.Entities;

/// <summary>
/// Usuário do sistema (técnico ou atendente), autenticado por login e senha em forma de hash.
/// </summary>
public class Usuario
{
    /// <summary>Construtor sem parâmetros usado pelo EF Core para materializar a entidade.</summary>
    private Usuario() { }

    /// <summary>
    /// Cria um usuário validando nome, login, hash da senha e perfil. O login é normalizado.
    /// </summary>
    /// <param name="nome">Nome do usuário. Obrigatório, até 150 caracteres.</param>
    /// <param name="login">Login de acesso. Obrigatório, até 100 caracteres; é salvo em minúsculas e sem espaços
    /// nas extremidades.</param>
    /// <param name="senhaHash">Hash da senha, nunca a senha em texto puro. Obrigatório, até 500 caracteres.</param>
    /// <param name="perfil">Perfil de acesso do usuário.</param>
    /// <exception cref="Oficina.Domain.Exceptions.ValidacaoException">
    /// Lançada quando algum campo é inválido.
    /// </exception>
    public Usuario(string? nome, string? login, string? senhaHash, PerfilUsuario perfil)
    {
        Nome = ValidacaoHelper.Texto(nome, "nome", 150);
        Login = NormalizarLogin(ValidacaoHelper.Texto(login, "login", 100));
        SenhaHash = ValidacaoHelper.Texto(senhaHash, "senhaHash", 500);
        Perfil = ValidacaoHelper.Enumerado(perfil, "perfil");
    }

    /// <summary>Identificador único do usuário (gerado na criação).</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Nome do usuário.</summary>
    public string Nome { get; private set; } = null!;

    /// <summary>Login de acesso, já normalizado.</summary>
    public string Login { get; private set; } = null!;

    /// <summary>Hash da senha do usuário.</summary>
    public string SenhaHash { get; private set; } = null!;

    /// <summary>Perfil de acesso do usuário.</summary>
    public PerfilUsuario Perfil { get; private set; }

    /// <summary>
    /// Normaliza o login para comparação: remove espaços nas extremidades e converte para minúsculas.
    /// </summary>
    /// <param name="login">Login informado. Não pode ser nulo.</param>
    /// <returns>Login em minúsculas, sem espaços nas extremidades.</returns>
    public static string NormalizarLogin(string login) => login.Trim().ToLowerInvariant();

    /// <summary>
    /// Substitui o hash da senha após validação do novo valor.
    /// </summary>
    /// <param name="senhaHash">Novo hash da senha. Obrigatório, até 500 caracteres.</param>
    /// <exception cref="Oficina.Domain.Exceptions.ValidacaoException">
    /// Lançada quando o hash é vazio ou excede 500 caracteres.
    /// </exception>
    public void AtualizarSenhaHash(string senhaHash) => SenhaHash = ValidacaoHelper.Texto(senhaHash, "senhaHash", 500);
}
