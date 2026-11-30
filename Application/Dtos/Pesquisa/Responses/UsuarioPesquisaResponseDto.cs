namespace Application.Dtos.Pesquisa.Responses;

public record UsuarioPesquisaResponseDto
{
    public required int IdUsuario { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public required string Nome { get; init; }
    public string? FotoPerfil { get; init; }
    public string? BiografiaGamer { get; init; }
    public int QuantidadeSeguidores { get; init; }
}
