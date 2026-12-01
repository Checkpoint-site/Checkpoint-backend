using Domain.Enum;

namespace Domain.Dtos.Recomendacao.Respost;

/// <summary>
/// Fotografia de tudo que um usuário sinalizou sobre um jogo (diário, favoritos e lista "pretende jogar").
/// É a matéria-prima da filtragem colaborativa.
/// </summary>
public record InteracaoUsuarioJogoRespostDto
{
    public required int IdUsuario { get; init; }
    public required int IdJogo { get; init; }
    public bool Favorito { get; init; }
    public bool PretendeJogar { get; init; }
    public bool Jogado { get; init; }
    public StatusJornada? Status { get; init; }
    public double? Nota { get; init; }
    public DateTime DataAtualizacao { get; init; }
}
