using System.Text.Json;
using Application.Dtos.Catalogo.Limpeza;
using Application.Interfaces;

namespace Api.Comandos;

/// <summary>
/// Comando de manutenção: remove do catálogo apps salvos que não são jogos (DLC, trilha sonora...).
///   dotnet run --project Api -- limpar-catalogo [--relatorio caminho.json] [--atraso-ms 1600]
///   dotnet run --project Api -- limpar-catalogo --aplicar 598190,3928720
/// Sem --aplicar, apenas verifica e lista (nada é apagado).
/// </summary>
public static class LimpezaCatalogoComando
{
    public const string Nome = "limpar-catalogo";

    private static readonly JsonSerializerOptions OpcoesJson = new() { WriteIndented = true };

    public static bool FoiSolicitado(string[] args) =>
        args.Length > 0 && args[0].Equals(Nome, StringComparison.OrdinalIgnoreCase);

    public static async Task<int> ExecutarAsync(IServiceProvider services, string[] args)
    {
        using var scope = services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ILimpezaCatalogoService>();

        var idsParaAplicar = ObterValor(args, "--aplicar");
        if (idsParaAplicar is not null)
        {
            return await AplicarAsync(service, idsParaAplicar);
        }

        return await VerificarAsync(service, args);
    }

    private static async Task<int> VerificarAsync(ILimpezaCatalogoService service, string[] args)
    {
        var atrasoMs = int.TryParse(ObterValor(args, "--atraso-ms"), out var valor)
            ? Math.Max(0, valor)
            : 1600;
        var caminhoRelatorio = ObterValor(args, "--relatorio");

        Console.WriteLine(
            $"Verificando o tipo de cada jogo salvo na Steam (1 consulta a cada {atrasoMs} ms). Nada será apagado."
        );

        var relatorio = await service.VerificarAsync(
            new VerificarCatalogoRequestDto
            {
                AtrasoEntreConsultas = TimeSpan.FromMilliseconds(atrasoMs),
                Progresso = new ProgressoConsole(),
            }
        );

        Console.WriteLine();
        Console.WriteLine(
            $"Analisados: {relatorio.Analisados} | Não-jogos: {relatorio.NaoJogos.Count} | Falhas de consulta: {relatorio.FalhasConsulta.Count}"
        );

        foreach (var item in relatorio.NaoJogos)
        {
            var vinculo = item.PossuiVinculos ? "  [possui vínculos: será mantido]" : string.Empty;
            Console.WriteLine($"  {item.SteamAppId, -9} {item.Tipo, -8} {item.Nome}{vinculo}");
        }

        if (relatorio.FalhasConsulta.Count > 0)
        {
            Console.WriteLine(
                $"Falhas (não verificados): {string.Join(',', relatorio.FalhasConsulta)}"
            );
        }

        if (!string.IsNullOrWhiteSpace(caminhoRelatorio))
        {
            await File.WriteAllTextAsync(
                caminhoRelatorio,
                JsonSerializer.Serialize(relatorio, OpcoesJson)
            );
            Console.WriteLine($"Relatório salvo em {caminhoRelatorio}");
        }

        var removiveis = relatorio
            .NaoJogos.Where(i => !i.PossuiVinculos)
            .Select(i => i.SteamAppId)
            .ToList();
        if (removiveis.Count > 0)
        {
            Console.WriteLine();
            Console.WriteLine("Para remover os itens sem vínculos:");
            Console.WriteLine(
                $"  dotnet run --project Api -- {Nome} --aplicar {string.Join(',', removiveis)}"
            );
        }

        return 0;
    }

    private static async Task<int> AplicarAsync(ILimpezaCatalogoService service, string idsTexto)
    {
        var ids = idsTexto
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t => int.TryParse(t, out var id) ? id : 0)
            .Where(id => id > 0)
            .ToList();

        if (ids.Count == 0)
        {
            Console.Error.WriteLine("Informe os SteamAppIds separados por vírgula em --aplicar.");
            return 1;
        }

        Console.WriteLine($"Revalidando e removendo {ids.Count} app(s)...");
        var resultado = await service.RemoverNaoJogosAsync(ids);

        Console.WriteLine($"Removidos: {Formatar(resultado.Removidos)}");
        Console.WriteLine(
            $"Mantidos (possuem vínculos): {Formatar(resultado.MantidosPorVinculos)}"
        );
        Console.WriteLine(
            $"Ignorados (a Steam diz que é jogo): {Formatar(resultado.IgnoradosPorSerJogo)}"
        );
        Console.WriteLine($"Não encontrados no banco: {Formatar(resultado.NaoEncontrados)}");
        Console.WriteLine($"Falhas de consulta: {Formatar(resultado.FalhasConsulta)}");
        return resultado.FalhasConsulta.Count > 0 ? 2 : 0;
    }

    private static string Formatar(IReadOnlyList<int> ids) =>
        ids.Count == 0 ? "-" : string.Join(',', ids);

    private static string? ObterValor(string[] args, string chave)
    {
        var indice = Array.FindIndex(args, a =>
            a.Equals(chave, StringComparison.OrdinalIgnoreCase)
        );
        return indice >= 0 && indice + 1 < args.Length ? args[indice + 1] : null;
    }

    private sealed class ProgressoConsole : IProgress<ProgressoVerificacaoCatalogoDto>
    {
        public void Report(ProgressoVerificacaoCatalogoDto value)
        {
            if (value.Analisados % 25 == 0)
            {
                Console.WriteLine(
                    $"  ... {value.Analisados} analisados, {value.NaoJogosEncontrados} não-jogos (último: {value.UltimoJogo})"
                );
            }
        }
    }
}
