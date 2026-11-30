using Domain.Enum;
using Domain.Model;
using Domain.ValueObject;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Persistence.Configuration;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.CodigoPublico)
            .IsRequired()
            .HasMaxLength(CodigoPublicoUsuario.Tamanho)
            .IsUnicode(false);

        builder.HasIndex(e => e.CodigoPublico)
            .IsUnique();

        builder.Property(e => e.Nome)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.Email)
            .IsRequired()
            .HasMaxLength(254);

        builder.HasIndex(e => e.Email)
            .IsUnique();

        builder.Property(e => e.Senha)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(e => e.TipoPerfil)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValue(TipoPerfilUsuario.Regular)
            .HasSentinel((TipoPerfilUsuario)0);

        builder.Property(e => e.ContaDeletada)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(e => e.SuspensoAte)
            .IsRequired(false);

        builder.Property(e => e.FotoPerfil)
            .IsRequired(false)
            .HasColumnType("nvarchar(max)");

        builder.Property(e => e.BiografiaGamer)
            .IsRequired(false)
            .HasMaxLength(500);

        builder.Property(e => e.QuantidadeSeguidores)
            .IsRequired()
            .HasDefaultValue(0);
    }
}
