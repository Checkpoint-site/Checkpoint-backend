using Domain.Enum;

namespace Domain.Dtos.Moderacao.Respost;

public record AcaoModeracaoRespostDto
{
    public required int Id { get; init; }
    public required TipoAcaoModeracao Tipo { get; init; }
    public required int IdModerador { get; init; }
    public required string NomeModerador { get; init; }
    public TipoPerfilUsuario PerfilModerador { get; init; }
    public int? IdUsuarioAlvo { get; init; }
    public string? NomeUsuarioAlvo { get; init; }
    public string? CodigoUsuarioAlvo { get; init; }
    public int? IdPost { get; init; }
    public int? IdComentario { get; init; }
    public string? Motivo { get; init; }
    public required string Descricao { get; init; }
    public required DateTime DataCriacao { get; init; }
}

public record ModeradorRespostDto
{
    public required int Id { get; init; }
    public required string Nome { get; init; }
    public required string CodigoPublico { get; init; }
    public string? FotoPerfil { get; init; }
    public int TotalAcoes { get; init; }
}
