using Application.Dtos.Estantes.Responses;
using Application.Dtos.Notificacoes.Responses;
using Application.Interfaces;
using Application.Utils;
using Domain.Dtos.Notificacoes.Commands;
using Domain.Dtos.Notificacoes.Respost;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;

namespace Application.Services;

public class NotificacaoService(
    INotificacaoRepository notificacaoRepository,
    IEstanteService? estanteService = null
) : INotificacaoService
{
    public async Task<ResumoNotificacoesResponseDto> ObterMinhasNotificacoesAsync(
        int idUsuario,
        bool apenasNaoLidas = false,
        int limite = 30,
        bool incluirPromocoes = true,
        CancellationToken cancellationToken = default
    )
    {
        if (limite <= 0 || limite > 100)
        {
            throw new ValidationException("O limite de notificações deve estar entre 1 e 100.");
        }

        var itens = await notificacaoRepository.ListarPorUsuarioAsync(
            idUsuario,
            apenasNaoLidas,
            limite,
            cancellationToken
        );

        var totalNaoLidas = await notificacaoRepository.ContarNaoLidasAsync(
            idUsuario,
            cancellationToken
        );

        bool notificacoesPromocaoAtivas = false;
        IReadOnlyList<PromocaoJogoEstanteResponseDto> promocoes = [];

        if (incluirPromocoes && estanteService is not null)
        {
            try
            {
                var respostaPromocoes = await estanteService.ObterPromocoesPretendeJogarAsync(
                    idUsuario,
                    cancellationToken
                );

                notificacoesPromocaoAtivas = respostaPromocoes.NotificacoesAtivas;
                promocoes = respostaPromocoes.JogosEmPromocao;
            }
            catch
            {
                // Falha na consulta externa da Steam/Redis não deve impedir notificações sociais
                promocoes = [];
            }
        }

        return new ResumoNotificacoesResponseDto
        {
            TotalNaoLidas = totalNaoLidas,
            NotificacoesPromocaoAtivas = notificacoesPromocaoAtivas,
            Itens = itens.Select(Mapear).ToList(),
            Promocoes = promocoes,
        };
    }

    public async Task<ContadorNotificacoesResponseDto> ContarNaoLidasAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        var total = await notificacaoRepository.ContarNaoLidasAsync(idUsuario, cancellationToken);
        return new ContadorNotificacoesResponseDto { TotalNaoLidas = total };
    }

    public async Task<NotificacaoResponseDto> MarcarComoLidaAsync(
        int idNotificacao,
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        if (idNotificacao <= 0)
        {
            throw new ValidationException("O identificador da notificação deve ser positivo.");
        }

        var atualizada = await notificacaoRepository.MarcarComoLidaAsync(
            idNotificacao,
            idUsuario,
            cancellationToken
        ) ?? throw new NotFoundException("Notificação não encontrada.");

        return Mapear(atualizada);
    }

    public async Task<MarcarTodasLidasResponseDto> MarcarTodasComoLidasAsync(
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        var marcadas = await notificacaoRepository.MarcarTodasComoLidasAsync(
            idUsuario,
            cancellationToken
        );
        return new MarcarTodasLidasResponseDto { QuantidadeMarcadas = marcadas };
    }

    public async Task ExcluirAsync(
        int idNotificacao,
        int idUsuario,
        CancellationToken cancellationToken = default
    )
    {
        if (idNotificacao <= 0)
        {
            throw new ValidationException("O identificador da notificação deve ser positivo.");
        }

        var removida = await notificacaoRepository.ExcluirAsync(
            idNotificacao,
            idUsuario,
            cancellationToken
        );
        if (!removida)
        {
            throw new NotFoundException("Notificação não encontrada.");
        }
    }

    public async Task NotificarCurtidaPostAsync(
        int idUsuarioAutorPost,
        int idUsuarioQueCurtiu,
        int idPost,
        string? tituloPost,
        CancellationToken cancellationToken = default
    )
    {
        if (idUsuarioAutorPost <= 0 || idUsuarioAutorPost == idUsuarioQueCurtiu)
        {
            return;
        }

        var nomeOrigem = await ResolverNomeUsuarioAsync(
            idUsuarioQueCurtiu,
            null,
            cancellationToken
        );
        var tituloNormalizado = LimitarTexto(tituloPost, 90, "sua review");

        await notificacaoRepository.CriarAsync(
            new CriarNotificacaoCommandDto
            {
                IdUsuarioDestino = idUsuarioAutorPost,
                IdUsuarioOrigem = idUsuarioQueCurtiu,
                Tipo = TipoNotificacao.CurtidaPost,
                Titulo = "Nova curtida na sua review",
                Mensagem = $"{nomeOrigem} curtiu sua review \"{tituloNormalizado}\".",
                LinkDestino = $"/review/{idPost}",
                IdReferencia = idPost,
            },
            cancellationToken
        );
    }

    public async Task NotificarComentarioPostAsync(
        int idUsuarioAutorPost,
        int idUsuarioQueComentou,
        int idPost,
        string? nomeAutorComentario,
        string? tituloPost,
        string trechoComentario,
        CancellationToken cancellationToken = default
    )
    {
        if (idUsuarioAutorPost <= 0 || idUsuarioAutorPost == idUsuarioQueComentou)
        {
            return;
        }

        var nomeOrigem = await ResolverNomeUsuarioAsync(
            idUsuarioQueComentou,
            nomeAutorComentario,
            cancellationToken
        );
        var tituloNormalizado = LimitarTexto(tituloPost, 70, "sua review");
        var resumoComentario = LimitarTexto(trechoComentario, 140, string.Empty);

        var mensagem = string.IsNullOrEmpty(resumoComentario)
            ? $"{nomeOrigem} comentou na sua review \"{tituloNormalizado}\"."
            : $"{nomeOrigem} comentou em \"{tituloNormalizado}\": \"{resumoComentario}\"";

        await notificacaoRepository.CriarAsync(
            new CriarNotificacaoCommandDto
            {
                IdUsuarioDestino = idUsuarioAutorPost,
                IdUsuarioOrigem = idUsuarioQueComentou,
                Tipo = TipoNotificacao.ComentarioPost,
                Titulo = "Novo comentário na sua review",
                Mensagem = mensagem,
                LinkDestino = $"/review/{idPost}",
                IdReferencia = idPost,
            },
            cancellationToken
        );
    }

    public async Task NotificarCurtidaComentarioAsync(
        int idUsuarioAutorComentario,
        int idUsuarioQueCurtiu,
        int idPost,
        int idComentario,
        string? trechoComentario,
        CancellationToken cancellationToken = default
    )
    {
        if (idUsuarioAutorComentario <= 0 || idUsuarioAutorComentario == idUsuarioQueCurtiu)
        {
            return;
        }

        var nomeOrigem = await ResolverNomeUsuarioAsync(
            idUsuarioQueCurtiu,
            null,
            cancellationToken
        );
        var resumo = LimitarTexto(trechoComentario, 100, string.Empty);
        var mensagem = string.IsNullOrEmpty(resumo)
            ? $"{nomeOrigem} curtiu seu comentário."
            : $"{nomeOrigem} curtiu seu comentário: \"{resumo}\"";

        await notificacaoRepository.CriarAsync(
            new CriarNotificacaoCommandDto
            {
                IdUsuarioDestino = idUsuarioAutorComentario,
                IdUsuarioOrigem = idUsuarioQueCurtiu,
                Tipo = TipoNotificacao.CurtidaComentario,
                Titulo = "Curtida no seu comentário",
                Mensagem = mensagem,
                LinkDestino = $"/review/{idPost}",
                IdReferencia = idComentario,
            },
            cancellationToken
        );
    }

    public async Task NotificarNovaSolicitacaoModeradorAsync(
        int idSolicitacao,
        int idUsuarioSolicitante,
        string? nomeSolicitante,
        CancellationToken cancellationToken = default
    )
    {
        var idsDestinatarios = await notificacaoRepository.ListarIdsModeradoresEAdminsAtivosAsync(
            excluirUsuarioId: idUsuarioSolicitante,
            cancellationToken
        );

        if (idsDestinatarios.Count == 0)
        {
            return;
        }

        var nome = await ResolverNomeUsuarioAsync(
            idUsuarioSolicitante,
            nomeSolicitante,
            cancellationToken
        );
        var comandos = idsDestinatarios.Select(idDestino => new CriarNotificacaoCommandDto
        {
            IdUsuarioDestino = idDestino,
            IdUsuarioOrigem = idUsuarioSolicitante,
            Tipo = TipoNotificacao.NovaSolicitacaoModerador,
            Titulo = "Nova solicitação de moderação",
            Mensagem = $"{nome} solicitou acesso para se tornar moderador da comunidade.",
            LinkDestino = "/configuracoes",
            IdReferencia = idSolicitacao,
        });

        await notificacaoRepository.CriarEmLoteAsync(comandos, cancellationToken);
    }

    public async Task NotificarStatusSolicitacaoModeradorAsync(
        int idSolicitacao,
        int idUsuarioSolicitante,
        int idAvaliador,
        string? nomeAvaliador,
        StatusSolicitacaoModerador novoStatus,
        string? motivoRecusa = null,
        CancellationToken cancellationToken = default
    )
    {
        if (idUsuarioSolicitante <= 0 || idUsuarioSolicitante == idAvaliador)
        {
            return;
        }

        var nome = await ResolverNomeUsuarioAsync(idAvaliador, nomeAvaliador, cancellationToken);

        var (tipo, titulo, mensagem) = novoStatus switch
        {
            StatusSolicitacaoModerador.AguardandoSegundaAprovacao => (
                TipoNotificacao.SolicitacaoModeradorPrimeiraAprovacao,
                "1ª aprovação na sua solicitação",
                $"{nome} aprovou seu pedido de moderação. Agora falta apenas mais uma aprovação."
            ),
            StatusSolicitacaoModerador.Aprovada => (
                TipoNotificacao.SolicitacaoModeradorAprovada,
                "Você agora é Moderador!",
                $"Parabéns! Sua solicitação foi aprovada por {nome}. Entre novamente para ativar o painel de moderação."
            ),
            StatusSolicitacaoModerador.Recusada => (
                TipoNotificacao.SolicitacaoModeradorRecusada,
                "Solicitação de moderação recusada",
                string.IsNullOrWhiteSpace(motivoRecusa)
                    ? "Sua solicitação para moderador não foi aprovada desta vez."
                    : $"Sua solicitação foi recusada. Motivo: {LimitarTexto(motivoRecusa, 220, string.Empty)}"
            ),
            _ => (
                TipoNotificacao.SolicitacaoModeradorPrimeiraAprovacao,
                string.Empty,
                string.Empty
            ),
        };

        if (string.IsNullOrEmpty(titulo))
        {
            return;
        }

        await notificacaoRepository.CriarAsync(
            new CriarNotificacaoCommandDto
            {
                IdUsuarioDestino = idUsuarioSolicitante,
                IdUsuarioOrigem = idAvaliador,
                Tipo = tipo,
                Titulo = titulo,
                Mensagem = mensagem,
                LinkDestino = "/configuracoes",
                IdReferencia = idSolicitacao,
            },
            cancellationToken
        );
    }

    public async Task NotificarRebaixamentoModeradorAsync(
        int idUsuarioAlvo,
        int idAdmin,
        CancellationToken cancellationToken = default
    )
    {
        if (idUsuarioAlvo <= 0 || idUsuarioAlvo == idAdmin)
        {
            return;
        }

        await notificacaoRepository.CriarAsync(
            new CriarNotificacaoCommandDto
            {
                IdUsuarioDestino = idUsuarioAlvo,
                IdUsuarioOrigem = idAdmin,
                Tipo = TipoNotificacao.ModeradorRebaixado,
                Titulo = "Alteração no seu perfil",
                Mensagem = "Suas permissões de moderador foram removidas por um administrador.",
                LinkDestino = "/configuracoes",
                IdReferencia = idUsuarioAlvo,
            },
            cancellationToken
        );
    }

    public async Task NotificarNovoSeguidorAsync(
        int idUsuarioSeguido,
        int idUsuarioSeguidor,
        CancellationToken cancellationToken = default
    )
    {
        if (idUsuarioSeguido <= 0 || idUsuarioSeguido == idUsuarioSeguidor)
        {
            return;
        }

        var nomeOrigem = await ResolverNomeUsuarioAsync(idUsuarioSeguidor, null, cancellationToken);

        await notificacaoRepository.CriarAsync(
            new CriarNotificacaoCommandDto
            {
                IdUsuarioDestino = idUsuarioSeguido,
                IdUsuarioOrigem = idUsuarioSeguidor,
                Tipo = TipoNotificacao.NovoSeguidor,
                Titulo = "Novo seguidor",
                Mensagem = $"{nomeOrigem} começou a seguir você.",
                LinkDestino = $"/perfil/{idUsuarioSeguidor}",
                IdReferencia = idUsuarioSeguidor,
            },
            cancellationToken
        );
    }

    public async Task NotificarSpoilerAlteradoPostAsync(
        int idUsuarioAutorPost,
        int idAvaliador,
        int idPost,
        string? tituloPost,
        bool temSpoiler,
        CancellationToken cancellationToken = default
    )
    {
        if (idUsuarioAutorPost <= 0 || idUsuarioAutorPost == idAvaliador)
        {
            return;
        }

        var tituloNormalizado = LimitarTexto(tituloPost, 90, "sua review");
        var acao = temSpoiler ? "marcou aviso de spoiler" : "removeu o aviso de spoiler";

        await notificacaoRepository.CriarAsync(
            new CriarNotificacaoCommandDto
            {
                IdUsuarioDestino = idUsuarioAutorPost,
                IdUsuarioOrigem = idAvaliador,
                Tipo = TipoNotificacao.SpoilerAlteradoNoPost,
                Titulo = "Moderação de spoiler na sua review",
                Mensagem = $"Um moderador {acao} na sua review \"{tituloNormalizado}\".",
                LinkDestino = $"/review/{idPost}",
                IdReferencia = idPost,
            },
            cancellationToken
        );
    }

    private async Task<string> ResolverNomeUsuarioAsync(
        int idUsuario,
        string? nomeInformado,
        CancellationToken cancellationToken
    )
    {
        if (!string.IsNullOrWhiteSpace(nomeInformado))
        {
            return nomeInformado.Trim();
        }

        var nome = await notificacaoRepository.ObterNomeUsuarioAsync(idUsuario, cancellationToken);
        return string.IsNullOrWhiteSpace(nome) ? "Alguém da comunidade" : nome.Trim();
    }

    private static string LimitarTexto(string? texto, int maxLength, string fallback)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return fallback;
        }

        var limpo = texto.Trim();
        if (limpo.Length <= maxLength)
        {
            return limpo;
        }

        return $"{limpo[..(maxLength - 1)].TrimEnd()}…";
    }

    private static NotificacaoResponseDto Mapear(NotificacaoRespostDto dto) =>
        new()
        {
            IdNotificacao = dto.IdNotificacao,
            Tipo = dto.Tipo.ToString(),
            Titulo = dto.Titulo,
            Mensagem = dto.Mensagem,
            LinkDestino = dto.LinkDestino,
            IdReferencia = dto.IdReferencia,
            Lida = dto.Lida,
            TempoAtras = FormatadorComunidadeUtil.FormatarTempoAtras(dto.DataCriacao),
            DataCriacao = dto.DataCriacao,
            DataLeitura = dto.DataLeitura,
            IdUsuarioOrigem = dto.IdUsuarioOrigem,
            NomeUsuarioOrigem = dto.NomeUsuarioOrigem,
            FotoPerfilUsuarioOrigem = dto.FotoPerfilUsuarioOrigem,
        };
}
