using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oficina.Domain.Entities;

namespace Oficina.Adapters.Data.Configurations;

/// <summary>Mapeia OrdemServico para a tabela ordens_servico.</summary>
internal sealed class OrdemServicoConfiguration : IEntityTypeConfiguration<OrdemServico>
{
    /// <summary>
    /// Define a tabela ordens_servico: NumeroSequencial como identidade gerada sempre e único; Status como texto
    /// (máx. 30); RelatoCliente até 2000 e DiagnosticoTecnico até 4000; Versao como rowversion para controle de
    /// concorrência; ValorTotal e ProximosStatus não persistidos. Cliente e Veiculo usam RESTRICT; itens, checklist
    /// e fotos usam CASCADE.
    /// </summary>
    /// <param name="b">Construtor de mapeamento do EF Core para a entidade. Não nulo.</param>
    public void Configure(EntityTypeBuilder<OrdemServico> b)
    {
        b.ToTable("ordens_servico");
        b.Property(o => o.Id).ValueGeneratedNever();
        b.Property(o => o.NumeroSequencial).UseIdentityAlwaysColumn();
        b.HasIndex(o => o.NumeroSequencial).IsUnique();
        b.Property(o => o.Status).HasConversion<string>().HasMaxLength(30);
        b.Property(o => o.RelatoCliente).HasMaxLength(2000);
        b.Property(o => o.DiagnosticoTecnico).HasMaxLength(4000);
        b.Property<uint>("Versao").IsRowVersion();
        b.HasIndex(o => new { o.Status, o.NumeroSequencial });
        b.Ignore(o => o.ValorTotal);
        b.Ignore(o => o.ProximosStatus);

        b.HasOne(o => o.Cliente).WithMany().HasForeignKey(o => o.ClienteId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(o => o.Veiculo).WithMany().HasForeignKey(o => o.VeiculoId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(o => o.Itens).WithOne().HasForeignKey(i => i.OrdemServicoId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(o => o.Checklist).WithOne().HasForeignKey(i => i.OrdemServicoId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(o => o.Fotos).WithOne().HasForeignKey(i => i.OrdemServicoId).OnDelete(DeleteBehavior.Cascade);
    }
}
