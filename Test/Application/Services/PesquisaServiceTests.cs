using Application.Dtos.Pesquisa.Requests;
using Application.Services;
using Domain.Dtos.Pesquisa.Commands;
using Domain.Dtos.Pesquisa.Respost;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;

namespace Test.Application.Services;

public class PesquisaServiceTests
{
    private sealed class FakePesquisaRepository : IPesquisaRepository
    {
        public readonly List<JogoPesquisaRespostDto> Jogos =
        [
            new()
            {
                IdJogo = 1,
                SteamAppId = 367520,
                Nome = "Hollow Knight",
                Imagem = "hk.jpg",
                Desenvolvedora = "Team Cherry",
                AnoLancamento = 2017,
                MediaFogueiras = 4.66,
                TotalAvaliacoes = 12,
            },
            new()
            {
                IdJogo = 2,
                SteamAppId = 1030300,
                Nome = "Hollow Knight: Silksong",
                Imagem = "silk.jpg",
                Desenvolvedora = "Team Cherry",
                AnoLancamento = 2025,
            },
            new()
            {
                IdJogo = 3,
                SteamAppId = 1145360,
                Nome = "Hades",
                Imagem = "hades.jpg",
                Desenvolvedora = "Supergiant Games",
                AnoLancamento = 2020,
            },
        ];

        public readonly List<UsuarioPesquisaRespostDto> Usuarios =
        [
            new()
            {
                IdUsuario = 1,
                Nome = "Bruno Diniz",
                QuantidadeSeguidores = 10,
            },
            new()
            {
                IdUsuario = 2,
                Nome = "HollowFan",
                QuantidadeSeguidores = 3,
            },
        ];

        public int ChamadasJogos { get; private set; }
        public int ChamadasUsuarios { get; private set; }
        public PesquisarPorNomeCommandDto? UltimoCommand { get; private set; }

        public Task<IReadOnlyList<JogoPesquisaRespostDto>> PesquisarJogosPorNomeAsync(
            PesquisarPorNomeCommandDto command,
            CancellationToken cancellationToken = default
        )
        {
            ChamadasJogos++;
            UltimoCommand = command;
            IReadOnlyList<JogoPesquisaRespostDto> resultado = Jogos
                .Where(j => j.Nome.Contains(command.Termo, StringComparison.OrdinalIgnoreCase))
                .Take(command.Limite)
                .ToList();
            return Task.FromResult(resultado);
        }

        public Task<IReadOnlyList<UsuarioPesquisaRespostDto>> PesquisarUsuariosPorNomeAsync(
            PesquisarPorNomeCommandDto command,
            CancellationToken cancellationToken = default
        )
        {
            ChamadasUsuarios++;
            UltimoCommand = command;
            IReadOnlyList<UsuarioPesquisaRespostDto> resultado = Usuarios
                .Where(u => u.Nome.Contains(command.Termo, StringComparison.OrdinalIgnoreCase))
                .Take(command.Limite)
                .ToList();
            return Task.FromResult(resultado);
        }
    }

    [Fact]
    public async Task PesquisarAsync_SemTipo_DeveRetornarJogosEUsuarios()
    {
        var repo = new FakePesquisaRepository();
        var service = new PesquisaService(repo);

        var resposta = await service.PesquisarAsync(
            new PesquisarRequestDto { Termo = "  hollow " }
        );

        Assert.Equal("hollow", resposta.Termo);
        Assert.Equal("todos", resposta.Tipo);
        Assert.Equal(2, resposta.TotalJogos);
        Assert.Equal(1, resposta.TotalUsuarios);
        Assert.Equal("HollowFan", resposta.Usuarios[0].Nome);
        Assert.Equal(4.7, resposta.Jogos[0].MediaFogueiras);
    }

    [Fact]
    public async Task PesquisarAsync_TipoJogos_NaoDeveConsultarUsuarios()
    {
        var repo = new FakePesquisaRepository();
        var service = new PesquisaService(repo);

        var resposta = await service.PesquisarAsync(
            new PesquisarRequestDto { Termo = "hollow", Tipo = "jogos" }
        );

        Assert.Equal("jogos", resposta.Tipo);
        Assert.Equal(1, repo.ChamadasJogos);
        Assert.Equal(0, repo.ChamadasUsuarios);
        Assert.Empty(resposta.Usuarios);
    }

    [Fact]
    public async Task PesquisarAsync_TipoUsuarios_NaoDeveConsultarJogos()
    {
        var repo = new FakePesquisaRepository();
        var service = new PesquisaService(repo);

        var resposta = await service.PesquisarAsync(
            new PesquisarRequestDto { Termo = "bruno", Tipo = "usuarios" }
        );

        Assert.Equal("usuarios", resposta.Tipo);
        Assert.Equal(0, repo.ChamadasJogos);
        Assert.Equal(1, repo.ChamadasUsuarios);
        Assert.Single(resposta.Usuarios);
    }

    [Theory]
    [InlineData(null, PesquisaService.LimitePadrao)]
    [InlineData(0, 1)]
    [InlineData(500, PesquisaService.LimiteMaximo)]
    [InlineData(3, 3)]
    public async Task PesquisarAsync_DeveNormalizarLimite(int? limite, int esperado)
    {
        var repo = new FakePesquisaRepository();
        var service = new PesquisaService(repo);

        await service.PesquisarAsync(
            new PesquisarRequestDto
            {
                Termo = "ha",
                Tipo = "jogos",
                Limite = limite,
            }
        );

        Assert.Equal(esperado, repo.UltimoCommand!.Limite);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" a ")]
    public async Task PesquisarAsync_TermoInvalido_DeveLancarValidationException(string termo)
    {
        var service = new PesquisaService(new FakePesquisaRepository());

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.PesquisarAsync(new PesquisarRequestDto { Termo = termo })
        );
    }

    [Fact]
    public async Task PesquisarAsync_TipoInvalido_DeveLancarValidationException()
    {
        var service = new PesquisaService(new FakePesquisaRepository());

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.PesquisarAsync(new PesquisarRequestDto { Termo = "hollow", Tipo = "posts" })
        );
    }
}
