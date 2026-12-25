namespace Oficina.Domain.Exceptions;

/// <summary>Dado de entrada inválido.</summary>
/// <param name="campo">Nome do campo que falhou na validação.</param>
/// <param name="mensagem">Mensagem descritiva da validação.</param>
public sealed class ValidacaoException(string campo, string mensagem) : DomainException(mensagem)
{
    /// <summary>Nome do campo que falhou na validação.</summary>
    public string Campo { get; } = campo;
}
