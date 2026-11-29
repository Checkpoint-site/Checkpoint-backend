using Domain.Enum;

namespace Domain.Dtos.Notificacoes.Respost;

public record NotificacaoRespostDto
{
    public required int IdNotificacao { get; init; }
    public required int IdUsuarioDestino { get; init; }
    public int? IdUsuarioOrigem { get; init; }
    public string? NomeUsuarioOrigem { get; init; }
    public string? FotoPerfilUsuarioOrigem { get; init; }
    public required TipoNotificacao Tipo { get; init; }
    public required string Titulo { get; init; }
    public required string Mensagem { get; init; }
    public string? LinkDestino { get; init; }
    public int? IdReferencia { get; init; }
    public required bool Lida { get; init; }
    public required DateTime DataCriacao { get; init; }
    public DateTime? DataLeitura { get; init; }
}
