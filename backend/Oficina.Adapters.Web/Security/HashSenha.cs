using Microsoft.AspNetCore.Identity;
using Oficina.Domain.Ports;

namespace Oficina.Adapters.Web.Security;

/// <summary>Gera e confere hashes de senha com o PBKDF2 do ASP.NET Core Identity.</summary>
public sealed class HashSenha : IHashSenha
{
    /// <summary>Hasher PBKDF2 do ASP.NET Core Identity. Gera hashes com salt aleatório.</summary>
    private readonly PasswordHasher<object> _hasher = new();
    /// <summary>Objeto fixo usado como contexto do hasher. Não guarda dados do usuário.</summary>
    private static readonly object Alvo = new();

    /// <summary>Gera o hash da senha com PBKDF2 e salt aleatório.</summary>
    /// <param name="senha">Senha em texto claro. Não nula.</param>
    /// <returns>Hash no formato do ASP.NET Core Identity, que inclui salt e iterações.</returns>
    public string Gerar(string senha) => _hasher.HashPassword(Alvo, senha);

    /// <summary>
    /// Confere a senha informada com o hash gravado. Qualquer resultado que não seja falha é considerado válido,
    /// inclusive quando o hash precisa ser regerado.
    /// </summary>
    /// <param name="hash">Hash gravado do usuário. Não nulo.</param>
    /// <param name="senha">Senha informada no login. Não nula.</param>
    /// <returns>true se a senha confere; false caso contrário.</returns>
    public bool Verificar(string hash, string senha) =>
        _hasher.VerifyHashedPassword(Alvo, hash, senha) != PasswordVerificationResult.Failed;
}
