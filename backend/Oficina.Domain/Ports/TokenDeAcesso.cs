namespace Oficina.Domain.Ports;

/// <summary>Token de acesso emitido para um usuário autenticado.</summary>
/// <param name="Valor">Token de acesso (JWT ou equivalente) em texto.</param>
/// <param name="ExpiraEm">Instante em que o token de acesso expira.</param>
public sealed record TokenDeAcesso(string Valor, DateTimeOffset ExpiraEm);
