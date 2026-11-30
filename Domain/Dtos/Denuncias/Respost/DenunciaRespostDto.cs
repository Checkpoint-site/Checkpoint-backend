using Domain.Enum;

namespace Domain.Dtos.Denuncias.Respost;

public record DenunciaRespostDto
{
    public required int IdDenuncia { get; init; }
    public required int IdUsuarioDenunciante { get; init; }
    public required string NomeDenunciante { get; init; }
    public required string CodigoPublicoDenunciante { get; init; }
    public required TipoAlvoDenuncia TipoAlvo { get; init; }
    public int? IdPost { get; init; }
    public int? IdComentario { get; init; }
    public int? IdUsuarioAlvo { get; init; }
    public string? NomeUsuarioAlvo { get; init; }
    public string? CodigoPublicoUsuarioAlvo { get; init; }
    public string? PreviaConteudoAlvo { get; init; }
    public string? LinkAlvo { get; init; }
    public required CategoriaDenuncia Categoria { get; init; }
    public required string Descricao { get; init; }
    public required StatusDenuncia Status { get; init; }
    public int? IdAvaliador { get; init; }
    public string? NomeAvaliador { get; init; }
    public string? ObservacaoResolucao { get; init; }
    public required DateTime DataCriacao { get; init; }
    public DateTime? DataResolucao { get; init; }
}
