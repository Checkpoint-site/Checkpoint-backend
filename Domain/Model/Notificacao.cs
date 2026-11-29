using Domain.Enum;

namespace Domain.Model;

public class Notificacao
{
    public int IdNotificacao { get; set; }
    public int IdUsuarioDestino { get; set; }
    public Usuario? UsuarioDestino { get; set; }
    public int? IdUsuarioOrigem { get; set; }
    public Usuario? UsuarioOrigem { get; set; }
    public TipoNotificacao Tipo { get; set; }
    public required string Titulo { get; set; }
    public required string Mensagem { get; set; }
    public string? LinkDestino { get; set; }
    public int? IdReferencia { get; set; }
    public bool Lida { get; set; } = false;
    public DateTime DataCriacao { get; set; }
    public DateTime? DataLeitura { get; set; }
}
