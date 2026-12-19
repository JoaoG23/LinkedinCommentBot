using System.Text.RegularExpressions;
using LinkedinCommentBot.Core;

namespace LinkedinCommentBot.Pipes;

public class EtapaLogin : IEtapaPipeline
{
    private const string UrlLoginLinkedin = "https://www.linkedin.com/login";
    private const string PadraoTextoBotaoEntrar = @"^\s*(entrar|sign\s?in|log\s?in)\s*$";
    private const RegexOptions OpcoesRegex = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    // Da mais estável para a mais frágil. Não depende da tag nem de classes/ids gerados.
    private static readonly EstrategiaLocalizacao[] ListaEstrategiasCampoEmail =
    [
        new("type = email", ["type"], new Regex(@"^email$", OpcoesRegex)),
        new("autocomplete = username/email", ["autocomplete"], new Regex(@"\b(username|email)\b", OpcoesRegex)),
        new("name = session_key/username/email", ["name"], new Regex(@"session_key|username|e-?mail", OpcoesRegex)),
        new("aria-label/placeholder de e-mail ou telefone", ["aria-label", "placeholder"], new Regex(@"e-?mail|telefone|phone", OpcoesRegex))
    ];

    private static readonly EstrategiaLocalizacao[] ListaEstrategiasCampoSenha =
    [
        new("type = password", ["type"], new Regex(@"^password$", OpcoesRegex)),
        new("autocomplete = current-password", ["autocomplete"], new Regex(@"password", OpcoesRegex)),
        new("name = session_password/password", ["name"], new Regex(@"session_password|passw(or)?d", OpcoesRegex)),
        new("aria-label/placeholder de senha", ["aria-label", "placeholder"], new Regex(@"senha|passw(or)?d", OpcoesRegex))
    ];

    private static readonly EstrategiaLocalizacao[] ListaEstrategiasBotaoEntrar =
    [
        new("aria-label = entrar/sign in", ["aria-label"], new Regex(PadraoTextoBotaoEntrar, OpcoesRegex)),
        new("texto visível = entrar/sign in", [EstrategiaLocalizacao.AtributoTextoVisivel], new Regex(PadraoTextoBotaoEntrar, OpcoesRegex)),
        new("value = entrar/sign in", ["value"], new Regex(PadraoTextoBotaoEntrar, OpcoesRegex))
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

        var campoSenha = contexto.Localizador.Localizar("campo de senha", ListaEstrategiasCampoSenha);
        campoSenha.Clear();
        campoSenha.SendKeys(contexto.SenhaLinkedin);
        contexto.Logger.Information("Campo de senha preenchido");

        var botaoEntrar = contexto.Localizador.Localizar("botão entrar", ListaEstrategiasBotaoEntrar);
        botaoEntrar.Click();
        contexto.Logger.Information("Botão entrar clicado");

        return Task.CompletedTask;
    }
}
