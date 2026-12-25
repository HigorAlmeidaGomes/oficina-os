namespace Oficina.Domain.Exceptions;

/// <summary>Usuário sem permissão para executar a operação solicitada.</summary>
/// <param name="mensagem">Mensagem descritiva da falta de permissão.</param>
public sealed class NaoAutorizadoException(string mensagem) : DomainException(mensagem);
