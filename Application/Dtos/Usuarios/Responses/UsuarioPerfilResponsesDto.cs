using Application.Dtos.Diario.Responses;
using Application.Dtos.Posts.Responses;

namespace Application.Dtos.Usuarios.Responses;

public record UsuarioResumoConexaoResponseDto
{
    public required int Id { get; init; }
    public required string Nome { get; init; }
    public required string Handle { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string? FotoPerfil { get; init; }
}

public record MeuPerfilResponseDto
{
    public required int Id { get; init; }
    public required string Nome { get; init; }
    public required string Handle { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public required string Email { get; init; }
    public string? FotoPerfil { get; init; }
    public string BiografiaGamer { get; init; } = string.Empty;
    public int QuantidadeSeguidores { get; init; }
    public int QuantidadeSeguindo { get; init; }
    public string? TokenAtualizado { get; init; }
}

public record AtualizarFotoPerfilResponseDto
{
    public required string FotoPerfil { get; init; }
}

public record ResultadoSeguirUsuarioResponseDto
{
    public required int IdAlvo { get; init; }
    public required bool Seguindo { get; init; }
    public required int QuantidadeSeguidores { get; init; }
}

public record JogoFavoritoPublicoResponseDto
{
    public required int IdJogo { get; init; }
    public required int SteamAppId { get; init; }
    public required string Nome { get; init; }
    public required string ImagemCapaUrl { get; init; }
    public string? GeneroPrincipal { get; init; }
    public int? AnoLancamento { get; init; }
    public int? NotaMetacritic { get; init; }
    public bool Favorito { get; init; } = true;
}

public record PerfilPublicoUsuarioResponseDto
{
    public required int Id { get; init; }
    public required string Nome { get; init; }
    public required string Handle { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string? FotoPerfil { get; init; }
    public string BiografiaGamer { get; init; } = string.Empty;
    public bool SeguindoAtualmente { get; init; }
    public string TipoPerfil { get; init; } = "Regular";
    public int QuantidadeSeguidores { get; init; }
    public int QuantidadeSeguindo { get; init; }
    public required IReadOnlyList<UsuarioResumoConexaoResponseDto> Seguidores { get; init; }
    public required IReadOnlyList<UsuarioResumoConexaoResponseDto> Seguindo { get; init; }
    public int TotalJogos { get; init; }
    public int JogosFinalizadosAno { get; init; }
    public int TotalAvaliacoes { get; init; }
    public int TotalReviews { get; init; }
    public int TotalPretendeJogar { get; init; }
    public double MediaFogueirasUsuario { get; init; }
    public required IReadOnlyDictionary<int, int> DistribuicaoNotas { get; init; }
    public required IReadOnlyList<JogoFavoritoPublicoResponseDto> Favoritos { get; init; }
    public required IReadOnlyList<RegistroJogoUsuarioResponseDto> AtividadeRecente { get; init; }
    public required IReadOnlyList<PostResponseDto> ReviewsPublicadas { get; init; }
}
