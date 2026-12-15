using Application.Dtos.Denuncias.Requests;
using Application.Dtos.Denuncias.Responses;
using Application.Dtos.Moderacao.Requests;
using Application.Interfaces;
using Application.Utils;
using Domain.Dtos.Denuncias.Commands;
using Domain.Dtos.Denuncias.Respost;
using Domain.Dtos.Notificacoes.Commands;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Model;

namespace Application.Services;

public class DenunciaService(
    IDenunciaRepository denunciaRepository,
    IModeracaoRepository moderacaoRepository,
    INotificacaoRepository notificacaoRepository,
    IModeracaoService moderacaoService
) : IDenunciaService
{
    public const int TamanhoMinimoDescricao = 10;
    public const int TamanhoMaximoDescricao = 500;
    public const int TamanhoMaximoObservacao = 500;
    public const int LimiteMaximoListagem = 100;

    private const string LinkPainelModeracao = "/configuracoes";

    public async Task<DenunciaResponseDto> CriarAsync(
        int idUsuarioDenunciante,
        CriarDenunciaRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        if (request.IdAlvo <= 0)
        {
            throw new ValidationException("O identificador do alvo da denúncia deve ser positivo.");
        }

        var tipoAlvo = ParsearEnum<TipoAlvoDenuncia>(request.TipoAlvo, "tipo de alvo");
        var categoria = ParsearEnum<CategoriaDenuncia>(request.Categoria, "categoria da denúncia");
        var descricao = ValidarDescricao(request.Descricao);

        var denunciante = await moderacaoRepository.ObterUsuarioAsync(
            idUsuarioDenunciante,
            cancellationToken
        ) ?? throw new NotFoundException("Usuário denunciante não encontrado.");

        if (denunciante.ContaDeletada || RegrasModeracaoUtil.UsuarioEstaSuspenso(denunciante))
        {
            throw new ForbiddenException("Sua conta não pode enviar denúncias no momento.");
        }

        int? idPost = null;
        int? idComentario = null;
        int? idUsuarioAlvo = null;
        string resumoAlvo;

        switch (tipoAlvo)
        {
            case TipoAlvoDenuncia.Post:
            {
                var post = await moderacaoRepository.ObterPostAsync(
                    request.IdAlvo,
                    cancellationToken
                );
                if (post is null || post.PostDeletado)
                {
                    throw new NotFoundException("Review não encontrada para denúncia.");
                }

                if (post.IdUsuario == idUsuarioDenunciante)
                {
                    throw new ValidationException("Você não pode denunciar sua própria review.");
                }

                var autor = await moderacaoRepository.ObterUsuarioAsync(
                    post.IdUsuario,
                    cancellationToken
                ) ?? throw new NotFoundException("Autor da review não encontrado.");

                GarantirAlvoRegular(autor);
                idPost = post.IdPost;
                idUsuarioAlvo = autor.Id;
                resumoAlvo =
                    $"a review \"{Resumir(post.Titulo, 60, "sem título")}\" de {autor.Nome}";
                break;
            }

            case TipoAlvoDenuncia.Comentario:
            {
                var comentario = await moderacaoRepository.ObterComentarioAsync(
                    request.IdAlvo,
                    cancellationToken
                );
                if (comentario is null || comentario.ComentarioDeletado)
                {
                    throw new NotFoundException("Comentário não encontrado para denúncia.");
                }

                if (comentario.IdUsuario == idUsuarioDenunciante)
                {
                    throw new ValidationException(
                        "Você não pode denunciar seu próprio comentário."
                    );
                }

                var autor = await moderacaoRepository.ObterUsuarioAsync(
                    comentario.IdUsuario,
                    cancellationToken
                ) ?? throw new NotFoundException("Autor do comentário não encontrado.");

                GarantirAlvoRegular(autor);
                idComentario = comentario.IdComentario;
                idPost = comentario.IdPost;
                idUsuarioAlvo = autor.Id;
                resumoAlvo = $"um comentário de {autor.Nome}";
                break;
            }

            case TipoAlvoDenuncia.Usuario:
            {
                if (request.IdAlvo == idUsuarioDenunciante)
                {
                    throw new ValidationException("Você não pode denunciar a própria conta.");
                }

                var alvo = await moderacaoRepository.ObterUsuarioAsync(
                    request.IdAlvo,
                    cancellationToken
                );
                if (alvo is null || alvo.ContaDeletada)
                {
                    throw new NotFoundException("Jogador não encontrado para denúncia.");
                }

                GarantirAlvoRegular(alvo);
                idUsuarioAlvo = alvo.Id;
                resumoAlvo = $"o perfil de {alvo.Nome}";
                break;
            }

            default:
                throw new ValidationException("Tipo de alvo inválido para denúncia.");
        }

        var jaExistePendente = await denunciaRepository.ExisteDenunciaPendenteAsync(
            idUsuarioDenunciante,
            tipoAlvo,
            idPost,
            idComentario,
            idUsuarioAlvo,
            cancellationToken
        );

        if (jaExistePendente)
        {
            throw new ConflictException(
                "Você já enviou uma denúncia para este conteúdo e ela está em análise."
            );
        }

        var criada = await denunciaRepository.CriarAsync(
            new CriarDenunciaCommandDto
            {
                IdUsuarioDenunciante = idUsuarioDenunciante,
                TipoAlvo = tipoAlvo,
                IdPost = idPost,
                IdComentario = idComentario,
                IdUsuarioAlvo = idUsuarioAlvo,
                Categoria = categoria,
                Descricao = descricao,
            },
            cancellationToken
        );

        var idsModeradoresEAdmins =
            await notificacaoRepository.ListarIdsModeradoresEAdminsAtivosAsync(
                excluirUsuarioId: idUsuarioDenunciante,
                cancellationToken
            );

        if (idsModeradoresEAdmins.Count > 0)
        {
            var rotuloCategoria = RotuloCategoria(categoria);
            var comandos = idsModeradoresEAdmins.Select(idDestino => new CriarNotificacaoCommandDto
            {
                IdUsuarioDestino = idDestino,
                IdUsuarioOrigem = idUsuarioDenunciante,
                Tipo = TipoNotificacao.NovaDenuncia,
                Titulo = "Nova denúncia para análise",
                Mensagem = $"{denunciante.Nome} denunciou {resumoAlvo} ({rotuloCategoria}).",
                LinkDestino = LinkPainelModeracao,
                IdReferencia = criada.IdDenuncia,
            });

            await notificacaoRepository.CriarEmLoteAsync(comandos, cancellationToken);
        }

        return Mapear(criada);
    }

    public async Task<ListaDenunciasResponseDto> ListarAsync(
        int idModerador,
        string? status = null,
        string? tipoAlvo = null,
        int limite = 50,
        CancellationToken cancellationToken = default
    )
    {
        await ObterModeradorAtivoAsync(idModerador, cancellationToken);

        if (limite <= 0 || limite > LimiteMaximoListagem)
        {
            throw new ValidationException(
                $"O limite de denúncias deve estar entre 1 e {LimiteMaximoListagem}."
            );
        }

        StatusDenuncia? filtroStatus = string.IsNullOrWhiteSpace(status)
            ? null
            : ParsearEnum<StatusDenuncia>(status, "status da denúncia");

        TipoAlvoDenuncia? filtroTipo = string.IsNullOrWhiteSpace(tipoAlvo)
            ? null
            : ParsearEnum<TipoAlvoDenuncia>(tipoAlvo, "tipo de alvo");

        var itens = await denunciaRepository.ListarAsync(
            filtroStatus,
            filtroTipo,
            limite,
            cancellationToken
        );
        var totalPendentes = await denunciaRepository.ContarPendentesAsync(cancellationToken);

        return new ListaDenunciasResponseDto
        {
            TotalPendentes = totalPendentes,
            Itens = itens.Select(Mapear).ToList(),
        };
    }

    public async Task<DenunciaResponseDto> ResolverAsync(
        int idDenuncia,
        int idAvaliador,
        ResolverDenunciaRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var avaliador = await ObterModeradorAtivoAsync(idAvaliador, cancellationToken);
        var denuncia = await ObterDenunciaPendenteAsync(idDenuncia, cancellationToken);

        var acao = string.IsNullOrWhiteSpace(request.Acao)
            ? AcaoResolucaoDenuncia.ApenasResolver
            : ParsearEnum<AcaoResolucaoDenuncia>(request.Acao, "ação de resolução");

        var observacao = NormalizarObservacao(request.Observacao);

        if (
            acao is AcaoResolucaoDenuncia.RemoverConteudo or AcaoResolucaoDenuncia.MarcarSpoiler
            && denuncia.TipoAlvo == TipoAlvoDenuncia.Usuario
        )
        {
            throw new ValidationException(
                "Esta ação se aplica apenas a denúncias de reviews ou comentários."
            );
        }

        var motivoAcao =
            !string.IsNullOrWhiteSpace(observacao)
            && observacao.Length >= ModeracaoService.TamanhoMinimoMotivo
                ? observacao
                : $"Conteúdo moderado após análise da denúncia #{denuncia.IdDenuncia} ({RotuloCategoria(denuncia.Categoria)}).";

        // Quando o ModeracaoService age sobre o conteúdo, ele já registra a ação no histórico e
        // notifica os admins; a resolução da denúncia não repete esse aviso para não duplicar.
        var conteudoModerado = false;

        if (acao == AcaoResolucaoDenuncia.RemoverConteudo)
        {
            if (denuncia.TipoAlvo == TipoAlvoDenuncia.Post && denuncia.IdPost.HasValue)
            {
                conteudoModerado = await TentarModerarAsync(() =>
                    moderacaoService.RemoverPostAsync(
                        denuncia.IdPost.Value,
                        idAvaliador,
                        new MotivoModeracaoRequestDto { Motivo = motivoAcao },
                        cancellationToken
                    )
                );
            }
            else if (
                denuncia.TipoAlvo == TipoAlvoDenuncia.Comentario
                && denuncia.IdComentario.HasValue
            )
            {
                conteudoModerado = await TentarModerarAsync(() =>
                    moderacaoService.RemoverComentarioAsync(
                        denuncia.IdComentario.Value,
                        idAvaliador,
                        new MotivoModeracaoRequestDto { Motivo = motivoAcao },
                        cancellationToken
                    )
                );
            }
        }
        else if (acao == AcaoResolucaoDenuncia.MarcarSpoiler)
        {
            // Conteúdo já removido não precisa de marcação de spoiler (nem de aviso ao autor)
            if (
                denuncia.TipoAlvo == TipoAlvoDenuncia.Post
                && denuncia.IdPost.HasValue
                && denuncia.Post?.PostDeletado != true
            )
            {
                conteudoModerado = await TentarModerarAsync(() =>
                    moderacaoService.AlterarSpoilerPostAsync(
                        denuncia.IdPost.Value,
                        idAvaliador,
                        new AlterarSpoilerPostRequestDto { TemSpoiler = true },
                        cancellationToken
                    )
                );
            }
            else if (
                denuncia.TipoAlvo == TipoAlvoDenuncia.Comentario
                && denuncia.IdComentario.HasValue
                && denuncia.Comentario?.ComentarioDeletado != true
            )
            {
                conteudoModerado = await TentarModerarAsync(() =>
                    moderacaoService.AlterarSpoilerComentarioAsync(
                        denuncia.IdComentario.Value,
                        idAvaliador,
                        new AlterarSpoilerComentarioRequestDto { TemSpoiler = true },
                        cancellationToken
                    )
                );
            }
        }

        denuncia.Status = StatusDenuncia.Resolvida;
        denuncia.IdAvaliador = idAvaliador;
        denuncia.ObservacaoResolucao = observacao;
        denuncia.DataResolucao = DateTime.UtcNow;

        await denunciaRepository.SalvarAlteracoesAsync(cancellationToken);

        var textoAcao = acao switch
        {
            AcaoResolucaoDenuncia.RemoverConteudo => "removendo o conteúdo denunciado",
            AcaoResolucaoDenuncia.MarcarSpoiler => "marcando spoiler no conteúdo denunciado",
            _ => "encerrando como procedente",
        };

        await RegistrarHistoricoENotificacoesAsync(
            avaliador,
            denuncia,
            TipoAcaoModeracao.DenunciaResolvida,
            $"resolveu a denúncia #{denuncia.IdDenuncia} ({textoAcao})",
            observacao,
            "Sua denúncia foi analisada pela equipe de moderação e as medidas cabíveis foram tomadas.",
            notificarAdmins: !conteudoModerado,
            cancellationToken
        );

        var atualizada = await denunciaRepository.ObterDetalhePorIdAsync(
            denuncia.IdDenuncia,
            cancellationToken
        );
        return Mapear(atualizada!);
    }

    public async Task<DenunciaResponseDto> DescartarAsync(
        int idDenuncia,
        int idAvaliador,
        DescartarDenunciaRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var avaliador = await ObterModeradorAtivoAsync(idAvaliador, cancellationToken);
        var denuncia = await ObterDenunciaPendenteAsync(idDenuncia, cancellationToken);
        var observacao = NormalizarObservacao(request.Observacao);

        denuncia.Status = StatusDenuncia.Descartada;
        denuncia.IdAvaliador = idAvaliador;
        denuncia.ObservacaoResolucao = observacao;
        denuncia.DataResolucao = DateTime.UtcNow;

        await denunciaRepository.SalvarAlteracoesAsync(cancellationToken);

        await RegistrarHistoricoENotificacoesAsync(
            avaliador,
            denuncia,
            TipoAcaoModeracao.DenunciaDescartada,
            $"descartou a denúncia #{denuncia.IdDenuncia} como improcedente",
            observacao,
            "Sua denúncia foi analisada pela equipe de moderação e encerrada sem necessidade de penalidade.",
            notificarAdmins: true,
            cancellationToken
        );

        var atualizada = await denunciaRepository.ObterDetalhePorIdAsync(
            denuncia.IdDenuncia,
            cancellationToken
        );
        return Mapear(atualizada!);
    }

    private async Task RegistrarHistoricoENotificacoesAsync(
        Usuario avaliador,
        Denuncia denuncia,
        TipoAcaoModeracao tipoAcao,
        string descricaoHistorico,
        string? observacao,
        string mensagemDenunciante,
        bool notificarAdmins,
        CancellationToken cancellationToken
    )
    {
        var notificacoes = new List<CriarNotificacaoCommandDto>();

        if (denuncia.IdUsuarioDenunciante != avaliador.Id)
        {
            notificacoes.Add(
                new CriarNotificacaoCommandDto
                {
                    IdUsuarioDestino = denuncia.IdUsuarioDenunciante,
                    IdUsuarioOrigem = null,
                    Tipo = TipoNotificacao.DenunciaAnalisada,
                    Titulo = "Sua denúncia foi analisada",
                    Mensagem = mensagemDenunciante,
                    IdReferencia = denuncia.IdDenuncia,
                }
            );
        }

        var admins = notificarAdmins
            ? await moderacaoRepository.ListarIdsAdminsAtivosAsync(avaliador.Id, cancellationToken)
            : [];
        foreach (var idAdmin in admins)
        {
            if (idAdmin == denuncia.IdUsuarioDenunciante)
                continue;

            notificacoes.Add(
                new CriarNotificacaoCommandDto
                {
                    IdUsuarioDestino = idAdmin,
                    IdUsuarioOrigem = avaliador.Id,
                    Tipo = TipoNotificacao.AcaoModeracaoRegistrada,
                    Titulo = "Ação de moderação registrada",
                    Mensagem = $"{avaliador.Nome} {descricaoHistorico}.",
                    LinkDestino = LinkPainelModeracao,
                    IdReferencia = denuncia.IdDenuncia,
                }
            );
        }

        var acao = new AcaoModeracao
        {
            IdModerador = avaliador.Id,
            Tipo = tipoAcao,
            IdUsuarioAlvo = denuncia.IdUsuarioAlvo,
            IdPost = denuncia.IdPost,
            IdComentario = denuncia.IdComentario,
            Motivo = observacao,
            Descricao = $"{avaliador.Nome} {descricaoHistorico}",
            DataCriacao = DateTime.UtcNow,
        };

        await moderacaoRepository.RegistrarAsync(acao, notificacoes, cancellationToken);
    }

    /// <summary>
    /// Executa a ação de moderação sobre o conteúdo denunciado. Retorna false quando o conteúdo
    /// não existe mais, para que a denúncia ainda possa ser concluída.
    /// </summary>
    private static async Task<bool> TentarModerarAsync(Func<Task> acaoModeracao)
    {
        try
        {
            await acaoModeracao();
            return true;
        }
        catch (NotFoundException)
        {
            return false;
        }
    }

    private async Task<Usuario> ObterModeradorAtivoAsync(
        int idUsuario,
        CancellationToken cancellationToken
    )
    {
        var usuario = await moderacaoRepository.ObterUsuarioAsync(idUsuario, cancellationToken)
            ?? throw new NotFoundException("Moderador não encontrado.");

        if (
            usuario.TipoPerfil is not (TipoPerfilUsuario.Moderador or TipoPerfilUsuario.Admin)
            || usuario.ContaDeletada
            || RegrasModeracaoUtil.UsuarioEstaSuspenso(usuario)
        )
        {
            throw new ForbiddenException(
                "Apenas moderadores ou administradores ativos podem gerenciar denúncias."
            );
        }

        return usuario;
    }

    private async Task<Denuncia> ObterDenunciaPendenteAsync(
        int idDenuncia,
        CancellationToken cancellationToken
    )
    {
        if (idDenuncia <= 0)
        {
            throw new ValidationException("O identificador da denúncia deve ser positivo.");
        }

        var denuncia = await denunciaRepository.ObterPorIdAsync(idDenuncia, cancellationToken)
            ?? throw new NotFoundException("Denúncia não encontrada.");

        if (denuncia.Status != StatusDenuncia.Pendente)
        {
            throw new ValidationException(
                $"Esta denúncia já foi finalizada com status '{denuncia.Status}'."
            );
        }

        return denuncia;
    }

    private static void GarantirAlvoRegular(Usuario alvo)
    {
        if (alvo.TipoPerfil != TipoPerfilUsuario.Regular)
        {
            throw new ForbiddenException(
                "Denúncias contra moderadores ou administradores não estão disponíveis nesta etapa."
            );
        }
    }

    private static string ValidarDescricao(string? descricao)
    {
        var texto = descricao?.Trim() ?? string.Empty;
        if (texto.Length < TamanhoMinimoDescricao)
        {
            throw new ValidationException(
                $"Descreva o motivo da denúncia com pelo menos {TamanhoMinimoDescricao} caracteres."
            );
        }

        if (texto.Length > TamanhoMaximoDescricao)
        {
            throw new ValidationException(
                $"A descrição da denúncia deve ter no máximo {TamanhoMaximoDescricao} caracteres."
            );
        }

        return texto;
    }

    private static string? NormalizarObservacao(string? observacao)
    {
        if (string.IsNullOrWhiteSpace(observacao))
        {
            return null;
        }

        var texto = observacao.Trim();
        if (texto.Length > TamanhoMaximoObservacao)
        {
            throw new ValidationException(
                $"A observação deve ter no máximo {TamanhoMaximoObservacao} caracteres."
            );
        }

        return texto;
    }

    private static TEnum ParsearEnum<TEnum>(string? valor, string nomeCampo)
        where TEnum : struct, Enum
    {
        if (
            string.IsNullOrWhiteSpace(valor)
            || !Enum.TryParse<TEnum>(valor.Trim(), ignoreCase: true, out var parsed)
            || !Enum.IsDefined(parsed)
        )
        {
            throw new ValidationException($"Valor inválido para {nomeCampo}: '{valor}'.");
        }

        return parsed;
    }

    private static string RotuloCategoria(CategoriaDenuncia categoria) =>
        categoria switch
        {
            CategoriaDenuncia.Spam => "Spam",
            CategoriaDenuncia.OfensivoOuAssedio => "Ofensivo ou assédio",
            CategoriaDenuncia.SpoilerSemAviso => "Spoiler sem aviso",
            CategoriaDenuncia.ConteudoImproprio => "Conteúdo impróprio",
            _ => "Outro motivo",
        };

    private static string Resumir(string? texto, int max, string fallback)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return fallback;
        var limpo = texto.Trim();
        return limpo.Length <= max ? limpo : $"{limpo[..(max - 1)].TrimEnd()}…";
    }

    private static DenunciaResponseDto Mapear(DenunciaRespostDto dto) =>
        new()
        {
            IdDenuncia = dto.IdDenuncia,
            IdUsuarioDenunciante = dto.IdUsuarioDenunciante,
            NomeDenunciante = dto.NomeDenunciante,
            CodigoPublicoDenunciante = dto.CodigoPublicoDenunciante,
            TipoAlvo = dto.TipoAlvo.ToString(),
            IdPost = dto.IdPost,
            IdComentario = dto.IdComentario,
            IdUsuarioAlvo = dto.IdUsuarioAlvo,
            NomeUsuarioAlvo = dto.NomeUsuarioAlvo,
            CodigoPublicoUsuarioAlvo = dto.CodigoPublicoUsuarioAlvo,
            PreviaConteudoAlvo = dto.PreviaConteudoAlvo,
            LinkAlvo = dto.LinkAlvo,
            Categoria = dto.Categoria.ToString(),
            Descricao = dto.Descricao,
            Status = dto.Status.ToString(),
            IdAvaliador = dto.IdAvaliador,
            NomeAvaliador = dto.NomeAvaliador,
            ObservacaoResolucao = dto.ObservacaoResolucao,
            TempoAtras = FormatadorComunidadeUtil.FormatarTempoAtras(dto.DataCriacao),
            DataCriacao = dto.DataCriacao,
            DataResolucao = dto.DataResolucao,
        };
}
