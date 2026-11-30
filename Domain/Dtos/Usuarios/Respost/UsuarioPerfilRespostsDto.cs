using Domain.Enum;

namespace Domain.Dtos.Usuarios.Respost;

public record FotoBinariaUsuarioRespostDto
{
    public required int IdUsuario { get; init; }
    public required byte[] Dados { get; init; }
    public required string ContentType { get; init; }
    public DateTime DataAtualizacao { get; init; }
}

public record UsuarioConexaoRespostDto
{
    public required int IdUsuario { get; init; }
    public string CodigoPublico { get; init; } = string.Empty;
    public required string Nome { get; init; }
    public string? FotoPerfil { get; init; }
}

public record PerfilProprioRespostDto
{
    public required int IdUsuario { get; init; }
    public string CodigoPublico { get; init; } = string.Empty;
    public required string Nome { get; init; }
    public required string Email { get; init; }
    public TipoPerfilUsuario TipoPerfil { get; init; }
    public string? FotoPerfil { get; init; }
    public string? BiografiaGamer { get; init; }
    public int QuantidadeSeguidores { get; init; }
    public int QuantidadeSeguindo { get; init; }
}

public record PerfilPublicoBaseRespostDto
{
    public required int IdUsuario { get; init; }
    public string CodigoPublico { get; init; } = string.Empty;
    public required string Nome { get; init; }
    public string? FotoPerfil { get; init; }
    public string? BiografiaGamer { get; init; }
    public bool SeguindoAtualmente { get; init; }
    public TipoPerfilUsuario TipoPerfil { get; init; } = TipoPerfilUsuario.Regular;
    public required IReadOnlyList<UsuarioConexaoRespostDto> Seguidores { get; init; }
    public required IReadOnlyList<UsuarioConexaoRespostDto> Seguindo { get; init; }
}

public record ResultadoSeguirUsuarioRespostDto
{
    public required int IdAlvo { get; init; }
    public required bool Seguindo { get; init; }
    public required int QuantidadeSeguidores { get; init; }
    public bool NovaRelacaoCriada { get; init; }
}
