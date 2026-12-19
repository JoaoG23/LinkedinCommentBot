using LinkedinCommentBot.Core;
using LinkedinCommentBot.Pipes;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

await using var logger = ConfiguracaoLog.CriarLogger();

const string VariavelAmbienteEmail = "LINKEDIN_EMAIL";
var tempoMaximoEspera = TimeSpan.FromSeconds(15);

try
{
    var emailLinkedin = Environment.GetEnvironmentVariable(VariavelAmbienteEmail);
    if (string.IsNullOrWhiteSpace(emailLinkedin))
    {
        throw new InvalidOperationException($"Variável de ambiente {VariavelAmbienteEmail} não definida.");
    }

    var opcoesNavegador = new ChromeOptions();
    opcoesNavegador.AddArgument("--start-maximized");

    using IWebDriver navegador = new ChromeDriver(opcoesNavegador);
    var contexto = new ContextoPipeline
    {
        Navegador = navegador,
        Logger = logger,
        Localizador = new LocalizadorElemento(navegador, logger, tempoMaximoEspera),
        EmailLinkedin = emailLinkedin
    };

    var executor = new ExecutorPipeline([
        new EtapaLogin()
        // new EtapaBuscarPosts(),
        // new EtapaPublicarComentario()
    ]);

    await executor.ExecutarAsync(contexto);

    logger.Information("Título da página: {Titulo}", navegador.Title);
    Console.ReadLine();
}
catch (Exception excecao)
{
    logger.Fatal(excecao, "Execução encerrada por erro não tratado");
    Environment.ExitCode = 1;
}
