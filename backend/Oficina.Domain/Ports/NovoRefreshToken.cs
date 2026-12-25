namespace Oficina.Domain.Ports;

/// <summary>Refresh token recém-gerado.</summary>
/// <param name="Valor">Valor em texto puro, entregue ao cliente uma única vez.</param>
/// <param name="Hash">Hash do valor, o único formato que pode ser armazenado.</param>
/// <param name="ExpiraEm">Instante em que o token deixa de ser válido.</param>
public sealed record NovoRefreshToken(string Valor, string Hash, DateTimeOffset ExpiraEm);
