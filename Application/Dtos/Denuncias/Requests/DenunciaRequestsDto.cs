namespace Application.Dtos.Denuncias.Requests;

public record CriarDenunciaRequestDto
{
    public required string TipoAlvo { get; init; }
    public required int IdAlvo { get; init; }
    public required string Categoria { get; init; }
    public required string Descricao { get; init; }
}

public record ResolverDenunciaRequestDto
{
    public string Acao { get; init; } = "ApenasResolver";
    public string? Observacao { get; init; }
}

public record DescartarDenunciaRequestDto
{
    public string? Observacao { get; init; }
}
