using Application.Dtos.Catalogo.Limpeza;
using Application.Services;
using Domain.Dtos.Catalogo.Limpeza;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;

namespace Test.Application.Services;

public class LimpezaCatalogoServiceTests
{
    private sealed class FakeLimpezaRepository : ILimpezaCatalogoRepository
    {
        public readonly List<JogoVerificacaoLimpezaDto> Jogos =
        [
            new()
            {
                IdJogo = 1,
                SteamAppId = 367520,
                Nome = "Hollow Knight",
            },
            new()
            {
                IdJogo = 2,
                SteamAppId = 598190,
                Nome = "Hollow Knight - Official Soundtrack",
            },
            new()
            {
                IdJogo = 3,
                SteamAppId = 916000,
                Nome = "Hollow Knight - Gods & Nightmares",
            },
            new()
            {
                IdJogo = 4,
                SteamAppId = 256320,
                Nome = "LEGO Marvel DLC: Super Pack",
            },
        ];

        public readonly HashSet<int> IdsComVinculo = [4];
        public readonly List<int> IdsRemovidos = [];

        public Task<IReadOnlyList<JogoVerificacaoLimpezaDto>> ListarLoteAsync(
            int aPartirDeIdJogo,
            int tamanhoLote,
            CancellationToken cancellationToken = default
        )
        {
            IReadOnlyList<JogoVerificacaoLimpezaDto> lote = Jogos
                .Where(j => j.IdJogo > aPartirDeIdJogo)
                .OrderBy(j => j.IdJogo)
                .Take(tamanhoLote)
                .ToList();
            return Task.FromResult(lote);
        }

        public Task<JogoVerificacaoLimpezaDto?> ObterPorSteamAppIdAsync(
            int steamAppId,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(Jogos.FirstOrDefault(j => j.SteamAppId == steamAppId));

        public Task<bool> PossuiVinculosAsync(
            int idJogo,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(IdsComVinculo.Contains(idJogo));

        public Task<ResultadoRemocaoJogo> RemoverSeSemVinculosAsync(
            int idJogo,
            CancellationToken cancellationToken = default
        )
        {
            if (IdsComVinculo.Contains(idJogo))
            {
                return Task.FromResult(ResultadoRemocaoJogo.PossuiVinculos);
            }

            var removidos = Jogos.RemoveAll(j => j.IdJogo == idJogo);
            if (removidos == 0)
            {
                return Task.FromResult(ResultadoRemocaoJogo.NaoEncontrado);
            }

            IdsRemovidos.Add(idJogo);
            return Task.FromResult(ResultadoRemocaoJogo.Removido);
        }
    }

    private sealed class FakeClassificacaoSteam : ISteamClassificacaoAppService
    {
        public readonly Dictionary<int, string?> Tipos = new()
        {
            [367520] = "game",
            [598190] = "music",
            [916000] = "music",
            [256320] = "dlc",
        };

        public readonly Dictionary<int, int> FalhasRestantes = [];
        public int Consultas { get; private set; }

        public Task<string?> ObterTipoAppAsync(
            int steamAppId,
            CancellationToken cancellationToken = default
        )
        {
            Consultas++;
            if (FalhasRestantes.TryGetValue(steamAppId, out var falhas) && falhas > 0)
            {
                FalhasRestantes[steamAppId] = falhas - 1;
                throw new IntegrationException("HTTP 429");
            }

            return Task.FromResult(Tipos.GetValueOrDefault(steamAppId));
        }
    }

    private static LimpezaCatalogoService CriarServico(
        FakeLimpezaRepository repo,
        FakeClassificacaoSteam steam
    ) => new(repo, steam) { EsperaAposFalha = TimeSpan.Zero };

    private static VerificarCatalogoRequestDto SemAtraso(int tamanhoLote = 100) =>
        new() { AtrasoEntreConsultas = TimeSpan.Zero, TamanhoLote = tamanhoLote };

    [Fact]
    public async Task VerificarAsync_ListaNaoJogosSemApagarNada()
    {
        var repo = new FakeLimpezaRepository();
        var service = CriarServico(repo, new FakeClassificacaoSteam());

        var relatorio = await service.VerificarAsync(SemAtraso(tamanhoLote: 2));

        Assert.Equal(4, relatorio.Analisados);
        Assert.Equal(
            [598190, 916000, 256320],
            relatorio.NaoJogos.Select(i => i.SteamAppId).ToArray()
        );
        Assert.True(relatorio.NaoJogos.Single(i => i.SteamAppId == 256320).PossuiVinculos);
        Assert.Empty(relatorio.FalhasConsulta);
        Assert.Empty(repo.IdsRemovidos);
        Assert.Equal(4, repo.Jogos.Count);
    }

    [Fact]
    public async Task VerificarAsync_TentaDeNovoAposFalhaTemporariaDaSteam()
    {
        var steam = new FakeClassificacaoSteam();
        steam.FalhasRestantes[598190] = 2;
        var service = CriarServico(new FakeLimpezaRepository(), steam);

        var relatorio = await service.VerificarAsync(SemAtraso());

        Assert.Contains(relatorio.NaoJogos, i => i.SteamAppId == 598190);
        Assert.Empty(relatorio.FalhasConsulta);
    }

    [Fact]
    public async Task VerificarAsync_RegistraFalhaQuandoSteamFalhaEmTodasAsTentativas()
    {
        var steam = new FakeClassificacaoSteam();
        steam.FalhasRestantes[598190] = 10;
        var service = CriarServico(new FakeLimpezaRepository(), steam);

        var relatorio = await service.VerificarAsync(SemAtraso());

        Assert.Equal([598190], relatorio.FalhasConsulta.ToArray());
        Assert.DoesNotContain(relatorio.NaoJogos, i => i.SteamAppId == 598190);
    }

    [Fact]
    public async Task RemoverNaoJogosAsync_RevalidaNaSteamEPreservaJogosEVinculos()
    {
        var repo = new FakeLimpezaRepository();
        var service = CriarServico(repo, new FakeClassificacaoSteam());

        var resultado = await service.RemoverNaoJogosAsync([
            598190,
            916000,
            256320,
            367520,
            999999,
        ]);

        Assert.Equal([598190, 916000], resultado.Removidos.ToArray());
        Assert.Equal([256320], resultado.MantidosPorVinculos.ToArray());
        Assert.Equal([367520], resultado.IgnoradosPorSerJogo.ToArray());
        Assert.Equal([999999], resultado.NaoEncontrados.ToArray());
        Assert.Contains(repo.Jogos, j => j.SteamAppId == 367520);
    }

    [Fact]
    public async Task RemoverNaoJogosAsync_NaoRemoveQuandoSteamNaoReconheceOApp()
    {
        var repo = new FakeLimpezaRepository();
        var steam = new FakeClassificacaoSteam();
        steam.Tipos[598190] = null;
        var service = CriarServico(repo, steam);

        var resultado = await service.RemoverNaoJogosAsync([598190]);

        Assert.Empty(resultado.Removidos);
        Assert.Equal([598190], resultado.IgnoradosPorSerJogo.ToArray());
    }
}
