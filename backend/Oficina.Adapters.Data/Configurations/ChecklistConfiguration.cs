using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oficina.Domain.Entities;

namespace Oficina.Adapters.Data.Configurations;

/// <summary>Mapeia ChecklistItem para a tabela checklist_itens.</summary>
internal sealed class ChecklistConfiguration : IEntityTypeConfiguration<ChecklistItem>
{
    /// <summary>
    /// Define a tabela checklist_itens, Categoria até 80, Descricao até 200, Observacao até 1000 caracteres, Status
    /// gravado como texto (máx. 20).
    /// </summary>
    /// <param name="b">Construtor de mapeamento do EF Core para a entidade. Não nulo.</param>
    public void Configure(EntityTypeBuilder<ChecklistItem> b)
    {
        b.ToTable("checklist_itens");
        b.Property(i => i.Id).ValueGeneratedNever();
        b.Property(i => i.Categoria).HasMaxLength(80);
        b.Property(i => i.Descricao).HasMaxLength(200);
        b.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(i => i.Observacao).HasMaxLength(1000);
    }
}
