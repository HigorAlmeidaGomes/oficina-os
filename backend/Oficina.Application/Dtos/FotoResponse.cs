using Oficina.Domain.Enums;

namespace Oficina.Application.Dtos;

/// <summary>Representação de uma foto de evidência para a API.</summary>
/// <param name="Id">Identificador da foto.</param>
/// <param name="UrlArquivo">Caminho ou URL do arquivo da foto.</param>
/// <param name="Etapa">Etapa do atendimento em que a foto foi registrada.</param>
/// <param name="Legenda">Legenda opcional; nulo quando não informada.</param>
public sealed record FotoResponse(Guid Id, string UrlArquivo, EtapaFoto Etapa, string? Legenda);
