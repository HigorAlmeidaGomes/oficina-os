namespace Oficina.Application.Dtos;

/// <summary>Dados recebidos para atualizar relato, diagnóstico e previsão de entrega de uma ordem de serviço.</summary>
/// <param name="RelatoCliente">Novo relato do cliente. Obrigatório, até 2000 caracteres.</param>
/// <param name="DiagnosticoTecnico">Diagnóstico técnico opcional, até 4000 caracteres; nulo ou vazio limpa o
/// campo.</param>
/// <param name="PrevisaoEntrega">Nova previsão de entrega; nulo para remover.</param>
public sealed record AtualizarOrdemRequest(string? RelatoCliente, string? DiagnosticoTecnico,
    DateTimeOffset? PrevisaoEntrega);
