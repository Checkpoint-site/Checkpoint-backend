using Domain.Enum;
using Domain.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Configuration;

public class AcaoModeracaoConfiguration : IEntityTypeConfiguration<AcaoModeracao>
{
    public void Configure(EntityTypeBuilder<AcaoModeracao> builder)
    {
        builder.ToTable("AcoesModeracao");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Tipo)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(40)
            .HasSentinel((TipoAcaoModeracao)0);

        builder.Property(e => e.Motivo)
            .IsRequired(false)
            .HasMaxLength(500);

        builder.Property(e => e.Descricao)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(e => e.DataCriacao)
            .IsRequired();

        builder.HasIndex(e => e.DataCriacao);

        builder.HasOne(e => e.Moderador)
            .WithMany()
            .HasForeignKey(e => e.IdModerador)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.UsuarioAlvo)
            .WithMany()
            .HasForeignKey(e => e.IdUsuarioAlvo)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
