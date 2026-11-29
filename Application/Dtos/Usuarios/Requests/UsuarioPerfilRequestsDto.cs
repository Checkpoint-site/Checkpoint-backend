namespace Application.Dtos.Usuarios.Requests;

public record AtualizarMeuPerfilRequestDto
{
    public required string Nome { get; init; }
    public string? BiografiaGamer { get; init; }
}

public record UploadFotoPerfilRequestDto
{
    public required byte[] Dados { get; init; }
    public string? ContentType { get; init; }
}
