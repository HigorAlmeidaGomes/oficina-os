namespace Oficina.Domain.Enums;

/// <summary>Resultado de um item do checklist de entrada ou de saída do veículo/equipamento.</summary>
public enum StatusChecklist
{
    /// <summary>Item verificado e em condições normais.</summary>
    OK = 1,
    /// <summary>Item exige atenção, mas não impede o serviço.</summary>
    Atencao = 2,
    /// <summary>Item em estado crítico.</summary>
    Critico = 3,
    /// <summary>Item não aplicável ao veículo/equipamento.</summary>
    NA = 4
}
