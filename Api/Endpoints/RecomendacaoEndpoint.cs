using System.Security.Claims;
using Api.Extension;
using Application.Dtos.Recomendacao.Responses;
using Application.Interfaces;

namespace Api.Endpoints.Recomendacoes;

public static class RecomendacaoEndpoint
{
    public static void MapRecomendacaoEndpoint(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/recomendacoes").WithTags("Recomendações");

        group
            .MapGet(
                "/para-voce",
                async (
                    int? limite,
                    ClaimsPrincipal user,
                    IRecomendacaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ObterParaVoceAsync(
                        idUsuario,
                        limite ?? 20,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization()
            .WithName("ObterRecomendacoesParaVoce")
            .WithSummary("Jogos recomendados para o jogador autenticado")
            .WithDescription(
                "Filtragem colaborativa item-item (jogadores com os mesmos jogos) com fallback por afinidade de gêneros. Cada item traz o motivo da recomendação."
            )
            .Produces<RecomendacoesParaVoceResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapGet(
                "/jogos/{steamAppId:int}/similares",
                async (
                    int steamAppId,
                    int? limite,
                    IRecomendacaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var resposta = await service.ObterJogosSimilaresAsync(
                        steamAppId,
                        limite ?? 12,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .WithName("ObterJogosSimilaresComunidade")
            .WithSummary("Quem jogou este jogo também jogou")
            .WithDescription(
                "Similaridade de cosseno entre jogos a partir de quem registrou, avaliou e favoritou ambos. Retorna lista vazia enquanto não houver dados suficientes."
            )
            .Produces<JogosSimilaresResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group
            .MapGet(
                "/jogadores-compativeis",
                async (
                    int? limite,
                    ClaimsPrincipal user,
                    IRecomendacaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ObterJogadoresCompativeisAsync(
                        idUsuario,
                        limite ?? 10,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization()
            .WithName("ObterJogadoresCompativeis")
            .WithSummary("Jogadores com gosto parecido que você ainda não segue")
            .Produces<IReadOnlyList<JogadorCompativelResponseDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapGet(
                "/compatibilidade/{idUsuario:int}",
                async (
                    int idUsuario,
                    ClaimsPrincipal user,
                    IRecomendacaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuarioAtual = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ObterCompatibilidadeAsync(
                        idUsuarioAtual,
                        idUsuario,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization()
            .WithName("ObterCompatibilidadeJogador")
            .WithSummary(
                "Percentual de compatibilidade de gosto com outro jogador e jogos em comum"
            )
            .Produces<CompatibilidadeJogadorResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
