using Domain.Enum;

namespace Domain.Dtos.Recomendacao.Respost;

/// <summary>
/// Evento datado de engajamento com um jogo, usado para calcular o "calor" recente (tendência real).
/// </summary>
public record EventoEngajamentoJogoRespostDto
{
    public required int IdJogo { get; init; }
    public required TipoEventoEngajamento Tipo { get; init; }
    public required DateTime DataEvento { get; init; }
    public double? Nota { get; init; }
}
