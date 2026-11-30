namespace Application.Dtos.Moderacao.Responses;

public record ComentarioSpoilerResponseDto
{
    public required int IdComentario { get; init; }
    public required int IdPost { get; init; }
    public required bool TemSpoiler { get; init; }
}

/// <summary>
/// Situação de um jogador vista por quem modera, com o que o moderador atual pode fazer com ele.
/// </summary>
public record SituacaoUsuarioModeracaoResponseDto
{
    public required int IdUsuario { get; init; }
    public required string Nome { get; init; }
    public required string TipoPerfil { get; init; }
    public DateTime? SuspensoAte { get; init; }
    public bool Suspenso { get; init; }
    public bool PodeSuspender { get; init; }
    public bool PodeBanir { get; init; }
    public bool PodeRebaixar { get; init; }
}

public record AcaoModeracaoResponseDto
{
    public required int Id { get; init; }
    public required string Tipo { get; init; }
    public required int IdModerador { get; init; }
    public required string NomeModerador { get; init; }
    public required string PerfilModerador { get; init; }
    public int? IdUsuarioAlvo { get; init; }
    public string? NomeUsuarioAlvo { get; init; }
    public string? CodigoUsuarioAlvo { get; init; }
    public int? IdPost { get; init; }
    public int? IdComentario { get; init; }
    public string? Motivo { get; init; }
    public required string Descricao { get; init; }
    public required DateTime DataCriacao { get; init; }
}

public record ModeradorResponseDto
{
    public required int Id { get; init; }
    public required string Nome { get; init; }
    public required string CodigoPublico { get; init; }
    public string? FotoPerfil { get; init; }
    public int TotalAcoes { get; init; }
}
