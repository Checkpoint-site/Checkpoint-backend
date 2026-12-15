using Domain.Enum;

namespace Application.Utils;

public static class GeneroExibicaoUtil
{
    public static string Nome(Generos genero) =>
        genero switch
        {
            Generos.Acao => "Ação",
            Generos.Estrategia => "Estratégia",
            Generos.Rpg => "RPG",
            Generos.Casual => "Casual",
            Generos.Corrida => "Corrida",
            Generos.Esportes => "Esportes",
            Generos.Indie => "Indie",
            Generos.Aventura => "Aventura",
            Generos.Simulacao => "Simulação",
            Generos.MassivoMultiplayer => "MMO & Co-op",
            Generos.GratuitoParaJogar => "Gratuitos",
            Generos.AcessoAntecipado => "Acesso Antecipado",
            _ => genero.ToString(),
        };
}
