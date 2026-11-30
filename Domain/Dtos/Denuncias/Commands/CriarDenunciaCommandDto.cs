using Domain.Enum;

namespace Domain.Dtos.Denuncias.Commands;

public record CriarDenunciaCommandDto
{
    public required int IdUsuarioDenunciante { get; init; }
    public required TipoAlvoDenuncia TipoAlvo { get; init; }
    public int? IdPost { get; init; }
    public int? IdComentario { get; init; }
    public int? IdUsuarioAlvo { get; init; }
    public required CategoriaDenuncia Categoria { get; init; }
    public required string Descricao { get; init; }
}
