namespace Application.Dtos.Catalogo.Limpeza;

public record VerificarCatalogoRequestDto
{
    public TimeSpan AtrasoEntreConsultas { get; init; } = TimeSpan.FromMilliseconds(1600);
    public int TamanhoLote { get; init; } = 100;
    public IProgress<ProgressoVerificacaoCatalogoDto>? Progresso { get; init; }
}

public record ProgressoVerificacaoCatalogoDto
{
    public required int Analisados { get; init; }
    public required int NaoJogosEncontrados { get; init; }
    public required string UltimoJogo { get; init; }
}

public record ItemNaoJogoResponseDto
{
    public required int SteamAppId { get; init; }
    public required string Nome { get; init; }
    public required string Tipo { get; init; }
    public required bool PossuiVinculos { get; init; }
}

public record RelatorioVerificacaoCatalogoResponseDto
{
    public required int Analisados { get; init; }
    public required IReadOnlyList<ItemNaoJogoResponseDto> NaoJogos { get; init; }
    public required IReadOnlyList<int> FalhasConsulta { get; init; }
}

public record ResultadoRemocaoCatalogoResponseDto
{
    public required IReadOnlyList<int> Removidos { get; init; }
    public required IReadOnlyList<int> MantidosPorVinculos { get; init; }
    public required IReadOnlyList<int> IgnoradosPorSerJogo { get; init; }
    public required IReadOnlyList<int> NaoEncontrados { get; init; }
    public required IReadOnlyList<int> FalhasConsulta { get; init; }
}
