using Microsoft.EntityFrameworkCore;
using NotasApi.Models;

namespace NotasApi.Data;

public class NotasContext(DbContextOptions<NotasContext> options) : DbContext(options)
{
    public const string SequenciaNumeroNota = "SeqNumeroNota";

    public DbSet<NotaFiscal> NotasFiscais => Set<NotaFiscal>();
    public DbSet<ItemNota> NotasProdutos => Set<ItemNota>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasSequence<int>(SequenciaNumeroNota).StartsAt(1).IncrementsBy(1);

        modelBuilder.Entity<NotaFiscal>(nota =>
        {
            nota.ToTable("NotasFiscais");

            nota.Property(n => n.NumSequencial)
                .HasDefaultValueSql($"NEXT VALUE FOR {SequenciaNumeroNota}");
            nota.HasIndex(n => n.NumSequencial).IsUnique();

            // Enum gravado como texto ("Aberta"/"Fechada"), legível direto no banco.
            nota.Property(n => n.Status).HasConversion<string>().HasMaxLength(20);

            nota.HasMany(n => n.Itens)
                .WithOne(i => i.Nota)
                .HasForeignKey(i => i.NotaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ItemNota>(item =>
        {
            item.ToTable("NotasProdutos");
            item.Property(i => i.ProdutoCodigo).HasMaxLength(50);
            item.Property(i => i.ProdutoDescricao).HasMaxLength(200);
        });
    }
}
