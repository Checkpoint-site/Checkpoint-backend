namespace Application.Dtos.Notificacoes.Responses;

public record NotificacaoResponseDto
{
    public required int IdNotificacao { get; init; }
    public required string Tipo { get; init; }
    public required string Titulo { get; init; }
    public required string Mensagem { get; init; }
    public string? LinkDestino { get; init; }
    public int? IdReferencia { get; init; }
    public required bool Lida { get; init; }
    public required string TempoAtras { get; init; }
    public required DateTime DataCriacao { get; init; }
    public DateTime? DataLeitura { get; init; }
    public int? IdUsuarioOrigem { get; init; }
    public string? NomeUsuarioOrigem { get; init; }
    public string? FotoPerfilUsuarioOrigem { get; init; }
}
