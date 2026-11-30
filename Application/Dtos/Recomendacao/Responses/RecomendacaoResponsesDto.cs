using Application.Dtos.Catalogo.Responses;

namespace Application.Dtos.Recomendacao.Responses;

public record RecomendacoesParaVoceResponseDto
{
    /// <summary>colaborativo | hibrido | conteudo | sem-historico</summary>
    public required string Origem { get; init; }
    public required IReadOnlyList<JogoResumoResponseDto> Itens { get; init; }
}

public record JogosSimilaresResponseDto
{
    public required int SteamAppId { get; init; }
    public required IReadOnlyList<JogoResumoResponseDto> Itens { get; init; }
}

public record JogoEmComumResponseDto
{
    public required int SteamAppId { get; init; }
    public required string Nome { get; init; }
    public required string Imagem { get; init; }
}

public record JogadorCompativelResponseDto
{
    public required int IdUsuario { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public required string NomeUsuario { get; init; }
    public string? FotoPerfil { get; init; }
    public required int Compatibilidade { get; init; }
    public required string Rotulo { get; init; }
    public required int TotalJogosEmComum { get; init; }
    public required IReadOnlyList<JogoEmComumResponseDto> JogosEmComum { get; init; }
}

public record CompatibilidadeJogadorResponseDto
{
    public required int IdUsuario { get; init; }
    public required int Compatibilidade { get; init; }
    public required string Rotulo { get; init; }
    public required int TotalJogosEmComum { get; init; }
    public required IReadOnlyList<JogoEmComumResponseDto> JogosEmComum { get; init; }
}
