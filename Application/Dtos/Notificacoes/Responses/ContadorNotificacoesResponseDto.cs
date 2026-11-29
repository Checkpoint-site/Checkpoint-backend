namespace Application.Dtos.Notificacoes.Responses;

public record ContadorNotificacoesResponseDto
{
    public required int TotalNaoLidas { get; init; }
}
