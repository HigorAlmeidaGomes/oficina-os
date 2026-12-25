namespace Oficina.Application.Dtos;

/// <summary>Dados recebidos para criar ou atualizar um cliente.</summary>
/// <param name="Nome">Nome do cliente. Obrigatório, até 150 caracteres.</param>
/// <param name="Telefone">Telefone com 8 a 15 dígitos; caracteres de formatação são aceitos.</param>
/// <param name="Documento">CPF ou CNPJ válido, com ou sem máscara.</param>
public sealed record ClienteRequest(string? Nome, string? Telefone, string? Documento);
