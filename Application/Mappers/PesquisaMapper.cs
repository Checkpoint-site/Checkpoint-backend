using Application.Dtos.Pesquisa.Responses;
using Domain.Dtos.Pesquisa.Respost;

namespace Application.Mappers;

public static class PesquisaMapper
{
    public static JogoPesquisaResponseDto ParaResponse(this JogoPesquisaRespostDto jogo) =>
        new()
        {
            IdJogo = jogo.IdJogo,
            SteamAppId = jogo.SteamAppId,
            Nome = jogo.Nome,
            Imagem = jogo.Imagem,
            Desenvolvedora = jogo.Desenvolvedora,
            AnoLancamento = jogo.AnoLancamento,
            MediaFogueiras = Math.Round(jogo.MediaFogueiras, 1),
            TotalAvaliacoes = jogo.TotalAvaliacoes,
        };

    public static UsuarioPesquisaResponseDto ParaResponse(this UsuarioPesquisaRespostDto usuario) =>
        new()
        {
            IdUsuario = usuario.IdUsuario,
            Codigo = usuario.CodigoPublico,
            Nome = usuario.Nome,
            FotoPerfil = usuario.FotoPerfil,
            BiografiaGamer = usuario.BiografiaGamer,
            QuantidadeSeguidores = usuario.QuantidadeSeguidores,
        };
}
