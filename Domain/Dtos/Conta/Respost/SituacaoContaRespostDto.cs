using Domain.Enum;

namespace Domain.Dtos.Conta.Respost;

/// <summary>
/// Estado atual de uma conta não excluída, conferido a cada requisição autenticada.
/// </summary>
public record SituacaoContaRespostDto
{
    public required TipoPerfilUsuario TipoPerfil { get; init; }
    public DateTime? SuspensoAte { get; init; }
}
