using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oficina.Domain.Entities;

namespace Oficina.Adapters.Data.Configurations;

/// <summary>Mapeia FotoEvidencia para a tabela fotos_evidencia.</summary>
internal sealed class FotoConfiguration : IEntityTypeConfiguration<FotoEvidencia>
{
    /// <summary>
    /// Define a tabela fotos_evidencia: UrlArquivo até 500, Legenda até 200, Etapa gravada como texto (máx. 20).
    /// </summary>
    /// <param name="b">Construtor de mapeamento do EF Core para a entidade. Não nulo.</param>
    public void Configure(EntityTypeBuilder<FotoEvidencia> b)
    {
        b.ToTable("fotos_evidencia");
        b.Property(f => f.Id).ValueGeneratedNever();
        b.Property(f => f.UrlArquivo).HasMaxLength(500);
        b.Property(f => f.Etapa).HasConversion<string>().HasMaxLength(20);
        b.Property(f => f.Legenda).HasMaxLength(200);
    }
}
