namespace Domain.Dtos.Catalogo.Limpeza;

public record JogoVerificacaoLimpezaDto
{
    public required int IdJogo { get; init; }
    public required int SteamAppId { get; init; }
    public required string Nome { get; init; }
}
