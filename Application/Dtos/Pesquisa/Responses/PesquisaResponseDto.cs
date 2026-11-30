namespace Application.Dtos.Pesquisa.Responses;

public record PesquisaResponseDto
{
    public required string Termo { get; init; }
    public required string Tipo { get; init; }
    public int TotalJogos { get; init; }
    public int TotalUsuarios { get; init; }
    public required IReadOnlyList<JogoPesquisaResponseDto> Jogos { get; init; }
    public required IReadOnlyList<UsuarioPesquisaResponseDto> Usuarios { get; init; }
}
