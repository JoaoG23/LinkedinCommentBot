using LinkedinCommentBot.Core;

namespace LinkedinCommentBot.Pipes;

public class EtapaLogin : IEtapaPipeline
{
    private const string UrlLoginLinkedin = "https://www.linkedin.com/login";

    public string Nome => nameof(EtapaLogin);

    public Task ExecutarAsync(ContextoPipeline contexto)
    {
        contexto.Logger.Information("Navegando para {Url}", UrlLoginLinkedin);
        contexto.Navegador.Navigate().GoToUrl(UrlLoginLinkedin);
        
        return Task.CompletedTask;
    }
}
