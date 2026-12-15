using System.Security.Claims;
using Api.Extension;
using Application.Dtos.Denuncias.Requests;
using Application.Dtos.Denuncias.Responses;
using Application.Interfaces;

namespace Api.Endpoints.Denuncias;

public static class DenunciaEndpoint
{
    public static void MapDenunciaEndpoint(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/denuncias").WithTags("Denúncias").RequireAuthorization();

        group
            .MapPost(
                "",
                async (
                    CriarDenunciaRequestDto request,
                    ClaimsPrincipal user,
                    IDenunciaService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.CriarAsync(idUsuario, request, cancellationToken);
                    return TypedResults.Created(
                        $"/api/v1/denuncias/{resposta.IdDenuncia}",
                        resposta
                    );
                }
            )
            .WithName("CriarDenuncia")
            .WithSummary("Cria uma denúncia contra review, comentário ou perfil de jogador regular")
            .Produces<DenunciaResponseDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group
            .MapGet(
                "",
                async (
                    string? status,
                    string? tipoAlvo,
                    int? limite,
                    ClaimsPrincipal user,
                    IDenunciaService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idModerador = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ListarAsync(
                        idModerador,
                        status,
                        tipoAlvo,
                        limite ?? 50,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("ListarDenuncias")
            .WithSummary("Lista a fila de denúncias para moderadores e administradores")
            .Produces<ListaDenunciasResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group
            .MapPost(
                "/{idDenuncia:int}/resolver",
                async (
                    int idDenuncia,
                    ResolverDenunciaRequestDto request,
                    ClaimsPrincipal user,
                    IDenunciaService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idAvaliador = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ResolverAsync(
                        idDenuncia,
                        idAvaliador,
                        request,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("ResolverDenuncia")
            .WithSummary(
                "Resolve uma denúncia pendente, podendo aplicar remoção ou marcação de spoiler no conteúdo"
            )
            .Produces<DenunciaResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapPost(
                "/{idDenuncia:int}/descartar",
                async (
                    int idDenuncia,
                    DescartarDenunciaRequestDto request,
                    ClaimsPrincipal user,
                    IDenunciaService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idAvaliador = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.DescartarAsync(
                        idDenuncia,
                        idAvaliador,
                        request,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("DescartarDenuncia")
            .WithSummary("Descarta uma denúncia pendente como improcedente")
            .Produces<DenunciaResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
