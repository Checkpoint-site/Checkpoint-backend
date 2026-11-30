namespace Application.Dtos.Conta.Requests;

public record AlterarSenhaRequestDto
{
    public required string SenhaAtual { get; init; }
    public required string NovaSenha { get; init; }
}

public record SolicitarTrocaEmailRequestDto
{
    public required string NovoEmail { get; init; }
    public required string SenhaAtual { get; init; }
}

public record ConfirmarTrocaEmailRequestDto
{
    public required string NovoEmail { get; init; }
    public required string Codigo { get; init; }
}

public record ExcluirContaRequestDto
{
    public required string Senha { get; init; }
}
