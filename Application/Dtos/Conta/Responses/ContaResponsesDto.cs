namespace Application.Dtos.Conta.Responses;

public record SolicitarTrocaEmailResponseDto
{
    public required string Mensagem { get; init; }
}

public record TrocaEmailResponseDto
{
    public required string Email { get; init; }

    /// <summary>
    /// Novo JWT com o e-mail atualizado nas claims.
    /// </summary>
    public required string Token { get; init; }
}
