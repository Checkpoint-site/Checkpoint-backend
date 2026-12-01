using Domain.Dtos.Recomendacao.Respost;
using Domain.Enum;

namespace Application.Utils;

/// <summary>
/// Converte o que o usuário fez com um jogo em um peso implícito de preferência.
/// Positivo = gostou / tem interesse; negativo = não curtiu (abandonou ou deu nota baixa).
/// A nota é centrada na média do próprio usuário: quem dá 5 pra tudo não "grita" mais alto que um crítico exigente.
/// </summary>
public static class PesoInteracaoUtil
{
    public const double PesoMinimo = -5.0;
    public const double PesoMaximo = 8.0;

    public static double Calcular(InteracaoUsuarioJogoRespostDto interacao, double mediaNotasUsuario)
    {
        double peso = 0.0;

        if (interacao.Favorito)
        {
            peso += 4.0;
        }

        peso += interacao.Status switch
        {
            StatusJornada.Zerado => 2.0,
            StatusJornada.Jogando => 1.5,
            StatusJornada.Abandonado => -2.0,
            _ => 0.0
        };

        if (interacao.Jogado && interacao.Status is null)
        {
            peso += 1.0;
        }

        if (interacao.PretendeJogar && interacao.Status is null or StatusJornada.QueroJogar)
        {
            peso += 1.0;
        }

        if (interacao.Nota is { } nota && nota > 0)
        {
            peso += 0.5 + ((nota - mediaNotasUsuario) * 1.5);
        }

        return Math.Clamp(peso, PesoMinimo, PesoMaximo);
    }

    public static double CalcularMediaNotas(IEnumerable<InteracaoUsuarioJogoRespostDto> interacoesUsuario)
    {
        var notas = interacoesUsuario
            .Where(i => i.Nota is > 0)
            .Select(i => i.Nota!.Value)
            .ToList();

        return notas.Count > 0 ? notas.Average() : 3.0;
    }
}
