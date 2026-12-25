namespace Oficina.Domain.Exceptions;

/// <summary>Base das exceções de domínio. As mensagens podem ser exibidas ao usuário.</summary>
/// <param name="mensagem">Mensagem descritiva do erro de domínio.</param>
public abstract class DomainException(string mensagem) : Exception(mensagem);
