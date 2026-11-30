namespace Domain.Dtos.Pesquisa.Commands;

public record PesquisarPorNomeCommandDto
{
    public required string Termo { get; init; }
    public required int Limite { get; init; }
}
