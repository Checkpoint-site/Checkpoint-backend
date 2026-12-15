using System.Security.Claims;
using Api.Extension;
using Application.Dtos.Notificacoes.Responses;
using Application.Interfaces;

namespace Api.Endpoints.Notificacoes;

public static class NotificacaoEndpoint
{
    public static void MapNotificacaoEndpoint(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/notificacoes").WithTags("Notificações").RequireAuthorization();

        group
            .MapGet(
                "",
                async (
                    bool? apenasNaoLidas,
                    int? limite,
                    bool? incluirPromocoes,
                    ClaimsPrincipal user,
                    INotificacaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ObterMinhasNotificacoesAsync(
                        idUsuario,
                        apenasNaoLidas ?? false,
                        limite ?? 30,
                        incluirPromocoes ?? true,
                        cancellationToken
                    );

                    return TypedResults.Ok(resposta);
                }
            )
            .WithName("ListarMinhasNotificacoes")
            .WithSummary(
                "Lista as notificações sociais do jogador autenticado e promoções da estante Pretende Jogar"
            )
            .Produces<ResumoNotificacoesResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapGet(
                "/nao-lidas/contador",
                async (
                    ClaimsPrincipal user,
                    INotificacaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ContarNaoLidasAsync(idUsuario, cancellationToken);
                    return TypedResults.Ok(resposta);
                }
            )
            .WithName("ContarNotificacoesNaoLidas")
            .WithSummary("Retorna a quantidade de notificações não lidas do usuário autenticado")
            .Produces<ContadorNotificacoesResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapPatch(
                "/{idNotificacao:int}/lida",
                async (
                    int idNotificacao,
                    ClaimsPrincipal user,
                    INotificacaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.MarcarComoLidaAsync(
                        idNotificacao,
                        idUsuario,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .WithName("MarcarNotificacaoComoLida")
            .WithSummary("Marca uma notificação específica como lida")
            .Produces<NotificacaoResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapPatch(
                "/ler-todas",
                async (
                    ClaimsPrincipal user,
                    INotificacaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.MarcarTodasComoLidasAsync(
                        idUsuario,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .WithName("MarcarTodasNotificacoesComoLidas")
            .WithSummary("Marca todas as notificações não lidas do usuário autenticado como lidas")
            .Produces<MarcarTodasLidasResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapDelete(
                "/{idNotificacao:int}",
                async (
                    int idNotificacao,
                    ClaimsPrincipal user,
                    INotificacaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    await service.ExcluirAsync(idNotificacao, idUsuario, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .WithName("ExcluirNotificacao")
            .WithSummary("Remove uma notificação do usuário autenticado")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
