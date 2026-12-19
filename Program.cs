using LinkedinCommentBot.Core;
using LinkedinCommentBot.Pipes;
using OpenQA.Selenium;
using Microsoft.Extensions.Configuration;
using OpenQA.Selenium.Chrome;

await using var logger = ConfiguracaoLog.CriarLogger();

const string ChaveConfiguracaoEmail = "Linkedin:Email";
const string ChaveConfiguracaoSenha = "Linkedin:Senha";
const string ChaveConfiguracaoLimitePosts = "Linkedin:LimitePosts";
const string ChaveConfiguracaoApiIa = "ApiKeyGoogleStudio";
const string ChaveConfiguracaoModelosIa = "ModelosIa";
var tempoMaximoEspera = TimeSpan.FromSeconds(15);

try
{
    var configuracao = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: true)
        .AddJsonFile("appsettings.Development.json", optional: true)
        .AddUserSecrets<Program>(optional: true)
        .AddEnvironmentVariables()
        .Build();

    var emailLinkedin = ObterConfiguracaoObrigatoria(configuracao, ChaveConfiguracaoEmail);
    var senhaLinkedin = ObterConfiguracaoObrigatoria(configuracao, ChaveConfiguracaoSenha);
    var textoLimitePosts = ObterConfiguracaoObrigatoria(configuracao, ChaveConfiguracaoLimitePosts);
    if (!int.TryParse(textoLimitePosts, out var limitePosts) || limitePosts <= 0)
    {
        throw new InvalidOperationException($"Configuração {ChaveConfiguracaoLimitePosts} deve ser um número inteiro maior que zero.");
    }

    var chaveApiIa = ObterConfiguracaoObrigatoria(configuracao, ChaveConfiguracaoApiIa);
    var listaModelosIa = ObterConfiguracaoObrigatoria(configuracao, ChaveConfiguracaoModelosIa)
        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    using var clienteIa = new ClienteGemini(chaveApiIa, listaModelosIa, logger);

    var opcoesNavegador = new ChromeOptions();
    opcoesNavegador.AddArgument("--start-maximized");

    using IWebDriver navegador = new ChromeDriver(opcoesNavegador);
    var contexto = new ContextoPipeline
    {
        Navegador = navegador,
        Logger = logger,
        Localizador = new LocalizadorElemento(navegador, logger, tempoMaximoEspera),
        EmailLinkedin = emailLinkedin,
        SenhaLinkedin = senhaLinkedin,
        LimitePosts = limitePosts,
        ClienteIa = clienteIa
    };

    var executor = new ExecutorPipeline([
        new EtapaLogin(),
        new EtapaBuscarPosts(),
        new EtapaGerarComentario(),
        new EtapaCurtirPost(),
        new EtapaPublicarComentario(),
        new EtapaEncerrarNavegador()
    ]);

    await executor.ExecutarAsync(contexto);
}
catch (Exception excecao)
{
    logger.Fatal(excecao, "Execução encerrada por erro não tratado");
    Environment.ExitCode = 1;
}

static string ObterConfiguracaoObrigatoria(IConfiguration configuracao, string chave)
{
    var valorConfiguracao = configuracao[chave];
    if (string.IsNullOrWhiteSpace(valorConfiguracao))
    {
        var variavelAmbiente = chave.Replace(":", "__");
        throw new InvalidOperationException(
            $"Configuração {chave} não definida (appsettings.Development.json ou variável de ambiente {variavelAmbiente}).");
    }

    return valorConfiguracao;
}
