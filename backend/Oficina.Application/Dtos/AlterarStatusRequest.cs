using Oficina.Domain.Enums;

namespace Oficina.Application.Dtos;

/// <summary>Dados recebidos para mudar o status de uma ordem de serviço.</summary>
/// <param name="Status">Novo status desejado. Obrigatório; a transição é validada pelo domínio.</param>
public sealed record AlterarStatusRequest(StatusOS? Status);
