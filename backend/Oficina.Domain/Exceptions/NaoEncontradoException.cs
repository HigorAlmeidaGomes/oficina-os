namespace Oficina.Domain.Exceptions;

/// <summary>Registro solicitado não existe ou não está disponível.</summary>
/// <param name="mensagem">Mensagem descritiva do registro não encontrado.</param>
public sealed class NaoEncontradoException(string mensagem) : DomainException(mensagem);
