namespace Oficina.Application.Dtos;

/// <summary>Dados recebidos para abrir uma nova ordem de serviço.</summary>
/// <param name="ClienteId">Id do cliente solicitante. Obrigatório (não pode ser nulo nem vazio).</param>
/// <param name="VeiculoId">Id do veículo/equipamento a ser atendido. Obrigatório; deve pertencer ao cliente.</param>
/// <param name="RelatoCliente">Relato do cliente sobre o problema. Obrigatório, até 2000 caracteres.</param>
/// <param name="PrevisaoEntrega">Previsão de entrega opcional; nulo quando não definida.</param>
public sealed record AbrirOrdemRequest(Guid? ClienteId, Guid? VeiculoId, string? RelatoCliente,
    DateTimeOffset? PrevisaoEntrega);
