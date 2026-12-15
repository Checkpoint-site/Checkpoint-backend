using Application.Dtos.Pesquisa.Requests;
using Application.Dtos.Pesquisa.Responses;
using Application.Interfaces;

namespace Api.Endpoints.Pesquisa;

public static class PesquisaEndpoint
{
    public static void MapPesquisaEndpoint(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/pesquisa").WithTags("Pesquisa");

        group
            .MapGet(
                "/",
                async (
                    string termo,
                    string? tipo,
                    int? limite,
                    IPesquisaService service,
                    CancellationToken cancellationToken
                ) =>
                {
                    var request = new PesquisarRequestDto
                    {
                        Termo = termo,
                        Tipo = tipo,
                        Limite = limite,
                    };

                    var resposta = await service.PesquisarAsync(request, cancellationToken);
                    return TypedResults.Ok(resposta);
                }
            )
            .AllowAnonymous()
            .WithName("PesquisarJogosEUsuarios")
            .WithSummary("Pesquisa global de jogos e jogadores pelo nome")
            .WithDescription(
                "Busca no banco local jogos e usuários cujo nome contenha o termo informado. O parâmetro 'tipo' aceita 'todos' (padrão), 'jogos' ou 'usuarios'."
            )
            .Produces<PesquisaResponseDto>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }
}
