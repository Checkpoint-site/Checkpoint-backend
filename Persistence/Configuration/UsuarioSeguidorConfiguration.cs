using Domain.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Configuration;

public class UsuarioSeguidorConfiguration : IEntityTypeConfiguration<UsuarioSeguidor>
{
    public void Configure(EntityTypeBuilder<UsuarioSeguidor> builder)
    {
        builder.ToTable("UsuariosSeguidores");

        builder.HasKey(e => new { e.IdSeguidor, e.IdSeguido });

        builder.Property(e => e.DataCriacao)
            .IsRequired();

        builder.HasIndex(e => e.IdSeguido)
            .HasDatabaseName("IX_UsuariosSeguidores_IdSeguido");

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(e => e.IdSeguidor)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(e => e.IdSeguido)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
