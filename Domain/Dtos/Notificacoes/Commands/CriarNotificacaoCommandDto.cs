using Domain.Enum;

namespace Domain.Dtos.Notificacoes.Commands;

public record CriarNotificacaoCommandDto
{
    public required int IdUsuarioDestino { get; init; }
    public int? IdUsuarioOrigem { get; init; }
    public required TipoNotificacao Tipo { get; init; }
    public required string Titulo { get; init; }
    public required string Mensagem { get; init; }
    public string? LinkDestino { get; init; }
    public int? IdReferencia { get; init; }
}
