using Application.Dtos.Conta.Requests;
using Application.Services;
using Application.Utils.Hash;
using Domain.Dtos.Conta.Respost;
using Domain.Enum;
using Domain.Exceptions.Common;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;

namespace Test.Application.Services;

[Collection("Sequential")]
public class ContaServiceTests : IDisposable
{
    private const string ChaveSecretaTeste =
        "ChaveSecretaSuperSeguraParaTestesComMaisDe32Caracteres!";
    private const string SenhaAtual = "senha-antiga";

    public ContaServiceTests()
    {
        Environment.SetEnvironmentVariable("JWT_SECRET_KEY", ChaveSecretaTeste);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("JWT_SECRET_KEY", null);
    }

    private sealed class UsuarioMemoria
    {
        public required int Id { get; init; }
        public required string Nome { get; init; }
        public required string Email { get; set; }
        public required string Senha { get; set; }
        public bool ContaDeletada { get; set; }
    }

    private sealed class FakeContaRepository : IContaRepository
    {
        public readonly List<UsuarioMemoria> Usuarios = [];

        public Task<SituacaoContaRespostDto?> ObterSituacaoAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                Usuarios.Any(u => u.Id == idUsuario && !u.ContaDeletada)
                    ? new SituacaoContaRespostDto { TipoPerfil = TipoPerfilUsuario.Regular }
                    : null
            );

