using Application.Dtos.Estantes.Responses;

namespace Application.Dtos.Notificacoes.Responses;

public record ResumoNotificacoesResponseDto
{
    public required int TotalNaoLidas { get; init; }
    public required bool NotificacoesPromocaoAtivas { get; init; }
    public required IReadOnlyList<NotificacaoResponseDto> Itens { get; init; }
    public required IReadOnlyList<PromocaoJogoEstanteResponseDto> Promocoes { get; init; }
}
