using LinkedinCommentBot.Core;
using LinkedinCommentBot.Pipes;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

await using var logger = ConfiguracaoLog.CriarLogger();

try
{
    var opcoesNavegador = new ChromeOptions();
    opcoesNavegador.AddArgument("--start-maximized");

    using IWebDriver navegador = new ChromeDriver(opcoesNavegador);
    var contexto = new ContextoPipeline { Navegador = navegador, Logger = logger };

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
