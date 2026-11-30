using Domain.Enum;

namespace Domain.Model;

public class Denuncia
{
    public int IdDenuncia { get; set; }
    public int IdUsuarioDenunciante { get; set; }
    public Usuario? UsuarioDenunciante { get; set; }
    public TipoAlvoDenuncia TipoAlvo { get; set; }
    public int? IdPost { get; set; }
    public Post? Post { get; set; }
    public int? IdComentario { get; set; }
    public Comentario? Comentario { get; set; }
    public int? IdUsuarioAlvo { get; set; }
    public Usuario? UsuarioAlvo { get; set; }
    public CategoriaDenuncia Categoria { get; set; }
    public required string Descricao { get; set; }
    public StatusDenuncia Status { get; set; } = StatusDenuncia.Pendente;
    public int? IdAvaliador { get; set; }
    public Usuario? Avaliador { get; set; }
    public string? ObservacaoResolucao { get; set; }
    public DateTime DataCriacao { get; set; }
    public DateTime? DataResolucao { get; set; }
}
