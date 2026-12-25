using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oficina.Domain.Entities;
using Oficina.Domain.ValueObjects;

namespace Oficina.Adapters.Data.Configurations;

/// <summary>Mapeia Cliente para a tabela clientes.</summary>
internal sealed class ClienteConfiguration : IEntityTypeConfiguration<Cliente>
{
    /// <summary>
    /// Define a tabela clientes: Nome até 150, Telefone até 15, Documento gravado como texto (máx. 14) com
    /// conversão de ida e volta, índice único em Documento e índice em Nome.
    /// </summary>
    /// <param name="b">Construtor de mapeamento do EF Core para a entidade. Não nulo.</param>
    public void Configure(EntityTypeBuilder<Cliente> b)
    {
        b.ToTable("clientes");
        b.Property(c => c.Id).ValueGeneratedNever();
        b.Property(c => c.Nome).HasMaxLength(150);
        b.Property(c => c.Telefone).HasMaxLength(15);
        b.Property(c => c.Documento)
            .HasConversion(d => d.Numero, n => Documento.DoArmazenamento(n))
            .HasMaxLength(14);
        b.HasIndex(c => c.Documento).IsUnique();
        b.HasIndex(c => c.Nome);
    }
}
