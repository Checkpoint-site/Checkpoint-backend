using System.Net;
using System.Text;
using Domain.Enum;
using Domain.Exceptions.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Persistence.Services;

namespace Test.Persistence.Services;

public class SteamStoreServiceTests
{
    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responder
    ) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) => Task.FromResult(responder(request));
    }

    [Fact]
    public async Task ObterDetalhesJogoAsync_ComPayloadRealPtBr_ExtraiGenerosAnoAutorEPrecoCorretamente()
    {
        const string payloadJson = """
            {
              "292030": {
                "success": true,
                "data": {
                  "type": "game",
                  "name": "The Witcher 3: Wild Hunt",
                  "steam_appid": 292030,
                  "is_free": false,
                  "short_description": "Você é Geralt de Rívia, mercenário matador de monstros.",
                  "header_image": "https://cdn.akamai.steamstatic.com/steam/apps/292030/header.jpg",
                  "developers": ["CD PROJEKT RED"],
                  "publishers": ["CD PROJEKT RED"],
                  "price_overview": {
                    "currency": "BRL",
                    "initial": 12999,
                    "final": 3249,
                    "discount_percent": 75
                  },
                  "metacritic": {
                    "score": 93
                  },
                  "genres": [
                    { "id": "3", "description": "RPG" },
                    { "id": "25", "description": "Aventura" },
                    { "id": "999", "description": "Tag Desconhecida" }
                  ],
                  "recommendations": {
                    "total": 725000
                  },
                  "release_date": {
                    "coming_soon": false,
                    "date": "18/mai./2015"
                  }
                }
              }
            }
            """;

        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(payloadJson, Encoding.UTF8, "application/json"),
        });

        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://store.steampowered.com/api/"),
        };

        var service = new SteamStoreService(httpClient, NullLogger<SteamStoreService>.Instance);

        var detalhes = await service.ObterDetalhesJogoAsync(292030);

        Assert.NotNull(detalhes);
        Assert.Equal("The Witcher 3: Wild Hunt", detalhes.Nome);
        Assert.Equal("CD PROJEKT RED", detalhes.Desenvolvedora);
        Assert.Equal(2015, detalhes.AnoLancamento);
        Assert.Equal(93, detalhes.NotaMetacritic);
        Assert.Equal(75, detalhes.PercentualDesconto);
        Assert.Contains(Generos.Rpg, detalhes.Generos);
        Assert.Contains(Generos.Aventura, detalhes.Generos);
        Assert.Equal(2, detalhes.Generos.Count);
    }

    [Fact]
    public async Task BuscarJogosAsync_QuandoSteamRetornaErroHttp_LancaIntegrationException()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(
            HttpStatusCode.TooManyRequests
        ));
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://store.steampowered.com/api/"),
        };

        var service = new SteamStoreService(httpClient, NullLogger<SteamStoreService>.Instance);

        await Assert.ThrowsAsync<IntegrationException>(() => service.BuscarJogosAsync("witcher"));
    }

    private static SteamStoreService CriarServicoComPayload(string payloadJson)
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(payloadJson, Encoding.UTF8, "application/json"),
        });

        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://store.steampowered.com/api/"),
        };

        return new SteamStoreService(httpClient, NullLogger<SteamStoreService>.Instance);
    }

    [Theory]
    [InlineData("dlc")]
    [InlineData("music")]
    [InlineData("demo")]
    [InlineData("video")]
    public async Task ObterDetalhesJogoAsync_QuandoAppNaoEhJogo_RetornaNull(string tipoApp)
    {
        var payloadJson = $$"""
            {
              "1234": {
                "success": true,
                "data": {
                  "type": "{{tipoApp}}",
                  "name": "Hollow Knight Official Soundtrack",
                  "steam_appid": 1234,
                  "is_free": false,
                  "short_description": "Trilha sonora",
                  "developers": ["Team Cherry"],
                  "publishers": ["Team Cherry"]
                }
              }
            }
            """;

        var service = CriarServicoComPayload(payloadJson);

        var detalhes = await service.ObterDetalhesJogoAsync(1234);

        Assert.Null(detalhes);
    }

    [Fact]
    public async Task BuscarJogosAsync_DescartaTrilhasSonorasDlcsEPacotes()
    {
        const string payloadJson = """
            {
              "total": 5,
              "items": [
                { "type": "app", "id": 367520, "name": "Hollow Knight" },
                { "type": "app", "id": 1, "name": "Hollow Knight - Official Soundtrack" },
                { "type": "app", "id": 2, "name": "Hollow Knight OST" },
                { "type": "app", "id": 3, "name": "Some Game - Season Pass" },
                { "type": "sub", "id": 4, "name": "Hollow Knight Bundle" },
                { "type": "app", "id": 5, "name": "Ghost of Tsushima" }
              ]
            }
            """;

        var service = CriarServicoComPayload(payloadJson);

        var itens = await service.BuscarJogosAsync("hollow");

        Assert.Equal([367520, 5], itens.Select(i => i.SteamAppId).ToArray());
    }

    [Theory]
    [InlineData("Hollow Knight Soundtrack", true)]
    [InlineData("Persona 5 Royal - Digital Artbook", true)]
    [InlineData("Elden Ring - Shadow of the Erdtree DLC", true)]
    [InlineData("Trilha Sonora Original", true)]
    [InlineData("Ghost of Tsushima", false)]
    [InlineData("Lost Ark", false)]
    [InlineData("Hollow Knight", false)]
    public void PareceConteudoNaoJogo_ClassificaPeloNome(string nome, bool esperado)
    {
        Assert.Equal(esperado, SteamStoreService.PareceConteudoNaoJogo(nome));
    }

    [Fact]
    public async Task ObterTipoAppAsync_RetornaTipoInformadoPelaSteam()
    {
        var service = CriarServicoComPayload(
            """{"598190":{"success":true,"data":{"type":"music","name":"Hollow Knight - Official Soundtrack"}}}"""
        );

        Assert.Equal("music", await service.ObterTipoAppAsync(598190));
    }

    [Fact]
    public async Task ObterTipoAppAsync_QuandoAppNaoExiste_RetornaNull()
    {
        var service = CriarServicoComPayload("""{"1":{"success":false}}""");

        Assert.Null(await service.ObterTipoAppAsync(1));
    }

    [Fact]
    public async Task ObterTipoAppAsync_QuandoSteamRespondeNull_LancaIntegrationException()
    {
        var service = CriarServicoComPayload("null");

        await Assert.ThrowsAsync<IntegrationException>(() => service.ObterTipoAppAsync(1));
    }
}
