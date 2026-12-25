using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oficina.Domain.Entities;

namespace Oficina.Adapters.Data.Configurations;

/// <summary>Mapeia VeiculoEquipamento para a tabela veiculos.</summary>
internal sealed class VeiculoConfiguration : IEntityTypeConfiguration<VeiculoEquipamento>
{
    /// <summary>
    /// Define a tabela veiculos: Modelo e Marca até 100, PlacaOuSerie até 50 com índice único, FK para o cliente
    /// com RESTRICT.
    /// </summary>
    /// <param name="b">Construtor de mapeamento do EF Core para a entidade. Não nulo.</param>
    public void Configure(EntityTypeBuilder<VeiculoEquipamento> b)
    {
        b.ToTable("veiculos");
        b.Property(v => v.Id).ValueGeneratedNever();
        b.Property(v => v.Modelo).HasMaxLength(100);
        b.Property(v => v.Marca).HasMaxLength(100);
        b.Property(v => v.PlacaOuSerie).HasMaxLength(50);
        b.HasIndex(v => v.PlacaOuSerie).IsUnique();
        b.HasOne<Cliente>().WithMany().HasForeignKey(v => v.ClienteId).OnDelete(DeleteBehavior.Restrict);
    }
}
