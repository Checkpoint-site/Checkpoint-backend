using Application.Dtos.Catalogo.Limpeza;
using Application.Interfaces;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;

namespace Application.Services;

public class LimpezaCatalogoService(
    ILimpezaCatalogoRepository repository,
    ISteamClassificacaoAppService classificacaoAppService
) : ILimpezaCatalogoService
{
    public const string TipoJogo = "game";
    private const int TentativasPorApp = 3;

    /// <summary>Espera após uma falha da Steam (normalmente limite de requisições) antes de tentar de novo.</summary>
    public TimeSpan EsperaAposFalha { get; init; } = TimeSpan.FromSeconds(30);

    public async Task<RelatorioVerificacaoCatalogoResponseDto> VerificarAsync(
        VerificarCatalogoRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var naoJogos = new List<ItemNaoJogoResponseDto>();
        var falhas = new List<int>();
        var analisados = 0;
        var cursor = 0;

        while (true)
        {
            var lote = await repository.ListarLoteAsync(
                cursor,
                request.TamanhoLote,
                cancellationToken
            );
            if (lote.Count == 0)
            {
                break;
            }

            foreach (var jogo in lote)
            {
                cursor = jogo.IdJogo;

                if (analisados > 0 && request.AtrasoEntreConsultas > TimeSpan.Zero)
                {
                    await Task.Delay(request.AtrasoEntreConsultas, cancellationToken);
                }

                analisados++;
                var (consultou, tipo) = await ConsultarTipoComRetentativasAsync(
                    jogo.SteamAppId,
                    cancellationToken
                );

                if (!consultou)
                {
                    falhas.Add(jogo.SteamAppId);
                }
                else if (tipo is not null && !EhJogo(tipo))
                {
                    naoJogos.Add(
                        new ItemNaoJogoResponseDto
                        {
                            SteamAppId = jogo.SteamAppId,
                            Nome = jogo.Nome,
                            Tipo = tipo,
                            PossuiVinculos = await repository.PossuiVinculosAsync(
                                jogo.IdJogo,
                                cancellationToken
                            ),
                        }
                    );
                }

                request.Progresso?.Report(
                    new ProgressoVerificacaoCatalogoDto
                    {
                        Analisados = analisados,
                        NaoJogosEncontrados = naoJogos.Count,
                        UltimoJogo = jogo.Nome,
                    }
                );
            }
        }

        return new RelatorioVerificacaoCatalogoResponseDto
        {
            Analisados = analisados,
            NaoJogos = naoJogos,
            FalhasConsulta = falhas,
        };
    }

    public async Task<ResultadoRemocaoCatalogoResponseDto> RemoverNaoJogosAsync(
        IReadOnlyList<int> steamAppIds,
        CancellationToken cancellationToken = default
    )
    {
        var removidos = new List<int>();
        var mantidos = new List<int>();
        var ignorados = new List<int>();
        var naoEncontrados = new List<int>();
        var falhas = new List<int>();

        foreach (var steamAppId in steamAppIds.Distinct())
        {
            var jogo = await repository.ObterPorSteamAppIdAsync(steamAppId, cancellationToken);
            if (jogo is null)
            {
                naoEncontrados.Add(steamAppId);
                continue;
            }

            // Nunca remove com base só na lista recebida: confirma o tipo na Steam de novo.
            var (consultou, tipo) = await ConsultarTipoComRetentativasAsync(
                steamAppId,
                cancellationToken
            );
            if (!consultou)
            {
                falhas.Add(steamAppId);
                continue;
            }

            if (tipo is null || EhJogo(tipo))
            {
                ignorados.Add(steamAppId);
                continue;
            }

            var resultado = await repository.RemoverSeSemVinculosAsync(
                jogo.IdJogo,
                cancellationToken
            );
            switch (resultado)
            {
                case ResultadoRemocaoJogo.Removido:
                    removidos.Add(steamAppId);
                    break;
                case ResultadoRemocaoJogo.PossuiVinculos:
                    mantidos.Add(steamAppId);
                    break;
                default:
                    naoEncontrados.Add(steamAppId);
                    break;
            }
        }

        return new ResultadoRemocaoCatalogoResponseDto
        {
            Removidos = removidos,
            MantidosPorVinculos = mantidos,
            IgnoradosPorSerJogo = ignorados,
            NaoEncontrados = naoEncontrados,
            FalhasConsulta = falhas,
        };
    }

    private static bool EhJogo(string tipo) =>
        tipo.Equals(TipoJogo, StringComparison.OrdinalIgnoreCase);

    private async Task<(bool Consultou, string? Tipo)> ConsultarTipoComRetentativasAsync(
        int steamAppId,
        CancellationToken cancellationToken
    )
    {
        for (var tentativa = 1; tentativa <= TentativasPorApp; tentativa++)
        {
            try
            {
                return (
                    true,
                    await classificacaoAppService.ObterTipoAppAsync(steamAppId, cancellationToken)
                );
            }
            catch (IntegrationException) when (tentativa < TentativasPorApp)
            {
                // Provável limite de requisições da Steam (429): espera e tenta de novo.
                await Task.Delay(EsperaAposFalha, cancellationToken);
            }
            catch (IntegrationException)
            {
                return (false, null);
            }
        }

        return (false, null);
    }
}
