using Microsoft.EntityFrameworkCore;
using ProdutosApi.Models;

namespace ProdutosApi.Data;

public class ProdutosContext(DbContextOptions<ProdutosContext> options) : DbContext(options)
{
    public DbSet<Produto> Produtos => Set<Produto>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Produto>(produto =>
        {
            produto.ToTable("Produtos", t => t.HasCheckConstraint("CK_Produtos_Saldo", "[Saldo] >= 0"));

            produto.Property(p => p.Codigo).HasMaxLength(50);
            produto.Property(p => p.Descricao).HasMaxLength(200);
            produto.Property(p => p.Ativo).HasDefaultValue(true);

            // Código único só entre produtos ativos: um código de produto excluído pode ser reutilizado.
            produto.HasIndex(p => p.Codigo).IsUnique().HasFilter("[Ativo] = 1");

            // Filtro global: toda consulta ignora produtos inativos automaticamente.
            produto.HasQueryFilter(p => p.Ativo);
        });
    }
}
