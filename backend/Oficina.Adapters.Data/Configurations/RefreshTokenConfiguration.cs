using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oficina.Domain.Entities;

namespace Oficina.Adapters.Data.Configurations;

/// <summary>Mapeia RefreshToken para a tabela refresh_tokens.</summary>
internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    /// <summary>
    /// Define a tabela refresh_tokens: TokenHash até 128 com índice único, índice em FamiliaId, Revogado não
    /// persistido (derivado de RevogadoEm) e FK para o usuário com CASCADE.
    /// </summary>
    /// <param name="b">Construtor de mapeamento do EF Core para a entidade. Não nulo.</param>
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.ToTable("refresh_tokens");
        b.Property(t => t.Id).ValueGeneratedNever();
        b.Property(t => t.TokenHash).HasMaxLength(128);
        b.HasIndex(t => t.TokenHash).IsUnique();
        b.HasIndex(t => t.FamiliaId);
        b.Ignore(t => t.Revogado);
        b.HasOne<Usuario>().WithMany().HasForeignKey(t => t.UsuarioId).OnDelete(DeleteBehavior.Cascade);
    }
}
