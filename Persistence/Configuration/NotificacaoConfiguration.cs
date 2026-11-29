using Domain.Enum;
using Domain.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Configuration;

public class NotificacaoConfiguration : IEntityTypeConfiguration<Notificacao>
{
    public void Configure(EntityTypeBuilder<Notificacao> builder)
    {
        builder.ToTable("Notificacoes");

        builder.HasKey(e => e.IdNotificacao);

        builder.Property(e => e.Tipo)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50)
            .HasSentinel((TipoNotificacao)0);

        builder.Property(e => e.Titulo)
            .IsRequired()
            .HasMaxLength(140);

        builder.Property(e => e.Mensagem)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(e => e.LinkDestino)
            .IsRequired(false)
            .HasMaxLength(250);

        builder.Property(e => e.Lida)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(e => e.DataCriacao)
            .IsRequired();

        builder.HasOne(e => e.UsuarioDestino)
            .WithMany()
            .HasForeignKey(e => e.IdUsuarioDestino)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.UsuarioOrigem)
            .WithMany()
            .HasForeignKey(e => e.IdUsuarioOrigem)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.IdUsuarioDestino, e.Lida, e.DataCriacao });
    }
}
