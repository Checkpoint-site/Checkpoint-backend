namespace Domain.Dtos.Recomendacao.Respost;

public record UsuarioResumoRecomendacaoRespostDto
{
    public required int IdUsuario { get; init; }
    public string CodigoPublico { get; init; } = string.Empty;
    public required string Nome { get; init; }
    public string? FotoPerfil { get; init; }
}
