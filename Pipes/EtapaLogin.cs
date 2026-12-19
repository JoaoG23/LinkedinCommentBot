using System.Text.RegularExpressions;
using LinkedinCommentBot.Core;

namespace LinkedinCommentBot.Pipes;

public class EtapaLogin : IEtapaPipeline
{
    private const string UrlLoginLinkedin = "https://www.linkedin.com/login";
    private const RegexOptions OpcoesRegex = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    // Da mais estável para a mais frágil. Não depende da tag nem de classes/ids gerados.
    private static readonly EstrategiaLocalizacao[] ListaEstrategiasCampoEmail =
    [
        new("type = email", ["type"], new Regex(@"^email$", OpcoesRegex)),
        new("autocomplete = username/email", ["autocomplete"], new Regex(@"\b(username|email)\b", OpcoesRegex)),
        new("name = session_key/username/email", ["name"], new Regex(@"session_key|username|e-?mail", OpcoesRegex)),
        new("aria-label/placeholder de e-mail ou telefone", ["aria-label", "placeholder"], new Regex(@"e-?mail|telefone|phone", OpcoesRegex))
    ];

    public string Nome => nameof(EtapaLogin);

    public Task ExecutarAsync(ContextoPipeline contexto)
    {
        contexto.Logger.Information("Navegando para {Url}", UrlLoginLinkedin);
        contexto.Navegador.Navigate().GoToUrl(UrlLoginLinkedin);

        var campoEmail = contexto.Localizador.Localizar("campo de e-mail", ListaEstrategiasCampoEmail);
        campoEmail.Clear();
        campoEmail.SendKeys(contexto.EmailLinkedin);
        contexto.Logger.Information("Campo de e-mail preenchido");

        return Task.CompletedTask;
    }
}
