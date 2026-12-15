using Application.Interfaces;

namespace Api.Comandos;

/// <summary>
/// Comando de manutenção: apaga notas de diário que sobraram de reviews já apagadas e
/// recalcula as médias.
///   dotnet run --project Api -- corrigir-notas-orfas            (só lista)
///   dotnet run --project Api -- corrigir-notas-orfas --aplicar  (apaga e recalcula)
/// </summary>
public static class CorrecaoNotasComando
{
    public const string Nome = "corrigir-notas-orfas";

    public static bool FoiSolicitado(string[] args) =>
        args.Length > 0 && args[0].Equals(Nome, StringComparison.OrdinalIgnoreCase);

    public static async Task<int> ExecutarAsync(IServiceProvider services, string[] args)
    {
        using var scope = services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<ICorrecaoNotasService>();
        var aplicar = args.Any(a => a.Equals("--aplicar", StringComparison.OrdinalIgnoreCase));

        var orfas = await service.ListarNotasOrfasAsync();
        Console.WriteLine($"Notas de reviews já apagadas: {orfas.Count}");
        foreach (var nota in orfas)
        {
            Console.WriteLine(
                $"  usuário {nota.IdUsuario, -6} {nota.NomeUsuario, -24} jogo {nota.IdJogo, -6} {nota.NomeJogo, -36} nota {nota.Nota:0.0}"
            );
        }

        if (orfas.Count == 0)
        {
            return 0;
        }

        if (!aplicar)
        {
            Console.WriteLine();
            Console.WriteLine("Nada foi alterado. Para apagar essas notas e recalcular as médias:");
            Console.WriteLine($"  dotnet run --project Api -- {Nome} --aplicar");
            return 0;
        }

        var corrigidas = await service.CorrigirAsync();
        Console.WriteLine($"Notas apagadas e médias recalculadas: {corrigidas}");
        return 0;
    }
}
