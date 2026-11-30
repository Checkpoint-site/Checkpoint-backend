namespace Domain.Dtos.Pesquisa.Respost;

public record UsuarioPesquisaRespostDto
{
    public required int IdUsuario { get; init; }
    public string CodigoPublico { get; init; } = string.Empty;
    public required string Nome { get; init; }
    public string? FotoPerfil { get; init; }
    public string? BiografiaGamer { get; init; }
    public int QuantidadeSeguidores { get; init; }
}
