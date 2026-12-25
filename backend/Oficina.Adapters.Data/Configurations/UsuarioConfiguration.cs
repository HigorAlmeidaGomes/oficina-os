using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oficina.Domain.Entities;

namespace Oficina.Adapters.Data.Configurations;

/// <summary>Mapeia Usuario para a tabela usuarios.</summary>
internal sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    /// <summary>
    /// Define a tabela usuarios: Nome até 150, Login até 100 com índice único, SenhaHash até 500, Perfil como texto
    /// (máx. 20).
    /// </summary>
    /// <param name="b">Construtor de mapeamento do EF Core para a entidade. Não nulo.</param>
    public void Configure(EntityTypeBuilder<Usuario> b)
    {
        b.ToTable("usuarios");
        b.Property(u => u.Id).ValueGeneratedNever();
        b.Property(u => u.Nome).HasMaxLength(150);
        b.Property(u => u.Login).HasMaxLength(100);
        b.Property(u => u.SenhaHash).HasMaxLength(500);
        b.Property(u => u.Perfil).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(u => u.Login).IsUnique();
    }
}
