namespace Oficina.Domain.Enums;

/// <summary>Momento do atendimento em que uma foto de evidência foi registrada.</summary>
public enum EtapaFoto
{
    /// <summary>Foto do veículo/equipamento na entrada da oficina.</summary>
    Entrada = 1,
    /// <summary>Foto registrada durante o diagnóstico técnico.</summary>
    Diagnostico = 2,
    /// <summary>Foto do serviço concluído, na saída.</summary>
    Saida = 3
}
