using System.Security.Claims;
using Api.Extension;
using Application.Dtos.Conta.Requests;
using Application.Dtos.Conta.Responses;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints.Conta;

public static class ContaEndpoint
{
    public static void MapContaEndpoint(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/conta")
            .WithTags("Configurações da Conta")
            .RequireAuthorization();

        group
            .MapPut(
                "/senha",
                async (
                    AlterarSenhaRequestDto request,
                    ClaimsPrincipal user,
                    IContaService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    await service.AlterarSenhaAsync(idUsuario, request, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .WithName("AlterarSenha")
            .WithSummary("Altera a senha do jogador autenticado")
            .WithDescription("Exige a senha atual e a nova senha (mínimo de 6 caracteres).")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group
            .MapPost(
                "/email/solicitar-codigo",
                async (
                    SolicitarTrocaEmailRequestDto request,
                    ClaimsPrincipal user,
                    IContaService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.SolicitarTrocaEmailAsync(
                        idUsuario,
                        request,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .WithName("SolicitarTrocaEmail")
            .WithSummary("Inicia a troca de e-mail enviando um código ao novo endereço")
            .WithDescription(
                "Confere a senha atual, verifica se o novo e-mail está livre e envia um código de 6 dígitos para ele."
            )
            .Produces<SolicitarTrocaEmailResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group
            .MapPut(
                "/email",
                async (
                    ConfirmarTrocaEmailRequestDto request,
                    ClaimsPrincipal user,
                    IContaService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    var resposta = await service.ConfirmarTrocaEmailAsync(
                        idUsuario,
                        request,
                        cancellationToken
                    );
                    return TypedResults.Ok(resposta);
                }
            )
            .WithName("ConfirmarTrocaEmail")
            .WithSummary("Confirma a troca de e-mail com o código recebido")
            .WithDescription(
                "Valida o código enviado ao novo e-mail, troca o e-mail da conta e devolve um novo token JWT."
            )
            .Produces<TrocaEmailResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group
            .MapDelete(
                "",
                async (
                    [FromBody] ExcluirContaRequestDto request,
                    ClaimsPrincipal user,
                    IContaService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var idUsuario = user.ObterIdUsuarioObrigatorio();
                    await service.ExcluirContaAsync(idUsuario, request, cancellationToken);
                    return TypedResults.NoContent();
                }
            )
            .WithName("ExcluirConta")
            .WithSummary("Exclui a conta do jogador autenticado")
            .WithDescription(
                "Confere a senha e marca a conta como excluída. Ela deixa de ser acessível e o e-mail fica livre para um novo cadastro."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
