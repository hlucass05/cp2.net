using Microsoft.EntityFrameworkCore;
using ProjetoBanco.Api.Models;

namespace ProjetoBanco.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<PessoaFisica> PessoasFisicas => Set<PessoaFisica>();
    public DbSet<PessoaJuridica> PessoasJuridicas => Set<PessoaJuridica>();
    public DbSet<Agencia> Agencias => Set<Agencia>();
    public DbSet<Contratacao> Contratacoes => Set<Contratacao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Cliente>()
            .ToTable("CLIENTES")
            .HasDiscriminator<string>("TIPO_CLIENTE")
            .HasValue<PessoaFisica>("PF")
            .HasValue<PessoaJuridica>("PJ");

        modelBuilder.Entity<Cliente>()
            .HasOne(c => c.Agencia)
            .WithMany(a => a.Clientes)
            .HasForeignKey(c => c.AgenciaId);

        modelBuilder.Entity<Agencia>().ToTable("AGENCIAS");
        modelBuilder.Entity<Contratacao>().ToTable("CONTRATACOES");

        modelBuilder.Entity<PessoaFisica>()
            .HasIndex(p => p.Cpf)
            .IsUnique();

        modelBuilder.Entity<PessoaJuridica>()
            .HasIndex(p => p.Cnpj)
            .IsUnique();

        modelBuilder.Entity<Agencia>()
            .HasIndex(a => a.Codigo)
            .IsUnique();

        modelBuilder.Entity<Contratacao>()
            .Property(c => c.ValorSolicitado)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Contratacao>()
            .Property(c => c.RendaMensal)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Contratacao>()
            .Property(c => c.ScoreCalculado)
            .HasPrecision(10, 2);

        modelBuilder.Entity<Contratacao>()
            .Property(c => c.TaxaJurosAplicada)
            .HasPrecision(10, 4);

        modelBuilder.Entity<Contratacao>()
            .Property(c => c.Status)
            .HasConversion<string>()
            .HasMaxLength(20);
    }
}