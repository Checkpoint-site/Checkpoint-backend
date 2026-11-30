using Domain.Enum;

namespace Domain.Dtos.Conta.Respost;

public record CredenciaisContaRespostDto
{
    public required int Id { get; init; }
    public required string Nome { get; init; }
    public required string Email { get; init; }
    public required string Senha { get; init; }
    public TipoPerfilUsuario TipoPerfil { get; init; } = TipoPerfilUsuario.Regular;
}
