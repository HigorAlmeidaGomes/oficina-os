namespace Oficina.Domain.Exceptions;

/// <summary>Conflito com dados existentes ou alteração concorrente.</summary>
/// <param name="mensagem">Mensagem descritiva do conflito, que pode ser exibida ao usuário.</param>
public sealed class ConflitoException(string mensagem) : DomainException(mensagem);
