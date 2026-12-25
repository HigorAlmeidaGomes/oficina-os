using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oficina.Domain.Entities;

namespace Oficina.Adapters.Data.Configurations;

/// <summary>Mapeia ItemOS para a tabela itens_os.</summary>
internal sealed class ItemConfiguration : IEntityTypeConfiguration<ItemOS>
{
    /// <summary>
    /// Define a tabela itens_os: Tipo como texto (máx. 20), Descricao até 200, Quantidade com precisão (10,3),
    /// ValorUnitario com precisão (12,2). Subtotal é calculado e não é persistido.
    /// </summary>
    /// <param name="b">Construtor de mapeamento do EF Core para a entidade. Não nulo.</param>
    public void Configure(EntityTypeBuilder<ItemOS> b)
    {
        b.ToTable("itens_os");
        b.Property(i => i.Id).ValueGeneratedNever();
        b.Property(i => i.Tipo).HasConversion<string>().HasMaxLength(20);
        b.Property(i => i.Descricao).HasMaxLength(200);
        b.Property(i => i.Quantidade).HasPrecision(10, 3);
        b.Property(i => i.ValorUnitario).HasPrecision(12, 2);
        b.Ignore(i => i.Subtotal);
    }
}
