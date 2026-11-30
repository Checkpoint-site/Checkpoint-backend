namespace Domain.Dtos.Diario.Respost;

/// <summary>
/// Nota de diário cuja review foi apagada (nenhuma review ativa do usuário para o jogo).
/// </summary>
public record NotaOrfaRespostDto
{
    public required int IdUsuario { get; init; }
    public required string NomeUsuario { get; init; }
    public required int IdJogo { get; init; }
    public required string NomeJogo { get; init; }
    public required double Nota { get; init; }
}
