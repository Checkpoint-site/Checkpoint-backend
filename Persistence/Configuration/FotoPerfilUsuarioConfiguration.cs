using Domain.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Configuration;

public class FotoPerfilUsuarioConfiguration : IEntityTypeConfiguration<FotoPerfilUsuario>
{
    public void Configure(EntityTypeBuilder<FotoPerfilUsuario> builder)
    {
        builder.ToTable("FotosPerfilUsuarios");

        builder.HasKey(e => e.IdUsuario);

        builder.Property(e => e.Dados)
            .IsRequired()
            .HasColumnType("varbinary(max)");

        builder.Property(e => e.ContentType)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(e => e.TamanhoBytes)
            .IsRequired();

        builder.Property(e => e.DataAtualizacao)
            .IsRequired();

        builder.HasOne<Usuario>()
            .WithOne()
            .HasForeignKey<FotoPerfilUsuario>(e => e.IdUsuario)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
