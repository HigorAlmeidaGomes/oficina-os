namespace Oficina.Domain.Enums;

/// <summary>Estados do ciclo de vida de uma ordem de serviço. As transições válidas estão em
/// <c>OrdemServico</c>.</summary>
public enum StatusOS
{
    /// <summary>OS recém-criada, ainda sem diagnóstico.</summary>
    Aberta = 1,
    /// <summary>Veículo/equipamento em diagnóstico técnico.</summary>
    EmDiagnostico = 2,
    /// <summary>Orçamento enviado, aguardando a aprovação do cliente.</summary>
    AguardandoAprovacao = 3,
    /// <summary>Serviço aprovado e em execução (exige ao menos um item lançado).</summary>
    EmExecucao = 4,
    /// <summary>Serviço finalizado, aguardando a entrega ao cliente.</summary>
    Concluida = 5,
    /// <summary>Veículo/equipamento entregue ao cliente. Estado final.</summary>
    Entregue = 6,
    /// <summary>OS cancelada. Estado final.</summary>
    Cancelada = 7
}