        public Task<CredenciaisContaRespostDto?> ObterCredenciaisAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        )
        {
            var usuario = Usuarios.FirstOrDefault(u => u.Id == idUsuario && !u.ContaDeletada);
            return Task.FromResult(
                usuario is null
                    ? null
                    : new CredenciaisContaRespostDto
                    {
                        Id = usuario.Id,
                        Nome = usuario.Nome,
                        Email = usuario.Email,
                        Senha = usuario.Senha,
                        TipoPerfil = TipoPerfilUsuario.Regular,
                    }
            );
        }

        public Task<bool> EmailEmUsoAsync(
            string email,
            CancellationToken cancellationToken = default
        ) =>
            Task.FromResult(
                Usuarios.Any(u => u.Email.Equals(email, StringComparison.OrdinalIgnoreCase))
            );

        public Task AtualizarSenhaAsync(
            int idUsuario,
            string senhaHash,
            CancellationToken cancellationToken = default
        )
        {
            Usuarios.Single(u => u.Id == idUsuario).Senha = senhaHash;
            return Task.CompletedTask;
        }

        public async Task<bool> AtualizarEmailAsync(
            int idUsuario,
            string novoEmail,
            CancellationToken cancellationToken = default
        )
        {
            if (await EmailEmUsoAsync(novoEmail, cancellationToken))
            {
                return false;
            }

            Usuarios.Single(u => u.Id == idUsuario).Email = novoEmail;
            return true;
        }

        public Task MarcarContaDeletadaAsync(
            int idUsuario,
            CancellationToken cancellationToken = default
        )
        {
            var usuario = Usuarios.Single(u => u.Id == idUsuario);
            usuario.ContaDeletada = true;
            usuario.Email = $"{usuario.Id}.excluida@conta-excluida.invalid";
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCodigoVerificacaoService : ICodigoVerificacaoService
    {
        public readonly Dictionary<string, string> Codigos = new(StringComparer.OrdinalIgnoreCase);

        public Task SalvarCodigoAsync(string email, string codigo, TimeSpan expiracao)
        {
            Codigos[email] = codigo;
            return Task.CompletedTask;
        }

        public Task<string?> ObterCodigoAsync(string email)
        {
            Codigos.TryGetValue(email, out var codigo);
            return Task.FromResult(codigo);
        }

        public Task RemoverCodigoAsync(string email)
        {
            Codigos.Remove(email);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeEmailBanidoRepository : IEmailBanidoRepository
    {
        public readonly HashSet<string> Banidos = new(StringComparer.OrdinalIgnoreCase);

        public Task<bool> EstaBanidoAsync(
            string email,
            CancellationToken cancellationToken = default
        ) => Task.FromResult(Banidos.Contains(email));

        public Task BanirAsync(
            string email,
            int? idUsuarioBanido,
            int idAdmin,
            string motivo,
            CancellationToken cancellationToken = default
        )
        {
            Banidos.Add(email);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeEmailService : IEmailService
    {
        public readonly List<(string Destinatario, string Assunto, string Corpo)> Enviados = [];
        public bool Falhar { get; set; }

        public Task EnviarEmailAsync(string destinatario, string assunto, string corpo)
        {
            if (Falhar)
            {
                throw new InvalidOperationException("SMTP indisponível");
            }

            Enviados.Add((destinatario, assunto, corpo));
            return Task.CompletedTask;
        }
    }

    private readonly FakeContaRepository _repository = new();
    private readonly FakeCodigoVerificacaoService _codigos = new();
    private readonly FakeEmailService _emails = new();
    private readonly FakeEmailBanidoRepository _banidos = new();

    private ContaService CriarServico()
    {
        _repository.Usuarios.Add(
            new UsuarioMemoria
            {
                Id = 1,
                Nome = "Bruno Diniz",
                Email = "bruno@checkpoint.gg",
                Senha = Hash.GerarHashSenha(SenhaAtual),
            }
        );
        _repository.Usuarios.Add(
            new UsuarioMemoria
            {
                Id = 2,
                Nome = "Cleitin",
                Email = "cleitin@checkpoint.gg",
                Senha = Hash.GerarHashSenha("outra-senha"),
            }
        );

        return new ContaService(_repository, _banidos, _codigos, _emails);
    }

    private UsuarioMemoria Bruno => _repository.Usuarios.Single(u => u.Id == 1);

    // ---------- Senha ----------

    [Fact]
    public async Task AlterarSenha_ComSenhaAtualCorreta_GravaHashDaNovaSenha()
    {
        var service = CriarServico();

        await service.AlterarSenhaAsync(
            1,
            new AlterarSenhaRequestDto { SenhaAtual = SenhaAtual, NovaSenha = "senha-nova" }
        );

        Assert.True(Hash.VerificarSenha("senha-nova", Bruno.Senha));
        Assert.False(Hash.VerificarSenha(SenhaAtual, Bruno.Senha));
    }

    [Fact]
    public async Task AlterarSenha_EnviaAvisoParaEmailDaConta()
    {
        var service = CriarServico();

        await service.AlterarSenhaAsync(
            1,
            new AlterarSenhaRequestDto { SenhaAtual = SenhaAtual, NovaSenha = "senha-nova" }
        );

        var aviso = Assert.Single(_emails.Enviados);
        Assert.Equal("bruno@checkpoint.gg", aviso.Destinatario);
        Assert.Equal("Sua senha do Checkpoint foi alterada", aviso.Assunto);
        Assert.Contains("Bruno Diniz", aviso.Corpo);
    }

    [Fact]
    public async Task AlterarSenha_FalhaNoEnvioDoAviso_NaoDesfazNemQuebraATroca()
    {
        var service = CriarServico();
        _emails.Falhar = true;

        await service.AlterarSenhaAsync(
            1,
            new AlterarSenhaRequestDto { SenhaAtual = SenhaAtual, NovaSenha = "senha-nova" }
        );

        Assert.True(Hash.VerificarSenha("senha-nova", Bruno.Senha));
    }

    [Fact]
    public async Task AlterarSenha_SenhaIncorreta_NaoEnviaAviso()
    {
        var service = CriarServico();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.AlterarSenhaAsync(
                1,
                new AlterarSenhaRequestDto { SenhaAtual = "errada", NovaSenha = "senha-nova" }
            )
        );

        Assert.Empty(_emails.Enviados);
    }

    [Fact]
    public async Task AlterarSenha_ComSenhaAtualIncorreta_LancaValidationESemAlterar()
    {
        var service = CriarServico();
        var hashAntes = Bruno.Senha;

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            service.AlterarSenhaAsync(
                1,
                new AlterarSenhaRequestDto { SenhaAtual = "errada", NovaSenha = "senha-nova" }
            )
        );

        Assert.Equal("A senha atual está incorreta.", ex.Message);
        Assert.Equal(hashAntes, Bruno.Senha);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("")]
    public async Task AlterarSenha_NovaSenhaInvalida_LancaValidation(string novaSenha)
    {
        var service = CriarServico();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.AlterarSenhaAsync(
                1,
                new AlterarSenhaRequestDto { SenhaAtual = SenhaAtual, NovaSenha = novaSenha }
            )
        );
    }

    [Fact]
    public async Task AlterarSenha_NovaIgualAtual_LancaValidation()
    {
        var service = CriarServico();

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            service.AlterarSenhaAsync(
                1,
                new AlterarSenhaRequestDto { SenhaAtual = SenhaAtual, NovaSenha = SenhaAtual }
            )
        );

        Assert.Equal("A nova senha deve ser diferente da senha atual.", ex.Message);
    }

    // ---------- E-mail ----------

    [Fact]
    public async Task SolicitarTrocaEmail_Valida_EnviaCodigoParaNovoEmail()
    {
        var service = CriarServico();

        var resposta = await service.SolicitarTrocaEmailAsync(
            1,
            new SolicitarTrocaEmailRequestDto
            {
                NovoEmail = "  novo@checkpoint.gg ",
                SenhaAtual = SenhaAtual,
            }
        );

        Assert.Equal("Enviamos um código de confirmação para o novo e-mail.", resposta.Mensagem);
        var enviado = Assert.Single(_emails.Enviados);
        Assert.Equal("novo@checkpoint.gg", enviado.Destinatario);
        var codigo = Assert.Single(_codigos.Codigos).Value;
        Assert.Contains(codigo, enviado.Corpo);
        Assert.Equal("bruno@checkpoint.gg", Bruno.Email);
    }

    [Fact]
    public async Task SolicitarTrocaEmail_SenhaIncorreta_NaoEnviaCodigo()
    {
        var service = CriarServico();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.SolicitarTrocaEmailAsync(
                1,
                new SolicitarTrocaEmailRequestDto
                {
                    NovoEmail = "novo@checkpoint.gg",
                    SenhaAtual = "errada",
                }
            )
        );

        Assert.Empty(_emails.Enviados);
        Assert.Empty(_codigos.Codigos);
    }

    [Fact]
    public async Task SolicitarTrocaEmail_EmailDeOutraConta_LancaConflict()
    {
        var service = CriarServico();

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.SolicitarTrocaEmailAsync(
                1,
                new SolicitarTrocaEmailRequestDto
                {
                    NovoEmail = "cleitin@checkpoint.gg",
                    SenhaAtual = SenhaAtual,
                }
            )
        );

        Assert.Empty(_emails.Enviados);
    }

    [Theory]
    [InlineData("nao-e-email")]
    [InlineData("BRUNO@checkpoint.gg")]
    public async Task SolicitarTrocaEmail_EmailInvalidoOuIgualAtual_LancaValidation(
        string novoEmail
    )
    {
        var service = CriarServico();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.SolicitarTrocaEmailAsync(
                1,
                new SolicitarTrocaEmailRequestDto { NovoEmail = novoEmail, SenhaAtual = SenhaAtual }
            )
        );
    }

    [Fact]
    public async Task ConfirmarTrocaEmail_ComCodigoCorreto_TrocaEmailERetornaTokenNovo()
    {
        var service = CriarServico();
        await service.SolicitarTrocaEmailAsync(
            1,
            new SolicitarTrocaEmailRequestDto
            {
                NovoEmail = "novo@checkpoint.gg",
                SenhaAtual = SenhaAtual,
            }
        );
        var codigo = _codigos.Codigos.Single().Value;

        var resposta = await service.ConfirmarTrocaEmailAsync(
            1,
            new ConfirmarTrocaEmailRequestDto { NovoEmail = "novo@checkpoint.gg", Codigo = codigo }
        );

        Assert.Equal("novo@checkpoint.gg", Bruno.Email);
        Assert.Equal("novo@checkpoint.gg", resposta.Email);
        Assert.False(string.IsNullOrWhiteSpace(resposta.Token));
        Assert.Empty(_codigos.Codigos);
    }

    [Fact]
    public async Task ConfirmarTrocaEmail_EnviaAvisoParaEmailAntigoComNovoMascarado()
    {
        var service = CriarServico();
        await service.SolicitarTrocaEmailAsync(
            1,
            new SolicitarTrocaEmailRequestDto
            {
                NovoEmail = "novo@checkpoint.gg",
                SenhaAtual = SenhaAtual,
            }
        );
        var codigo = _codigos.Codigos.Single().Value;

        await service.ConfirmarTrocaEmailAsync(
            1,
            new ConfirmarTrocaEmailRequestDto { NovoEmail = "novo@checkpoint.gg", Codigo = codigo }
        );

        var aviso = Assert.Single(_emails.Enviados, e =>
            e.Assunto == "O e-mail da sua conta Checkpoint foi alterado"
        );
        Assert.Equal("bruno@checkpoint.gg", aviso.Destinatario);
        Assert.Contains("n***@checkpoint.gg", aviso.Corpo);
        Assert.DoesNotContain("novo@checkpoint.gg", aviso.Corpo);
    }

    [Fact]
    public async Task ConfirmarTrocaEmail_FalhaNoAviso_NaoImpedeATroca()
    {
        var service = CriarServico();
        await service.SolicitarTrocaEmailAsync(
            1,
            new SolicitarTrocaEmailRequestDto
            {
                NovoEmail = "novo@checkpoint.gg",
                SenhaAtual = SenhaAtual,
            }
        );
        var codigo = _codigos.Codigos.Single().Value;
        _emails.Falhar = true;

        var resposta = await service.ConfirmarTrocaEmailAsync(
            1,
            new ConfirmarTrocaEmailRequestDto { NovoEmail = "novo@checkpoint.gg", Codigo = codigo }
        );

        Assert.Equal("novo@checkpoint.gg", Bruno.Email);
        Assert.False(string.IsNullOrWhiteSpace(resposta.Token));
    }

    [Fact]
    public async Task ConfirmarTrocaEmail_CodigoErrado_NaoEnviaAviso()
    {
        var service = CriarServico();
        await service.SolicitarTrocaEmailAsync(
            1,
            new SolicitarTrocaEmailRequestDto
            {
                NovoEmail = "novo@checkpoint.gg",
                SenhaAtual = SenhaAtual,
            }
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ConfirmarTrocaEmailAsync(
                1,
                new ConfirmarTrocaEmailRequestDto
                {
                    NovoEmail = "novo@checkpoint.gg",
                    Codigo = "000000",
                }
            )
        );

        Assert.DoesNotContain(_emails.Enviados, e =>
            e.Assunto == "O e-mail da sua conta Checkpoint foi alterado"
        );
    }

    [Theory]
    [InlineData("lucas.novo@checkpoint.gg", "l*********@checkpoint.gg")]
    [InlineData("a@b.com", "a@b.com")]
    public void MascararEmail_EscondeParteLocal(string email, string esperado)
    {
        Assert.Equal(esperado, ContaService.MascararEmail(email));
    }

    [Fact]
    public async Task SolicitarTrocaEmail_EmailBanido_LancaForbiddenSemEnviarCodigo()
    {
        var service = CriarServico();
        _banidos.Banidos.Add("banido@checkpoint.gg");

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.SolicitarTrocaEmailAsync(
                1,
                new SolicitarTrocaEmailRequestDto
                {
                    NovoEmail = "banido@checkpoint.gg",
                    SenhaAtual = SenhaAtual,
                }
            )
        );

        Assert.Empty(_emails.Enviados);
    }

    [Fact]
    public async Task ConfirmarTrocaEmail_CodigoErrado_NaoTroca()
    {
        var service = CriarServico();
        await service.SolicitarTrocaEmailAsync(
            1,
            new SolicitarTrocaEmailRequestDto
            {
                NovoEmail = "novo@checkpoint.gg",
                SenhaAtual = SenhaAtual,
            }
        );

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ConfirmarTrocaEmailAsync(
                1,
                new ConfirmarTrocaEmailRequestDto
                {
                    NovoEmail = "novo@checkpoint.gg",
                    Codigo = "000000",
                }
            )
        );

        Assert.Equal("bruno@checkpoint.gg", Bruno.Email);
    }

    [Fact]
    public async Task ConfirmarTrocaEmail_CodigoDeOutroUsuario_NaoServe()
    {
        var service = CriarServico();
        await service.SolicitarTrocaEmailAsync(
            1,
            new SolicitarTrocaEmailRequestDto
            {
                NovoEmail = "novo@checkpoint.gg",
                SenhaAtual = SenhaAtual,
            }
        );
        var codigoDoBruno = _codigos.Codigos.Single().Value;

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ConfirmarTrocaEmailAsync(
                2,
                new ConfirmarTrocaEmailRequestDto
                {
                    NovoEmail = "novo@checkpoint.gg",
                    Codigo = codigoDoBruno,
                }
            )
        );
    }

    [Fact]
    public async Task ConfirmarTrocaEmail_EmailOcupadoAposSolicitacao_LancaConflict()
    {
        var service = CriarServico();
        await service.SolicitarTrocaEmailAsync(
            1,
            new SolicitarTrocaEmailRequestDto
            {
                NovoEmail = "novo@checkpoint.gg",
                SenhaAtual = SenhaAtual,
            }
        );
        var codigo = _codigos.Codigos.Single().Value;
        _repository.Usuarios.Single(u => u.Id == 2).Email = "novo@checkpoint.gg";

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.ConfirmarTrocaEmailAsync(
                1,
                new ConfirmarTrocaEmailRequestDto
                {
                    NovoEmail = "novo@checkpoint.gg",
                    Codigo = codigo,
                }
            )
        );

        Assert.Equal("bruno@checkpoint.gg", Bruno.Email);
    }

    // ---------- Exclusão ----------

    [Fact]
    public async Task ExcluirConta_ComSenhaCorreta_MarcaDeletadaELiberaEmail()
    {
        var service = CriarServico();

        await service.ExcluirContaAsync(1, new ExcluirContaRequestDto { Senha = SenhaAtual });

        Assert.True(Bruno.ContaDeletada);
        Assert.Null(await _repository.ObterSituacaoAsync(1));
        Assert.False(await _repository.EmailEmUsoAsync("bruno@checkpoint.gg"));
    }

    [Fact]
    public async Task ExcluirConta_SenhaIncorreta_NaoExclui()
    {
        var service = CriarServico();

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.ExcluirContaAsync(1, new ExcluirContaRequestDto { Senha = "errada" })
        );

        Assert.False(Bruno.ContaDeletada);
    }

    [Fact]
    public async Task ContaExcluida_NaoPodeMaisAlterarSenhaNemExcluirDeNovo()
    {
        var service = CriarServico();
        await service.ExcluirContaAsync(1, new ExcluirContaRequestDto { Senha = SenhaAtual });

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.AlterarSenhaAsync(
                1,
                new AlterarSenhaRequestDto { SenhaAtual = SenhaAtual, NovaSenha = "senha-nova" }
            )
        );
        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.ExcluirContaAsync(1, new ExcluirContaRequestDto { Senha = SenhaAtual })
        );
    }
}
