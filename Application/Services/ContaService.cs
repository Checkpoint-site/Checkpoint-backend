using System.ComponentModel.DataAnnotations;
using Application.Dtos.Conta.Requests;
using Application.Dtos.Conta.Responses;
using Application.Interfaces;
using Application.Utils;
using Application.Utils.Hash;
using Application.Utils.Token;
using Domain.Dtos.Conta.Respost;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;
using ValidationException = Domain.Exceptions.Common.ValidationException;

namespace Application.Services;

public class ContaService(
    IContaRepository repository,
    IEmailBanidoRepository emailBanidoRepository,
    ICodigoVerificacaoService codigoVerificacaoService,
    IEmailService emailService
) : IContaService
{
    public const int TamanhoMinimoSenha = 6;
    public const int TamanhoMaximoEmail = 254;
    private static readonly TimeSpan ExpiracaoCodigo = TimeSpan.FromMinutes(10);
    private static readonly EmailAddressAttribute ValidadorEmail = new();

    // Senha incorreta gera 400 (e não 401): o 401 é reservado a token inválido,
    // e o frontend encerra a sessão ao recebê-lo.
    private const string MensagemSenhaIncorreta = "A senha atual está incorreta.";

    public async Task AlterarSenhaAsync(
        int idUsuario,
        AlterarSenhaRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(request.SenhaAtual))
        {
            throw new ValidationException("Informe a senha atual.");
        }

        ValidarNovaSenha(request.NovaSenha);

        if (request.NovaSenha == request.SenhaAtual)
        {
            throw new ValidationException("A nova senha deve ser diferente da senha atual.");
        }

        var credenciais = await ObterCredenciaisComSenhaAsync(
            idUsuario,
            request.SenhaAtual,
            cancellationToken
        );

        await repository.AtualizarSenhaAsync(
            credenciais.Id,
            Hash.GerarHashSenha(request.NovaSenha),
            cancellationToken
        );

        await EnviarAvisoSeguroAsync(
            credenciais.Email,
            "Sua senha do Checkpoint foi alterada",
            $"Olá, {credenciais.Nome}! A senha da sua conta Checkpoint foi alterada em {DataHoraAgora()}. "
                + "Se foi você, pode ignorar esta mensagem. Se não foi, entre na sua conta e troque a senha imediatamente."
        );
    }

    public async Task<SolicitarTrocaEmailResponseDto> SolicitarTrocaEmailAsync(
        int idUsuario,
        SolicitarTrocaEmailRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var novoEmail = NormalizarEmail(request.NovoEmail);

        if (string.IsNullOrWhiteSpace(request.SenhaAtual))
        {
            throw new ValidationException("Informe a senha atual para trocar o e-mail.");
        }

        var credenciais = await ObterCredenciaisComSenhaAsync(
            idUsuario,
            request.SenhaAtual,
            cancellationToken
        );

        if (credenciais.Email.Equals(novoEmail, StringComparison.OrdinalIgnoreCase))
        {
            throw new ValidationException("O novo e-mail deve ser diferente do e-mail atual.");
        }

        if (await repository.EmailEmUsoAsync(novoEmail, cancellationToken))
        {
            throw new ConflictException("Este e-mail já está em uso.");
        }

        await GarantirEmailNaoBanidoAsync(novoEmail, cancellationToken);

        var codigo = CodigoVerificacaoUtil.GerarCodigo();
        await codigoVerificacaoService.SalvarCodigoAsync(
            ChaveCodigoTrocaEmail(idUsuario, novoEmail),
            codigo,
            ExpiracaoCodigo
        );

        await emailService.EnviarEmailAsync(
            novoEmail,
            "Confirme seu novo e-mail no Checkpoint",
            $"Seu código para confirmar a troca de e-mail da conta Checkpoint é: {codigo}. Ele expira em 10 minutos. Se você não pediu essa troca, ignore esta mensagem."
        );

        return new SolicitarTrocaEmailResponseDto
        {
            Mensagem = "Enviamos um código de confirmação para o novo e-mail.",
        };
    }

    public async Task<TrocaEmailResponseDto> ConfirmarTrocaEmailAsync(
        int idUsuario,
        ConfirmarTrocaEmailRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        var novoEmail = NormalizarEmail(request.NovoEmail);
        var chave = ChaveCodigoTrocaEmail(idUsuario, novoEmail);

        var codigoSalvo = await codigoVerificacaoService.ObterCodigoAsync(chave);
        if (
            string.IsNullOrWhiteSpace(codigoSalvo)
            || string.IsNullOrWhiteSpace(request.Codigo)
            || !codigoSalvo.Equals(request.Codigo.Trim(), StringComparison.Ordinal)
        )
        {
            throw new ValidationException("Código de verificação inválido ou expirado.");
        }

        var credenciais = await repository.ObterCredenciaisAsync(idUsuario, cancellationToken)
            ?? throw new NotFoundException("Conta não encontrada.");

        await GarantirEmailNaoBanidoAsync(novoEmail, cancellationToken);

        var atualizado = await repository.AtualizarEmailAsync(
            credenciais.Id,
            novoEmail,
            cancellationToken
        );
        if (!atualizado)
        {
            throw new ConflictException("Este e-mail já está em uso.");
        }

        await codigoVerificacaoService.RemoverCodigoAsync(chave);

        // Aviso vai para o e-mail ANTIGO: é ele que o dono verdadeiro ainda acompanha
        // se outra pessoa tiver tomado a conta.
        await EnviarAvisoSeguroAsync(
            credenciais.Email,
            "O e-mail da sua conta Checkpoint foi alterado",
            $"Olá, {credenciais.Nome}! O e-mail da sua conta Checkpoint foi trocado para {MascararEmail(novoEmail)} em {DataHoraAgora()}. "
                + "A partir de agora este endereço não acessa mais a conta. "
                + "Se foi você, pode ignorar esta mensagem. Se não foi, responda a este e-mail ou fale com o suporte imediatamente."
        );

        var token = Token.GerarToken(
            credenciais.Id,
            novoEmail,
            credenciais.TipoPerfil.ToString(),
            nome: credenciais.Nome
        );

        return new TrocaEmailResponseDto { Email = novoEmail, Token = token };
    }

    public async Task ExcluirContaAsync(
        int idUsuario,
        ExcluirContaRequestDto request,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(request.Senha))
        {
            throw new ValidationException("Informe sua senha para confirmar a exclusão da conta.");
        }

        var credenciais = await ObterCredenciaisComSenhaAsync(
            idUsuario,
            request.Senha,
            cancellationToken
        );

        await repository.MarcarContaDeletadaAsync(credenciais.Id, cancellationToken);
    }

    private async Task<CredenciaisContaRespostDto> ObterCredenciaisComSenhaAsync(
        int idUsuario,
        string senha,
        CancellationToken cancellationToken
    )
    {
        var credenciais = await repository.ObterCredenciaisAsync(idUsuario, cancellationToken)
            ?? throw new NotFoundException("Conta não encontrada.");

        if (!Hash.VerificarSenha(senha, credenciais.Senha))
        {
            throw new ValidationException(MensagemSenhaIncorreta);
        }

        return credenciais;
    }

    // A alteração já foi gravada: se o aviso não sair, a requisição não deve falhar por isso.
    // O SmtpEmailService registra a falha no log antes de relançar.
    private async Task EnviarAvisoSeguroAsync(string destinatario, string assunto, string corpo)
    {
        try
        {
            await emailService.EnviarEmailAsync(destinatario, assunto, corpo);
        }
        catch (Exception)
        {
            // Falha de envio já registrada pelo serviço de e-mail.
        }
    }

    private static string DataHoraAgora() => $"{DateTime.UtcNow:dd/MM/yyyy 'às' HH:mm} (UTC)";

    /// <summary>
    /// "lucas.novo@checkpoint.gg" → "l*********@checkpoint.gg".
    /// </summary>
    public static string MascararEmail(string email)
    {
        var arroba = email.IndexOf('@');
        if (arroba <= 1)
        {
            return email;
        }

        return email[0] + new string('*', arroba - 1) + email[arroba..];
    }

    private async Task GarantirEmailNaoBanidoAsync(
        string email,
        CancellationToken cancellationToken
    )
    {
        if (await emailBanidoRepository.EstaBanidoAsync(email, cancellationToken))
        {
            throw new ForbiddenException(
                "Este e-mail foi banido do Checkpoint e não pode ser usado."
            );
        }
    }

    private static void ValidarNovaSenha(string? novaSenha)
    {
        if (string.IsNullOrWhiteSpace(novaSenha))
        {
            throw new ValidationException("Informe a nova senha.");
        }

        if (novaSenha.Length < TamanhoMinimoSenha)
        {
            throw new ValidationException(
                $"A nova senha deve ter no mínimo {TamanhoMinimoSenha} caracteres."
            );
        }
    }

    private static string NormalizarEmail(string? email)
    {
        var limpo = email?.Trim() ?? string.Empty;

        if (limpo.Length == 0)
        {
            throw new ValidationException("Informe o novo e-mail.");
        }

        if (limpo.Length > TamanhoMaximoEmail)
        {
            throw new ValidationException(
                $"O e-mail deve ter no máximo {TamanhoMaximoEmail} caracteres."
            );
        }

        if (!ValidadorEmail.IsValid(limpo))
        {
            throw new ValidationException("Informe um endereço de e-mail válido.");
        }

        return limpo;
    }

    // Chave própria por usuário: o código de troca não se confunde com o de cadastro
    // nem pode ser usado por outra conta para o mesmo e-mail.
    private static string ChaveCodigoTrocaEmail(int idUsuario, string novoEmail) =>
        $"troca-email:{idUsuario}:{novoEmail}";
}
