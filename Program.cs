using LinkedinCommentBot.Core;
using LinkedinCommentBot.Pipes;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

var opcoesNavegador = new ChromeOptions();
opcoesNavegador.AddArgument("--start-maximized");

using IWebDriver navegador = new ChromeDriver(opcoesNavegador);
var contexto = new ContextoPipeline { Navegador = navegador };

var executor = new ExecutorPipeline([
    new EtapaLogin()
    // new EtapaBuscarPosts(),
    // new EtapaPublicarComentario()
]);

await executor.ExecutarAsync(contexto);

Console.WriteLine(navegador.Title);
Console.ReadLine();
