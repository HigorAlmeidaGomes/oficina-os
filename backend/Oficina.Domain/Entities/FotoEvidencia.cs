using Oficina.Domain.Enums;
using Oficina.Domain.Helpers;

namespace Oficina.Domain.Entities;

/// <summary>
/// Foto de evidência anexada a uma ordem de serviço, associada a uma etapa do atendimento.
/// </summary>
public class FotoEvidencia
{
    /// <summary>Construtor sem parâmetros usado pelo EF Core para materializar a entidade.</summary>
    private FotoEvidencia() { }

    /// <summary>
    /// Cria o registro de uma foto de evidência validando a referência à OS, a URL e a etapa.
    /// </summary>
    /// <param name="ordemServicoId">Id da OS à qual a foto pertence. Não pode ser vazio.</param>
    /// <param name="urlArquivo">Caminho ou URL do arquivo armazenado. Obrigatório, até 500 caracteres.</param>
    /// <param name="etapa">Etapa do atendimento em que a foto foi tirada.</param>
    /// <param name="legenda">Legenda opcional, até 200 caracteres; nulo ou vazio vira nulo.</param>
    /// <exception cref="Oficina.Domain.Exceptions.ValidacaoException">
    /// Lançada quando algum campo obrigatório é inválido ou excede o tamanho máximo.
    /// </exception>
    public FotoEvidencia(Guid ordemServicoId, string? urlArquivo, EtapaFoto etapa, string? legenda = null)
    {
        OrdemServicoId = ValidacaoHelper.Identificador(ordemServicoId, "ordemServicoId");
        UrlArquivo = ValidacaoHelper.Texto(urlArquivo, "urlArquivo", 500);
        Etapa = ValidacaoHelper.Enumerado(etapa, "etapa");
        Legenda = ValidacaoHelper.TextoOpcional(legenda, "legenda", 200);
    }

    /// <summary>Identificador único da foto (gerado na criação).</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Id da ordem de serviço à qual a foto pertence.</summary>
    public Guid OrdemServicoId { get; private set; }

    /// <summary>Caminho ou URL do arquivo da foto no armazenamento.</summary>
    public string UrlArquivo { get; private set; } = null!;

    /// <summary>Etapa do atendimento em que a foto foi registrada.</summary>
    public EtapaFoto Etapa { get; private set; }

    /// <summary>Legenda descritiva opcional; nulo quando não informada.</summary>
    public string? Legenda { get; private set; }
}
