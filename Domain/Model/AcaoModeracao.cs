using Domain.Enum;

namespace Domain.Model;

/// <summary>
/// Registro de auditoria de cada ação de moderação, consultado pelos administradores.
/// </summary>
public class AcaoModeracao
{
    public int Id { get; set; }
    public required int IdModerador { get; set; }
    public Usuario? Moderador { get; set; }
    public required TipoAcaoModeracao Tipo { get; set; }
    public int? IdUsuarioAlvo { get; set; }
    public Usuario? UsuarioAlvo { get; set; }
    public int? IdPost { get; set; }
    public int? IdComentario { get; set; }
    public string? Motivo { get; set; }
    public required string Descricao { get; set; }
    public required DateTime DataCriacao { get; set; }
}
