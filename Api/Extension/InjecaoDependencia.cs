using Api.Services;
using Application.Factories;
using Application.Interfaces;
using Application.Services;
using Application.Strategies.Algoritmos;
using Application.Strategies.Busca;
using Application.Strategies.Estantes;
using Domain.Interfaces.Repository;
using Domain.Interfaces.Services;
using Persistence.Repository;
using Persistence.Services;

namespace Api.Extension;

public static class InjecaoDependencia
{
    public static IServiceCollection AddInjecaoDependencia(this IServiceCollection services)
    {
        services.AddHostedService<AdminBootstrapHostedService>();

        services.AddScoped<ILoginRepository, LoginRepository>();
        services.AddScoped<ILoginService, LoginService>();

        services.AddScoped<ICadastroRepository, CadastroRepository>();
        services.AddScoped<ICodigoVerificacaoService, RedisCodigoVerificacaoService>();
        services.AddScoped<IEmailService, SmtpEmailService>();

        services.AddHttpClient<IModeracaoFotoService, OpenAiModeracaoFotoService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddScoped<ICadastroService, CadastroService>();

        services.AddScoped<IContaRepository, ContaRepository>();
        services.AddScoped<IContaService, ContaService>();
        services.AddScoped<IEmailBanidoRepository, EmailBanidoRepository>();

        services.AddScoped<IModeracaoRepository, ModeracaoRepository>();
        services.AddScoped<IModeracaoService, ModeracaoService>();

        services.AddScoped<IDenunciaRepository, DenunciaRepository>();
        services.AddScoped<IDenunciaService, DenunciaService>();

        services.AddScoped<ISolicitacaoModeradorRepository, SolicitacaoModeradorRepository>();
        services.AddScoped<ISolicitacaoModeradorService, SolicitacaoModeradorService>();

        services.AddScoped<ICatalogoRepository, CatalogoRepository>();
        services.AddScoped<IEstanteRepository, EstanteRepository>();
        services.AddScoped<IEngajamentoLoggerRepository, EngajamentoLoggerRepository>();
        services.AddScoped<IRecomendacaoRepository, RecomendacaoRepository>();
        services.AddScoped<IPostRepository, PostRepository>();
        services.AddScoped<IDiarioRepository, DiarioRepository>();
        services.AddScoped<INotificacaoRepository, NotificacaoRepository>();
        services.AddScoped<IUsuarioPerfilRepository, UsuarioPerfilRepository>();
        services.AddScoped<IPesquisaRepository, PesquisaRepository>();
        services.AddScoped<ILimpezaCatalogoRepository, LimpezaCatalogoRepository>();
        services.AddScoped<ICatalogoCacheService, RedisCatalogoCacheService>();

        static void ConfigurarClienteSteam(HttpClient client)
        {
            client.BaseAddress = new Uri("https://store.steampowered.com/api/");
            client.Timeout = TimeSpan.FromSeconds(10);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("CheckpointBackend/1.0");
        }

        services.AddHttpClient<ISteamStoreService, SteamStoreService>(ConfigurarClienteSteam);
        services.AddHttpClient<ISteamClassificacaoAppService, SteamStoreService>(
            ConfigurarClienteSteam
        );

        services.AddScoped<EstrategiaBuscaCatalogo, BuscaPorNomeStrategy>();
        services.AddScoped<EstrategiaBuscaCatalogo, BuscaPorAnoStrategy>();
        services.AddScoped<EstrategiaBuscaCatalogo, BuscaPorAutorStrategy>();
        services.AddScoped<IBuscaCatalogoStrategyFactory, BuscaCatalogoStrategyFactory>();

        services.AddScoped<AlgoritmoCuradoriaCatalogo, AlgoritmoPopularidadeJogo>();
        services.AddScoped<AlgoritmoCuradoriaCatalogo, AlgoritmoTendenciaGenero>();
        services.AddScoped<AlgoritmoCuradoriaCatalogo, AlgoritmoCustoBeneficio>();
        services.AddScoped<IAlgoritmoCuradoriaFactory, AlgoritmoCuradoriaFactory>();
        services.AddScoped<IRecomendacaoService, RecomendacaoService>();

        services.AddScoped<RegraEstanteCatalogo, RegraEstanteFavoritos>();
        services.AddScoped<RegraEstanteCatalogo, RegraEstantePretendeJogar>();
        services.AddScoped<IRegraEstanteFactory, RegraEstanteFactory>();

        services.AddScoped<ICatalogoService, CatalogoService>();
        services.AddScoped<IEstanteService, EstanteService>();
        services.AddScoped<IPostService, PostService>();
        services.AddScoped<IDiarioService, DiarioService>();
        services.AddScoped<INotificacaoService, NotificacaoService>();
        services.AddScoped<IVitrineService, VitrineService>();
        services.AddScoped<IUsuarioPerfilService, UsuarioPerfilService>();
        services.AddScoped<IPesquisaService, PesquisaService>();
        services.AddScoped<ILimpezaCatalogoService, LimpezaCatalogoService>();
        services.AddScoped<ICorrecaoNotasService, CorrecaoNotasService>();

        return services;
    }
}
