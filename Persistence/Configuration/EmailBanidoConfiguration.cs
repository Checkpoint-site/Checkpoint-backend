using Domain.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Configuration;

public class EmailBanidoConfiguration : IEntityTypeConfiguration<EmailBanido>
{
    public void Configure(EntityTypeBuilder<EmailBanido> builder)
    {
        builder.ToTable("EmailsBanidos");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Email)
            .IsRequired()
            .HasMaxLength(254);

        builder.HasIndex(e => e.Email)
            .IsUnique();

        builder.Property(e => e.Motivo)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(e => e.DataCriacao)
            .IsRequired();

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(e => e.IdAdmin)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
