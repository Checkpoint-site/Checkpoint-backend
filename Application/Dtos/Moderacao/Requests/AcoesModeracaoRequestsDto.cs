namespace Application.Dtos.Moderacao.Requests;

public record MotivoModeracaoRequestDto
{
    public required string Motivo { get; init; }
}

public record SuspenderUsuarioRequestDto
{
    /// <summary>Duração da penalidade em horas (1 hora a 365 dias).</summary>
    public required int DuracaoHoras { get; init; }
    public required string Motivo { get; init; }
}

public record AlterarSpoilerComentarioRequestDto
{
    public required bool TemSpoiler { get; init; }
}
