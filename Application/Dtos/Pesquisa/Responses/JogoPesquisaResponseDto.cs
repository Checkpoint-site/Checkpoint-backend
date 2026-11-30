namespace Application.Dtos.Pesquisa.Responses;

public record JogoPesquisaResponseDto
{
    public required int IdJogo { get; init; }
    public required int SteamAppId { get; init; }
    public required string Nome { get; init; }
    public required string Imagem { get; init; }
    public required string Desenvolvedora { get; init; }
    public int? AnoLancamento { get; init; }
    public double MediaFogueiras { get; init; }
    public int TotalAvaliacoes { get; init; }
}
