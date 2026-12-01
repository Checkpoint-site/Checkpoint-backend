using Api.Comandos;
using Api.Endpoints.Cadastro;
using Api.Endpoints.Catalogo;
using Api.Endpoints.Recomendacoes;
using Api.Endpoints.Conta;
using Api.Endpoints.Denuncias;
using Api.Endpoints.Diario;
using Api.Endpoints.Estantes;
using Api.Endpoints.Login;
using Api.Endpoints.Moderacao;
using Api.Endpoints.Notificacoes;
using Api.Endpoints.Pesquisa;
using Api.Endpoints.Posts;
using Api.Endpoints.Usuarios;
using Api.Endpoints.Vitrine;
using Api.Extension;
using Api.Middleware;
using DotNetEnv;

Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer()
                .AddConfiguracaoSwagger()
                .AddConfiguracaoCors(builder.Configuration)
                .AddConexaoBanco(builder.Configuration)
                .AddConexaoRedis(builder.Configuration)
                .AddInjecaoDependencia()
                .AddAutenticacaoSeguranca(builder.Configuration);

if (LimpezaCatalogoComando.FoiSolicitado(args) || CorrecaoNotasComando.FoiSolicitado(args))
{
    // Filtro sem categoria registrado depois do appsettings: prevalece sobre o "Default" de lá.
    builder.Logging.AddFilter(level => level >= LogLevel.Warning);
}

var app = builder.Build();

if (LimpezaCatalogoComando.FoiSolicitado(args))
{
    Environment.ExitCode = await LimpezaCatalogoComando.ExecutarAsync(app.Services, args);
    return;
}

if (CorrecaoNotasComando.FoiSolicitado(args))
{
    Environment.ExitCode = await CorrecaoNotasComando.ExecutarAsync(app.Services, args);
    return;
}

app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

app.UseCors(ConfiguracaoCors.NomePoliticaPadrao);

app.UseAuthentication();
app.UseAuthorization();

var api = app.MapGroup("/api/v1")
    .WithTags("API");

api.MapLoginEndpoint();
api.MapCadastroEndpoint();
api.MapModeracaoEndpoint();
api.MapDenunciaEndpoint();
api.MapNotificacaoEndpoint();
api.MapCatalogoEndpoint();
api.MapEstanteEndpoint();
api.MapPostEndpoint();
api.MapDiarioEndpoint();
api.MapVitrineEndpoint();
api.MapRecomendacaoEndpoint();
api.MapUsuarioEndpoint();
api.MapPesquisaEndpoint();
api.MapContaEndpoint();

app.Run();
