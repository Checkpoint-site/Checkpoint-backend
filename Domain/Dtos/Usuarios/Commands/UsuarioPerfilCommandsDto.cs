namespace Domain.Dtos.Usuarios.Commands;

public record AtualizarPerfilUsuarioCommandDto
{
    public required int IdUsuario { get; init; }
    public required string Nome { get; init; }
    public string? BiografiaGamer { get; init; }
}

public record SalvarFotoPerfilCommandDto
{
    public required int IdUsuario { get; init; }
    public required byte[] Dados { get; init; }
    public required string ContentType { get; init; }
}
