using System.Security.Claims;
using Api.Extension;
using Application.Dtos.Usuarios.Requests;
using Application.Dtos.Usuarios.Responses;
using Application.Interfaces;
using Domain.Exceptions.Common;

namespace Api.Endpoints.Usuarios;

public static class UsuarioEndpoint
{
    private const long LimiteUploadBytes = 10 * 1024 * 1024; // 10 MB

    public static void MapUsuarioEndpoint(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/usuarios").WithTags("Usuários & Perfil");

        group
            .MapGet(
                "/me",
                async (
                    ClaimsPrincipal user,
                    IUsuarioPerfilService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ObterMeuPerfilAsync(idUsuario, cancellationToken);
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization()
            .WithName("ObterMeuPerfil")
            .WithSummary("Obtém os dados de perfil e conexões do jogador autenticado")
            .Produces<MeuPerfilResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapPut(
                "/me",
                async (
                    AtualizarMeuPerfilRequestDto request,
                    ClaimsPrincipal user,
                    IUsuarioPerfilService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.AtualizarMeuPerfilAsync(
                        idUsuario,
                        request,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization()
            .WithName("AtualizarMeuPerfil")
            .WithSummary("Atualiza o nome de exibição e a biografia gamer do jogador autenticado")
            .Produces<MeuPerfilResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapPut(
                "/me/foto",
                async (
                    HttpRequest httpRequest,
                    ClaimsPrincipal user,
                    IUsuarioPerfilService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    if (!httpRequest.HasFormContentType)
                    {
                        throw new ValidationException(
                            "O envio da foto deve utilizar multipart/form-data."
                        );
                    }

                    var form = await httpRequest.ReadFormAsync(cancellationToken);
                    var arquivo = form.Files.GetFile("foto")
                        ?? form.Files.GetFile("arquivo")
                        ?? form.Files.FirstOrDefault();

                    if (arquivo is null || arquivo.Length == 0)
                    {
                        throw new ValidationException("Nenhum arquivo de foto foi enviado.");
                    }

                    if (arquivo.Length > LimiteUploadBytes)
                    {
                        throw new ValidationException("A foto de perfil deve ter no máximo 10 MB.");
                    }

                    using var memoria = new MemoryStream((int)arquivo.Length);
                    await arquivo.CopyToAsync(memoria, cancellationToken);

                    var resposta = await service.AtualizarMinhaFotoAsync(
                        idUsuario,
                        new UploadFotoPerfilRequestDto
                        {
                            Dados = memoria.ToArray(),
                            ContentType = arquivo.ContentType,
                        },
                        cancellationToken
                    );

                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization()
            .DisableAntiforgery()
            .Accepts<IFormFile>("multipart/form-data")
            .WithName("AtualizarMinhaFotoPerfil")
            .WithSummary(
                "Envia os bytes binários da foto de perfil para persistência direta no banco de dados"
            )
            .Produces<AtualizarFotoPerfilResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapDelete(
                "/me/foto",
                async (
                    ClaimsPrincipal user,
                    IUsuarioPerfilService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    await service.RemoverMinhaFotoAsync(idUsuario, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .RequireAuthorization()
            .WithName("RemoverMinhaFotoPerfil")
            .WithSummary("Remove a foto de perfil binária armazenada no banco de dados")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapGet(
                "/me/seguidores",
                async (
                    ClaimsPrincipal user,
                    IUsuarioPerfilService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ListarSeguidoresAsync(
                        idUsuario,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization()
            .WithName("ListarMeusSeguidores")
            .WithSummary("Lista os seguidores do jogador autenticado")
            .Produces<IReadOnlyList<UsuarioResumoConexaoResponseDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapGet(
                "/me/seguindo",
                async (
                    ClaimsPrincipal user,
                    IUsuarioPerfilService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ListarSeguindoAsync(idUsuario, cancellationToken);
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization()
            .WithName("ListarMeuSeguindo")
            .WithSummary("Lista os jogadores seguidos pelo usuário autenticado")
            .Produces<IReadOnlyList<UsuarioResumoConexaoResponseDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapGet(
                "/{idUsuario:int}/foto",
                async (
                    int idUsuario,
                    HttpResponse httpResponse,
                    IUsuarioPerfilService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var foto = await service.ObterFotoPerfilBinariaAsync(
                        idUsuario,
                        cancellationToken
                    );
                    if (foto is null || foto.Dados.Length == 0)
                    {
                        return Results.NotFound();
                    }

                    httpResponse.Headers.CacheControl = "public, max-age=86400";
                    return Results.File(foto.Dados, foto.ContentType);
                }
            )
            .AllowAnonymous()
            .WithName("ObterFotoPerfilUsuario")
            .WithSummary("Serve os bytes binários da foto de perfil armazenada no banco de dados")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group
            .MapPost(
                "/{idUsuario:int}/seguir",
                async (
                    int idUsuario,
                    ClaimsPrincipal user,
                    IUsuarioPerfilService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idSeguidor = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.SeguirAsync(
                        idSeguidor,
                        idUsuario,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization()
            .WithName("SeguirUsuario")
            .WithSummary("Segue outro jogador na Fogueira")
            .Produces<ResultadoSeguirUsuarioResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapDelete(
                "/{idUsuario:int}/seguir",
                async (
                    int idUsuario,
                    ClaimsPrincipal user,
                    IUsuarioPerfilService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idSeguidor = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.DeixarDeSeguirAsync(
                        idSeguidor,
                        idUsuario,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization()
            .WithName("DeixarDeSeguirUsuario")
            .WithSummary("Deixa de seguir um jogador na Fogueira")
            .Produces<ResultadoSeguirUsuarioResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapGet(
                "/{identificador}",
                async (
                    string identificador,
                    ClaimsPrincipal user,
                    IUsuarioPerfilService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idVisitante = user.ObterIdUsuarioOpcional();
                    var resposta = await service.ObterPerfilPublicoAsync(
                        identificador,
                        idVisitante,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .AllowAnonymous()
            .WithName("ObterPerfilPublicoUsuario")
            .WithSummary("Obtém o perfil público completo de um jogador por ID ou handle")
            .Produces<PerfilPublicoUsuarioResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
