using Microsoft.EntityFrameworkCore;
using Oficina.Domain.Entities;

namespace Oficina.Adapters.Data;

/// <summary>
/// Contexto EF Core do sistema. Expõe os conjuntos de entidades e aplica automaticamente todas as configurações
/// IEntityTypeConfiguration do assembly.
/// </summary>
/// <param name="options">Opções do contexto (provedor PostgreSQL e demais configurações). Não nulo.</param>
public class OficinaDbContext(DbContextOptions<OficinaDbContext> options) : DbContext(options)
{
    /// <summary>Conjunto de clientes.</summary>
    public DbSet<Cliente> Clientes => Set<Cliente>();
    /// <summary>Conjunto de veículos e equipamentos.</summary>
    public DbSet<VeiculoEquipamento> Veiculos => Set<VeiculoEquipamento>();
    /// <summary>Conjunto de ordens de serviço.</summary>
    public DbSet<OrdemServico> Ordens => Set<OrdemServico>();
    /// <summary>Conjunto de usuários do sistema.</summary>
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    /// <summary>Conjunto de refresh tokens emitidos.</summary>
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <summary>
    /// Aplica ao modelo todas as configurações IEntityTypeConfiguration do assembly da camada de dados.
    /// </summary>
    /// <param name="modelBuilder">Construtor do modelo do EF Core. Não nulo.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OficinaDbContext).Assembly);
}
