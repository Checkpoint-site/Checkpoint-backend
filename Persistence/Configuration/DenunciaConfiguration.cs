using Domain.Enum;
using Domain.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Configuration;

public class DenunciaConfiguration : IEntityTypeConfiguration<Denuncia>
{
    public void Configure(EntityTypeBuilder<Denuncia> builder)
    {
        builder.ToTable("Denuncias");

        builder.HasKey(e => e.IdDenuncia);

        builder
            .Property(e => e.TipoAlvo)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30)
            .HasSentinel((TipoAlvoDenuncia)0);

        builder
            .Property(e => e.Categoria)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(40)
            .HasSentinel((CategoriaDenuncia)0);

        builder.Property(e => e.Descricao).IsRequired().HasMaxLength(500);

        builder
            .Property(e => e.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30)
            .HasDefaultValue(StatusDenuncia.Pendente)
            .HasSentinel((StatusDenuncia)0);

        builder.Property(e => e.ObservacaoResolucao).IsRequired(false).HasMaxLength(500);

        builder.Property(e => e.DataCriacao).IsRequired();

        builder
            .HasOne(e => e.UsuarioDenunciante)
            .WithMany()
            .HasForeignKey(e => e.IdUsuarioDenunciante)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(e => e.Post)
            .WithMany()
            .HasForeignKey(e => e.IdPost)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(e => e.Comentario)
            .WithMany()
            .HasForeignKey(e => e.IdComentario)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(e => e.UsuarioAlvo)
            .WithMany()
            .HasForeignKey(e => e.IdUsuarioAlvo)
            .OnDelete(DeleteBehavior.Restrict);

        builder
            .HasOne(e => e.Avaliador)
            .WithMany()
            .HasForeignKey(e => e.IdAvaliador)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.Status, e.DataCriacao });
        builder.HasIndex(e => new
        {
            e.IdUsuarioDenunciante,
            e.TipoAlvo,
            e.Status,
        });
    }
}
