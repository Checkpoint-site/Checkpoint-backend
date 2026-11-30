namespace Application.Dtos.Pesquisa.Requests;

public record PesquisarRequestDto
{
    public required string Termo { get; init; }
    public string? Tipo { get; init; }
    public int? Limite { get; init; }
}
