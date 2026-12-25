namespace Oficina.Domain.Ports;

/// <summary>Porta de hash de senhas (implementada pela infraestrutura, que escolhe o algoritmo).</summary>
public interface IHashSenha
{
    /// <summary>Gera o hash de uma senha em texto puro.</summary>
    /// <param name="senha">Senha em texto puro. Não pode ser nula.</param>
    /// <returns>Hash da senha, pronto para armazenamento.</returns>
    string Gerar(string senha);

    /// <summary>Confere se uma senha em texto puro corresponde ao hash armazenado.</summary>
    /// <param name="hash">Hash previamente gerado por <see cref="Gerar"/>.</param>
    /// <param name="senha">Senha informada pelo usuário.</param>
    /// <returns>Verdadeiro quando a senha corresponde ao hash; falso caso contrário.</returns>
    bool Verificar(string hash, string senha);
}
