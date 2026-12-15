using Application.Dtos.Moderacao.Requests;
using Application.Dtos.Moderacao.Responses;
using Application.Interfaces;
using Application.Utils;
using Domain.Dtos.Notificacoes.Commands;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Model;

namespace Application.Services;

/// <summary>
/// Ações de moderação de conteúdo e de usuários. Cada ação fica registrada no histórico
/// e gera aviso para o jogador afetado e para os administradores.
/// </summary>
public class ModeracaoService(
    IModeracaoRepository repository,
    IPostService postService,
    IContaRepository contaRepository,
    IEmailBanidoRepository emailBanidoRepository
) : IModeracaoService
{
    public const int TamanhoMinimoMotivo = 5;
    public const int TamanhoMaximoMotivo = 500;
    public const int DuracaoMaximaSuspensaoHoras = 24 * 365;
    public const int LimiteMaximoHistorico = 200;

    private const string LinkPainelModeracao = "/configuracoes";

    // ---------- Conteúdo ----------

    public async Task RemoverPostAsync(
        int idPost,
        int idAtor,
        MotivoModeracaoRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var motivo = ValidarMotivo(request.Motivo);
        var ator = await ObterModeradorAtivoAsync(idAtor, cancellationToken);

        var post = await repository.ObterPostAsync(idPost, cancellationToken);
        if (post is null || post.PostDeletado)
        {
            throw new NotFoundException("Review não encontrada.");
        }

        var autor = await ObterAutorAsync(post.IdUsuario, cancellationToken);
        RegrasModeracaoUtil.GarantirPodeModerarConteudo(ator, autor);

        await postService.RemoverPorModeracaoAsync(idPost, cancellationToken);

        var titulo = Resumir(post.Titulo, 60, "sem título");
        var notificacoes = new List<CriarNotificacaoCommandDto>();
        if (autor.Id != ator.Id)
        {
            notificacoes.Add(
                new CriarNotificacaoCommandDto
                {
                    IdUsuarioDestino = autor.Id,
                    IdUsuarioOrigem = ator.Id,
                    Tipo = TipoNotificacao.PostRemovidoPorModeracao,
                    Titulo = "Sua review foi removida",
                    Mensagem =
                        $"Sua review \"{titulo}\" foi removida pela moderação. Motivo: {motivo}",
                    IdReferencia = post.IdPost,
                }
            );
        }

        await RegistrarAsync(
            ator,
            TipoAcaoModeracao.PostRemovido,
            $"removeu a review \"{titulo}\" de {autor.Nome}",
            motivo,
            notificacoes,
            alvo: autor,
            idPost: post.IdPost,
            cancellationToken: cancellationToken
        );
    }

    public async Task RemoverComentarioAsync(
        int idComentario,
        int idAtor,
        MotivoModeracaoRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var motivo = ValidarMotivo(request.Motivo);
        var ator = await ObterModeradorAtivoAsync(idAtor, cancellationToken);

        var comentario = await repository.ObterComentarioAsync(idComentario, cancellationToken);
        if (comentario is null || comentario.ComentarioDeletado)
        {
            throw new NotFoundException("Comentário não encontrado.");
        }

        var autor = await ObterAutorAsync(comentario.IdUsuario, cancellationToken);
        RegrasModeracaoUtil.GarantirPodeModerarConteudo(ator, autor);

        await postService.RemoverComentarioPorModeracaoAsync(idComentario, cancellationToken);

        var trecho = Resumir(comentario.Conteudo, 60, "comentário");
        var notificacoes = new List<CriarNotificacaoCommandDto>();
        if (autor.Id != ator.Id)
        {
            notificacoes.Add(
                new CriarNotificacaoCommandDto
                {
                    IdUsuarioDestino = autor.Id,
                    IdUsuarioOrigem = ator.Id,
                    Tipo = TipoNotificacao.ComentarioRemovidoPorModeracao,
                    Titulo = "Seu comentário foi removido",
                    Mensagem =
                        $"Seu comentário \"{trecho}\" foi removido pela moderação. Motivo: {motivo}",
                    LinkDestino = $"/review/{comentario.IdPost}",
                    IdReferencia = comentario.IdComentario,
                }
            );
        }

        await RegistrarAsync(
            ator,
            TipoAcaoModeracao.ComentarioRemovido,
            $"removeu o comentário \"{trecho}\" de {autor.Nome}",
            motivo,
            notificacoes,
            alvo: autor,
            idPost: comentario.IdPost,
            idComentario: comentario.IdComentario,
            linkAdmins: $"/review/{comentario.IdPost}",
            cancellationToken: cancellationToken
        );
    }

    public async Task<PostSpoilerResponseDto> AlterarSpoilerPostAsync(
        int idPost,
        int idAtor,
        AlterarSpoilerPostRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var ator = await ObterModeradorAtivoAsync(idAtor, cancellationToken);

        var post = await repository.ObterPostAsync(idPost, cancellationToken)
            ?? throw new NotFoundException("Post não encontrado.");

        var autor = await ObterAutorAsync(post.IdUsuario, cancellationToken);
        RegrasModeracaoUtil.GarantirPodeModerarConteudo(ator, autor);
        RegrasModeracaoUtil.AlterarMarcaSpoilerPost(post, request.TemSpoiler);

        var titulo = Resumir(post.Titulo, 60, "sem título");
        var descricao = post.TemSpoiler
            ? $"marcou como spoiler a review \"{titulo}\" de {autor.Nome}"
            : $"removeu o aviso de spoiler da review \"{titulo}\" de {autor.Nome}";
        var notificacoes = new List<CriarNotificacaoCommandDto>();
        if (autor.Id != ator.Id)
        {
            notificacoes.Add(
                new CriarNotificacaoCommandDto
                {
                    IdUsuarioDestino = autor.Id,
                    IdUsuarioOrigem = ator.Id,
                    Tipo = TipoNotificacao.SpoilerAlteradoNoPost,
                    Titulo = post.TemSpoiler
                        ? "Spoiler marcado na sua review"
                        : "Aviso de spoiler removido",
                    Mensagem = post.TemSpoiler
                        ? $"A moderação marcou sua review \"{titulo}\" como spoiler. Ela agora aparece censurada até o leitor escolher ver."
                        : $"A moderação removeu o aviso de spoiler da sua review \"{titulo}\".",
                    LinkDestino = $"/review/{post.IdPost}",
                    IdReferencia = post.IdPost,
                }
            );
        }

        await RegistrarAsync(
            ator,
            TipoAcaoModeracao.SpoilerPostAlterado,
            descricao,
            motivo: null,
            notificacoes,
            alvo: autor,
            idPost: post.IdPost,
            linkAdmins: $"/review/{post.IdPost}",
            cancellationToken: cancellationToken
        );

        return new PostSpoilerResponseDto
        {
            IdPost = post.IdPost,
            Titulo = post.Titulo,
            TemSpoiler = post.TemSpoiler,
        };
    }

    public async Task<ComentarioSpoilerResponseDto> AlterarSpoilerComentarioAsync(
        int idComentario,
        int idAtor,
        AlterarSpoilerComentarioRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var ator = await ObterModeradorAtivoAsync(idAtor, cancellationToken);

        var comentario = await repository.ObterComentarioAsync(idComentario, cancellationToken)
            ?? throw new NotFoundException("Comentário não encontrado.");

        var autor = await ObterAutorAsync(comentario.IdUsuario, cancellationToken);
        RegrasModeracaoUtil.GarantirPodeModerarConteudo(ator, autor);
        RegrasModeracaoUtil.AlterarMarcaSpoilerComentario(comentario, request.TemSpoiler);

        var trecho = Resumir(comentario.Conteudo, 60, "comentário");
        var descricao = comentario.TemSpoiler
            ? $"marcou como spoiler o comentário \"{trecho}\" de {autor.Nome}"
            : $"removeu o aviso de spoiler do comentário \"{trecho}\" de {autor.Nome}";
        var notificacoes = new List<CriarNotificacaoCommandDto>();
        if (autor.Id != ator.Id)
        {
            notificacoes.Add(
                new CriarNotificacaoCommandDto
                {
                    IdUsuarioDestino = autor.Id,
                    IdUsuarioOrigem = ator.Id,
                    Tipo = TipoNotificacao.SpoilerAlteradoNoComentario,
                    Titulo = comentario.TemSpoiler
                        ? "Spoiler marcado no seu comentário"
                        : "Aviso de spoiler removido",
                    Mensagem = comentario.TemSpoiler
                        ? $"A moderação marcou seu comentário \"{trecho}\" como spoiler."
                        : $"A moderação removeu o aviso de spoiler do seu comentário \"{trecho}\".",
                    LinkDestino = $"/review/{comentario.IdPost}",
                    IdReferencia = comentario.IdComentario,
                }
            );
        }

        await RegistrarAsync(
            ator,
            TipoAcaoModeracao.SpoilerComentarioAlterado,
            descricao,
            motivo: null,
            notificacoes,
            alvo: autor,
            idPost: comentario.IdPost,
            idComentario: comentario.IdComentario,
            linkAdmins: $"/review/{comentario.IdPost}",
            cancellationToken: cancellationToken
        );

        return new ComentarioSpoilerResponseDto
        {
            IdComentario = comentario.IdComentario,
            IdPost = comentario.IdPost,
            TemSpoiler = comentario.TemSpoiler,
        };
    }

    // ---------- Usuários ----------

    public async Task<SituacaoUsuarioModeracaoResponseDto> ObterSituacaoUsuarioAsync(
        int idUsuarioAlvo,
        int idAtor,
        CancellationToken cancellationToken = default
    )
    {
        var ator = await ObterModeradorAtivoAsync(idAtor, cancellationToken);
        var alvo = await ObterAlvoAsync(idUsuarioAlvo, cancellationToken);
        return MapearSituacao(ator, alvo);
    }

    public async Task<SituacaoUsuarioModeracaoResponseDto> SuspenderUsuarioAsync(
        int idUsuarioAlvo,
        int idAtor,
        SuspenderUsuarioRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var motivo = ValidarMotivo(request.Motivo);
        if (request.DuracaoHoras < 1 || request.DuracaoHoras > DuracaoMaximaSuspensaoHoras)
        {
            throw new ValidationException("A penalidade deve durar entre 1 hora e 365 dias.");
        }

        var ator = await ObterModeradorAtivoAsync(idAtor, cancellationToken);
        var alvo = await ObterAlvoAsync(idUsuarioAlvo, cancellationToken);
        RegrasModeracaoUtil.GarantirPodeModerarUsuario(ator, alvo);

        var agora = DateTime.UtcNow;
        alvo.SuspensoAte = agora.AddHours(request.DuracaoHoras);
        var duracao = DescreverDuracao(request.DuracaoHoras);
        var ate = FormatarDataHora(alvo.SuspensoAte.Value);

        var notificacoes = new List<CriarNotificacaoCommandDto>
        {
            new()
            {
                IdUsuarioDestino = alvo.Id,
                IdUsuarioOrigem = ator.Id,
                Tipo = TipoNotificacao.ContaSuspensa,
                Titulo = "Sua conta recebeu uma penalidade",
                Mensagem = $"Sua conta ficará suspensa por {duracao}, até {ate}. Motivo: {motivo}",
            },
        };

        await RegistrarAsync(
            ator,
            TipoAcaoModeracao.UsuarioSuspenso,
            $"suspendeu {alvo.Nome} por {duracao} (até {ate})",
            motivo,
            notificacoes,
            alvo: alvo,
            cancellationToken: cancellationToken
        );

        return MapearSituacao(ator, alvo);
    }

    public async Task<SituacaoUsuarioModeracaoResponseDto> RemoverSuspensaoAsync(
        int idUsuarioAlvo,
        int idAtor,
        CancellationToken cancellationToken = default
    )
    {
        var ator = await ObterModeradorAtivoAsync(idAtor, cancellationToken);
        var alvo = await ObterAlvoAsync(idUsuarioAlvo, cancellationToken);
        RegrasModeracaoUtil.GarantirPodeModerarUsuario(ator, alvo);

        if (!RegrasModeracaoUtil.UsuarioEstaSuspenso(alvo))
        {
            throw new ValidationException("Este jogador não está com nenhuma penalidade ativa.");
        }

        alvo.SuspensoAte = null;

        var notificacoes = new List<CriarNotificacaoCommandDto>
        {
            new()
            {
                IdUsuarioDestino = alvo.Id,
                IdUsuarioOrigem = ator.Id,
                Tipo = TipoNotificacao.SuspensaoRemovida,
                Titulo = "Penalidade encerrada",
                Mensagem =
                    "A moderação encerrou a penalidade da sua conta. Você já pode voltar a usar o Checkpoint.",
            },
        };

        await RegistrarAsync(
            ator,
            TipoAcaoModeracao.SuspensaoRemovida,
            $"encerrou a penalidade de {alvo.Nome}",
            motivo: null,
            notificacoes,
            alvo: alvo,
            cancellationToken: cancellationToken
        );

        return MapearSituacao(ator, alvo);
    }

    public async Task BanirUsuarioAsync(
        int idUsuarioAlvo,
        int idAdmin,
        MotivoModeracaoRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var motivo = ValidarMotivo(request.Motivo);
        var admin = await ObterAdminAtivoAsync(idAdmin, cancellationToken);
        var alvo = await ObterAlvoAsync(idUsuarioAlvo, cancellationToken);
        RegrasModeracaoUtil.GarantirPodeModerarUsuario(admin, alvo);

        var nomeAlvo = alvo.Nome;

        // O e-mail é bloqueado antes da exclusão: a exclusão troca o e-mail por um marcador.
        await emailBanidoRepository.BanirAsync(
            alvo.Email,
            alvo.Id,
            admin.Id,
            motivo,
            cancellationToken
        );
        await contaRepository.MarcarContaDeletadaAsync(alvo.Id, cancellationToken);

        await RegistrarAsync(
            admin,
            TipoAcaoModeracao.UsuarioBanido,
            $"baniu {nomeAlvo} (conta excluída e e-mail bloqueado)",
            motivo,
            [],
            alvo: alvo,
            cancellationToken: cancellationToken
        );
    }

    public async Task RebaixarModeradorAsync(
        int idUsuarioAlvo,
        int idAdmin,
        CancellationToken cancellationToken = default
    )
    {
        var admin = await ObterAdminAtivoAsync(idAdmin, cancellationToken);
        var alvo = await ObterAlvoAsync(idUsuarioAlvo, cancellationToken);
        RegrasModeracaoUtil.GarantirPodeModerarUsuario(admin, alvo);

        if (alvo.TipoPerfil != TipoPerfilUsuario.Moderador)
        {
            throw new ValidationException("O usuário informado não possui perfil de moderador.");
        }

        alvo.TipoPerfil = TipoPerfilUsuario.Regular;

        var solicitacaoAprovada = await repository.ObterUltimaSolicitacaoAprovadaAsync(
            alvo.Id,
            cancellationToken
        );
        if (solicitacaoAprovada is not null)
        {
            solicitacaoAprovada.Status = StatusSolicitacaoModerador.Revogada;
            solicitacaoAprovada.DataAtualizacao = DateTime.UtcNow;
        }

        var notificacoes = new List<CriarNotificacaoCommandDto>
        {
            new()
            {
                IdUsuarioDestino = alvo.Id,
                IdUsuarioOrigem = admin.Id,
                Tipo = TipoNotificacao.ModeradorRebaixado,
                Titulo = "Você não é mais moderador",
                Mensagem =
                    $"{admin.Nome} removeu seu acesso de moderação. Obrigado por ajudar a cuidar da comunidade!",
                LinkDestino = LinkPainelModeracao,
            },
        };

        await RegistrarAsync(
            admin,
            TipoAcaoModeracao.ModeradorRebaixado,
            $"tirou {alvo.Nome} da moderação",
            motivo: null,
            notificacoes,
            alvo: alvo,
            cancellationToken: cancellationToken
        );
    }

    public async Task<IReadOnlyList<AcaoModeracaoResponseDto>> ListarHistoricoAsync(
        int idAdmin,
        int limite = 50,
        int? idUsuarioAlvo = null,
        CancellationToken cancellationToken = default
    )
    {
        await ObterAdminAtivoAsync(idAdmin, cancellationToken);

        var acoes = await repository.ListarHistoricoAsync(
            Math.Clamp(limite, 1, LimiteMaximoHistorico),
            idUsuarioAlvo,
            cancellationToken
        );

        return acoes
            .Select(a => new AcaoModeracaoResponseDto
            {
                Id = a.Id,
                Tipo = a.Tipo.ToString(),
                IdModerador = a.IdModerador,
                NomeModerador = a.NomeModerador,
                PerfilModerador = a.PerfilModerador.ToString(),
                IdUsuarioAlvo = a.IdUsuarioAlvo,
                NomeUsuarioAlvo = a.NomeUsuarioAlvo,
                CodigoUsuarioAlvo = a.CodigoUsuarioAlvo,
                IdPost = a.IdPost,
                IdComentario = a.IdComentario,
                Motivo = a.Motivo,
                Descricao = a.Descricao,
                DataCriacao = a.DataCriacao,
            })
            .ToList();
    }

    public async Task<IReadOnlyList<ModeradorResponseDto>> ListarModeradoresAsync(
        int idAdmin,
        CancellationToken cancellationToken = default
    )
    {
        await ObterAdminAtivoAsync(idAdmin, cancellationToken);

        var moderadores = await repository.ListarModeradoresAsync(cancellationToken);
        return moderadores
            .Select(m => new ModeradorResponseDto
            {
                Id = m.Id,
                Nome = m.Nome,
                CodigoPublico = m.CodigoPublico,
                FotoPerfil = m.FotoPerfil,
                TotalAcoes = m.TotalAcoes,
            })
            .ToList();
    }

    // ---------- Apoio ----------

    private async Task RegistrarAsync(
        Usuario ator,
        TipoAcaoModeracao tipo,
        string descricao,
        string? motivo,
        List<CriarNotificacaoCommandDto> notificacoes,
        Usuario? alvo = null,
        int? idPost = null,
        int? idComentario = null,
        string? linkAdmins = null,
        CancellationToken cancellationToken = default
    )
    {
        // Administradores acompanham tudo o que a moderação faz (menos o próprio autor da ação).
        var idsAdmins = await repository.ListarIdsAdminsAtivosAsync(ator.Id, cancellationToken);
        var mensagemAdmins = string.IsNullOrWhiteSpace(motivo)
            ? $"{ator.Nome} {descricao}."
            : $"{ator.Nome} {descricao}. Motivo: {motivo}";

        notificacoes.AddRange(
            idsAdmins
                .Where(idAdmin => alvo is null || idAdmin != alvo.Id)
                .Select(idAdmin => new CriarNotificacaoCommandDto
                {
                    IdUsuarioDestino = idAdmin,
                    IdUsuarioOrigem = ator.Id,
                    Tipo = TipoNotificacao.AcaoModeracaoRegistrada,
                    Titulo = $"Moderação: {DescreverTipo(tipo)}",
                    Mensagem = mensagemAdmins,
                    LinkDestino = linkAdmins ?? LinkPainelModeracao,
                    IdReferencia = idPost ?? alvo?.Id,
                })
        );

        await repository.RegistrarAsync(
            new AcaoModeracao
            {
                IdModerador = ator.Id,
                Tipo = tipo,
                IdUsuarioAlvo = alvo?.Id,
                IdPost = idPost,
                IdComentario = idComentario,
                Motivo = motivo,
                Descricao = Resumir(descricao, 500, descricao),
                DataCriacao = DateTime.UtcNow,
            },
            notificacoes,
            cancellationToken
        );
    }

    private async Task<Usuario> ObterModeradorAtivoAsync(
        int idAtor,
        CancellationToken cancellationToken
    )
    {
        var ator = await repository.ObterUsuarioAsync(idAtor, cancellationToken)
            ?? throw new ForbiddenException(
                "Apenas moderadores ou administradores ativos podem fazer isso."
            );
        RegrasModeracaoUtil.GarantirModeradorAtivo(ator);
        return ator;
    }

    private async Task<Usuario> ObterAdminAtivoAsync(
        int idAdmin,
        CancellationToken cancellationToken
    )
    {
        var admin = await repository.ObterUsuarioAsync(idAdmin, cancellationToken)
            ?? throw new ForbiddenException("Apenas administradores ativos podem fazer isso.");
        RegrasModeracaoUtil.GarantirAdminAtivo(admin);
        return admin;
    }

    private async Task<Usuario> ObterAlvoAsync(
        int idUsuario,
        CancellationToken cancellationToken
    ) =>
        await repository.ObterUsuarioAsync(idUsuario, cancellationToken)
        ?? throw new NotFoundException("Jogador não encontrado.");

    private async Task<Usuario> ObterAutorAsync(
        int idUsuario,
        CancellationToken cancellationToken
    ) =>
        await repository.ObterUsuarioAsync(idUsuario, cancellationToken)
        ?? throw new NotFoundException("O autor deste conteúdo não existe mais.");

    private static SituacaoUsuarioModeracaoResponseDto MapearSituacao(Usuario ator, Usuario alvo)
    {
        var podeModerar = RegrasModeracaoUtil.PodeModerarUsuario(ator, alvo);
        var ehAdmin = ator.TipoPerfil == TipoPerfilUsuario.Admin;
        var suspenso = RegrasModeracaoUtil.UsuarioEstaSuspenso(alvo);

        return new SituacaoUsuarioModeracaoResponseDto
        {
            IdUsuario = alvo.Id,
            Nome = alvo.Nome,
            TipoPerfil = alvo.TipoPerfil.ToString(),
            SuspensoAte = suspenso ? alvo.SuspensoAte : null,
            Suspenso = suspenso,
            PodeSuspender = podeModerar,
            PodeBanir = podeModerar && ehAdmin,
            PodeRebaixar = podeModerar && ehAdmin && alvo.TipoPerfil == TipoPerfilUsuario.Moderador,
        };
    }

    private static string ValidarMotivo(string? motivo)
    {
        var limpo = motivo?.Trim() ?? string.Empty;
        if (limpo.Length < TamanhoMinimoMotivo)
        {
            throw new ValidationException(
                $"Informe o motivo com pelo menos {TamanhoMinimoMotivo} caracteres."
            );
        }

        if (limpo.Length > TamanhoMaximoMotivo)
        {
            throw new ValidationException(
                $"O motivo deve ter no máximo {TamanhoMaximoMotivo} caracteres."
            );
        }

        return limpo;
    }

    public static string DescreverDuracao(int horas)
    {
        if (horas % 24 == 0)
        {
            var dias = horas / 24;
            return dias == 1 ? "1 dia" : $"{dias} dias";
        }

        return horas == 1 ? "1 hora" : $"{horas} horas";
    }

    private static string DescreverTipo(TipoAcaoModeracao tipo) =>
        tipo switch
        {
            TipoAcaoModeracao.PostRemovido => "review removida",
            TipoAcaoModeracao.ComentarioRemovido => "comentário removido",
            TipoAcaoModeracao.SpoilerPostAlterado => "spoiler em review",
            TipoAcaoModeracao.SpoilerComentarioAlterado => "spoiler em comentário",
            TipoAcaoModeracao.UsuarioSuspenso => "penalidade aplicada",
            TipoAcaoModeracao.SuspensaoRemovida => "penalidade encerrada",
            TipoAcaoModeracao.UsuarioBanido => "jogador banido",
            TipoAcaoModeracao.ModeradorRebaixado => "moderador removido",
            _ => "ação registrada",
        };

    private static string FormatarDataHora(DateTime utc) => $"{utc:dd/MM/yyyy 'às' HH:mm} (UTC)";

    private static string Resumir(string? texto, int maximo, string padrao)
    {
        var limpo = texto?.Trim();
        if (string.IsNullOrEmpty(limpo))
        {
            return padrao;
        }

        return limpo.Length <= maximo ? limpo : limpo[..(maximo - 1)] + "…";
    }
}
