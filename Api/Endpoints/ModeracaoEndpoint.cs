using System.Security.Claims;
using Api.Extension;
using Application.Dtos.Moderacao.Requests;
using Application.Dtos.Moderacao.Responses;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints.Moderacao;

public static class ModeracaoEndpoint
{
    public static void MapModeracaoEndpoint(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/moderacao").WithTags("Moderação");

        group
            .MapPost(
                "/solicitacoes",
                async (
                    CriarSolicitacaoModeradorRequestDto request,
                    ClaimsPrincipal user,
                    ISolicitacaoModeradorService service
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.SolicitarAsync(idUsuario, request);
                    return TypedResults.Created(
                        $"/api/v1/moderacao/solicitacoes/{resposta.Id}",
                        resposta
                    );
                }
            )
            .RequireAuthorization("UsuarioRegularPolicy")
            .WithName("CriarSolicitacaoModerador")
            .WithSummary("Solicita promoção para o perfil de moderador")
            .WithDescription(
                "Permite que um usuário regular abra uma solicitação para se tornar moderador."
            )
            .Produces<SolicitacaoModeradorResponseDto>(201)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(409);

        group
            .MapGet(
                "/solicitacoes/minha",
                async (ClaimsPrincipal user, ISolicitacaoModeradorService service) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ObterMinhaSolicitacaoAsync(idUsuario);
                    return resposta is null ? Results.NoContent() : TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("UsuarioRegularPolicy")
            .WithName("ObterMinhaSolicitacaoModerador")
            .WithSummary("Consulta a solicitação de moderação mais recente do usuário autenticado")
            .Produces<SolicitacaoModeradorResponseDto>(200)
            .Produces(204)
            .ProducesProblem(401);

        group
            .MapPost(
                "/solicitacoes/{id:int}/cancelar",
                async (int id, ClaimsPrincipal user, ISolicitacaoModeradorService service) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.CancelarAsync(id, idUsuario);
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("UsuarioRegularPolicy")
            .WithName("CancelarSolicitacaoModerador")
            .WithSummary("Cancela uma solicitação pendente do próprio usuário")
            .Produces<SolicitacaoModeradorResponseDto>(200)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        group
            .MapGet("/solicitacoes", async (string? status, ISolicitacaoModeradorService service) =>
            {
                var resposta = await service.ListarAsync(status);
                return TypedResults.Ok(resposta);
            })
            .RequireAuthorization("ModeradorPolicy")
            .WithName("ListarSolicitacoesModerador")
            .WithSummary("Lista solicitações de moderação")
            .WithDescription(
                "Retorna por padrão as solicitações abertas (Pendente e AguardandoSegundaAprovacao), podendo filtrar por status."
            )
            .Produces<IReadOnlyList<SolicitacaoModeradorResponseDto>>(200)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403);

        group
            .MapPost(
                "/solicitacoes/{id:int}/aprovar",
                async (int id, ClaimsPrincipal user, ISolicitacaoModeradorService service) =>
                {
                    var idAvaliador = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.AprovarAsync(id, idAvaliador);
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("AprovarSolicitacaoModerador")
            .WithSummary("Aprova uma solicitação de moderação")
            .WithDescription(
                "Admin aprova imediatamente em 1 etapa; Moderador exige 2 aprovações de moderadores distintos."
            )
            .Produces<SolicitacaoModeradorResponseDto>(200)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        group
            .MapPost(
                "/solicitacoes/{id:int}/recusar",
                async (
                    int id,
                    RecusarSolicitacaoModeradorRequestDto request,
                    ClaimsPrincipal user,
                    ISolicitacaoModeradorService service
                ) =>
                {
                    var idAvaliador = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.RecusarAsync(id, idAvaliador, request);
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("RecusarSolicitacaoModerador")
            .WithSummary("Recusa uma solicitação de moderação com motivo obrigatório")
            .Produces<SolicitacaoModeradorResponseDto>(200)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        // ---------- Conteúdo (Moderador e Admin) ----------

        group
            .MapDelete(
                "/posts/{idPost:int}",
                async (
                    int idPost,
                    [FromBody] MotivoModeracaoRequestDto request,
                    ClaimsPrincipal user,
                    IModeracaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.RemoverPostAsync(
                        idPost,
                        user.ObterIdUsuarioObrigatorio(),
                        request,
                        cancellationToken
                    );
                    return TypedResults.NoContent();
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("RemoverPostModeracao")
            .WithSummary("Remove uma review por moderação, com motivo obrigatório")
            .WithDescription(
                "O autor e os administradores são notificados e a ação entra no histórico de moderação."
            )
            .Produces(204)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        group
            .MapDelete(
                "/comentarios/{idComentario:int}",
                async (
                    int idComentario,
                    [FromBody] MotivoModeracaoRequestDto request,
                    ClaimsPrincipal user,
                    IModeracaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.RemoverComentarioAsync(
                        idComentario,
                        user.ObterIdUsuarioObrigatorio(),
                        request,
                        cancellationToken
                    );
                    return TypedResults.NoContent();
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("RemoverComentarioModeracao")
            .WithSummary("Remove um comentário por moderação, com motivo obrigatório")
            .Produces(204)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        group
            .MapPatch(
                "/posts/{idPost:int}/spoiler",
                async (
                    int idPost,
                    AlterarSpoilerPostRequestDto request,
                    ClaimsPrincipal user,
                    IModeracaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var resposta = await service.AlterarSpoilerPostAsync(
                        idPost,
                        user.ObterIdUsuarioObrigatorio(),
                        request,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("AlterarSpoilerPost")
            .WithSummary("Marca ou desmarca aviso de spoiler em uma review (Moderador/Admin)")
            .Produces<PostSpoilerResponseDto>(200)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        group
            .MapPatch(
                "/comentarios/{idComentario:int}/spoiler",
                async (
                    int idComentario,
                    AlterarSpoilerComentarioRequestDto request,
                    ClaimsPrincipal user,
                    IModeracaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var resposta = await service.AlterarSpoilerComentarioAsync(
                        idComentario,
                        user.ObterIdUsuarioObrigatorio(),
                        request,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("AlterarSpoilerComentario")
            .WithSummary("Marca ou desmarca aviso de spoiler em um comentário (Moderador/Admin)")
            .Produces<ComentarioSpoilerResponseDto>(200)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        // ---------- Usuários (Moderador e Admin) ----------

        group
            .MapGet(
                "/usuarios/{usuarioId:int}",
                async (
                    int usuarioId,
                    ClaimsPrincipal user,
                    IModeracaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var resposta = await service.ObterSituacaoUsuarioAsync(
                        usuarioId,
                        user.ObterIdUsuarioObrigatorio(),
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("ObterSituacaoUsuarioModeracao")
            .WithSummary(
                "Situação do jogador (perfil, penalidade) e quais ações o moderador atual pode aplicar"
            )
            .Produces<SituacaoUsuarioModeracaoResponseDto>(200)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        group
            .MapPost(
                "/usuarios/{usuarioId:int}/suspender",
                async (
                    int usuarioId,
                    SuspenderUsuarioRequestDto request,
                    ClaimsPrincipal user,
                    IModeracaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var resposta = await service.SuspenderUsuarioAsync(
                        usuarioId,
                        user.ObterIdUsuarioObrigatorio(),
                        request,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("SuspenderUsuario")
            .WithSummary("Aplica penalidade de tempo: o jogador fica sem acesso até o fim do prazo")
            .WithDescription(
                "Moderadores penalizam jogadores regulares; administradores também penalizam moderadores."
            )
            .Produces<SituacaoUsuarioModeracaoResponseDto>(200)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        group
            .MapDelete(
                "/usuarios/{usuarioId:int}/suspensao",
                async (
                    int usuarioId,
                    ClaimsPrincipal user,
                    IModeracaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var resposta = await service.RemoverSuspensaoAsync(
                        usuarioId,
                        user.ObterIdUsuarioObrigatorio(),
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("ModeradorPolicy")
            .WithName("RemoverSuspensaoUsuario")
            .WithSummary("Encerra antes do prazo a penalidade de um jogador")
            .Produces<SituacaoUsuarioModeracaoResponseDto>(200)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        // ---------- Somente Admin ----------

        group
            .MapPost(
                "/usuarios/{usuarioId:int}/banir",
                async (
                    int usuarioId,
                    MotivoModeracaoRequestDto request,
                    ClaimsPrincipal user,
                    IModeracaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.BanirUsuarioAsync(
                        usuarioId,
                        user.ObterIdUsuarioObrigatorio(),
                        request,
                        cancellationToken
                    );
                    return TypedResults.NoContent();
                }
            )
            .RequireAuthorization("AdminPolicy")
            .WithName("BanirUsuario")
            .WithSummary(
                "Bane o jogador: exclui a conta e bloqueia o e-mail para novos cadastros (exclusivo Admin)"
            )
            .Produces(204)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        group
            .MapPost(
                "/usuarios/{usuarioId:int}/rebaixar",
                async (
                    int usuarioId,
                    ClaimsPrincipal user,
                    IModeracaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    await service.RebaixarModeradorAsync(
                        usuarioId,
                        user.ObterIdUsuarioObrigatorio(),
                        cancellationToken
                    );
                    return TypedResults.NoContent();
                }
            )
            .RequireAuthorization("AdminPolicy")
            .WithName("RebaixarModerador")
            .WithSummary("Tira um jogador da moderação (exclusivo Admin)")
            .Produces(204)
            .ProducesProblem(400)
            .ProducesProblem(401)
            .ProducesProblem(403)
            .ProducesProblem(404);

        group
            .MapGet(
                "/moderadores",
                async (
                    ClaimsPrincipal user,
                    IModeracaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var resposta = await service.ListarModeradoresAsync(
                        user.ObterIdUsuarioObrigatorio(),
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("AdminPolicy")
            .WithName("ListarModeradores")
            .WithSummary(
                "Lista os moderadores ativos e quantas ações cada um já registrou (exclusivo Admin)"
            )
            .Produces<IReadOnlyList<ModeradorResponseDto>>(200)
            .ProducesProblem(401)
            .ProducesProblem(403);

        group
            .MapGet(
                "/historico",
                async (
                    int? limite,
                    int? usuarioId,
                    ClaimsPrincipal user,
                    IModeracaoService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var resposta = await service.ListarHistoricoAsync(
                        user.ObterIdUsuarioObrigatorio(),
                        limite ?? 50,
                        usuarioId,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .RequireAuthorization("AdminPolicy")
            .WithName("ListarHistoricoModeracao")
            .WithSummary(
                "Histórico das ações de moderação, mais recentes primeiro (exclusivo Admin)"
            )
            .Produces<IReadOnlyList<AcaoModeracaoResponseDto>>(200)
            .ProducesProblem(401)
            .ProducesProblem(403);
    }
}
