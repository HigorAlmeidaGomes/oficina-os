namespace Oficina.Domain.Exceptions;

/// <summary>Operação não permitida no estado atual.</summary>
/// <param name="mensagem">Mensagem descritiva da regra violada.</param>
public sealed class RegraDeNegocioException(string mensagem) : DomainException(mensagem);
