using System.Text.RegularExpressions;
using LinkedinCommentBot.Core;
using LinkedinCommentBot.Core.Models;
using OpenQA.Selenium;

namespace LinkedinCommentBot.Pipes;

public class EtapaBuscarPosts : IEtapaPipeline
{
    private const RegexOptions OpcoesRegex = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private const string PadraoSufixoVerMais = @"\s*(…|\.{3})\s*(mais|more)\s*$";

    // Da mais estável para a mais frágil. Não depende da tag nem de classes/ids gerados.
    private static readonly EstrategiaLocalizacao[] ListaEstrategiasTextoPost =
    [
        new("data-testid = expandable-text-box", ["data-testid"], new Regex(@"^expandable-text-box$", OpcoesRegex))
    ];

    private static readonly EstrategiaLocalizacao[] ListaEstrategiasBotaoVerMais =
    [
        new("data-testid = expandable-text-button", ["data-testid"], new Regex(@"^expandable-text-button$", OpcoesRegex)),
        new("texto visível = … mais / see more", [EstrategiaLocalizacao.AtributoTextoVisivel], new Regex(@"^\s*(…|\.{3})?\s*(mais|see more)\s*$", OpcoesRegex))
    ];

    public string Nome => nameof(EtapaBuscarPosts);

    public Task ExecutarAsync(ContextoPipeline contexto)
    {
        contexto.Logger.Information("Buscando até {LimitePosts} posts no feed", contexto.LimitePosts);

        var listaCaixasTexto = contexto.Localizador.LocalizarVarios("texto dos posts", ListaEstrategiasTextoPost, contexto.LimitePosts);

        contexto.ListaPostsEncontrados = listaCaixasTexto
            .Take(contexto.LimitePosts)
            .Select((caixaTexto, indice) => LerPost(contexto, caixaTexto, indice + 1))
            .ToList();

        contexto.Logger.Information("{Quantidade} post(s) lido(s)", contexto.ListaPostsEncontrados.Count);
        return Task.CompletedTask;
    }

    private static PostLinkedin LerPost(ContextoPipeline contexto, IWebElement caixaTexto, int numeroPost)
    {
        ExpandirTextoSeNecessario(contexto, caixaTexto);

        var textoPost = Regex.Replace(caixaTexto.Text, PadraoSufixoVerMais, string.Empty, OpcoesRegex).Trim();
        contexto.Logger.Information("Post {NumeroPost}/{LimitePosts}:{NovaLinha}{TextoPost}",
            numeroPost, contexto.LimitePosts, Environment.NewLine, textoPost);

        return new PostLinkedin { TextoPost = textoPost };
    }

    private static void ExpandirTextoSeNecessario(ContextoPipeline contexto, IWebElement caixaTexto)
    {
        var botaoVerMais = contexto.Localizador.BuscarTodos("botão … mais", ListaEstrategiasBotaoVerMais, caixaTexto).FirstOrDefault();
        if (botaoVerMais is null)
        {
            return;
        }

        contexto.Localizador.RolarAteElemento(botaoVerMais);
        Clicar(contexto, botaoVerMais);
        contexto.Localizador.AguardarDesaparecer(botaoVerMais);
    }

    private static void Clicar(ContextoPipeline contexto, IWebElement botao)
    {
        try
        {
            botao.Click();
        }
        catch (ElementClickInterceptedException)
        {
            contexto.Logger.Warning("Clique interceptado no botão … mais; usando clique via JavaScript");
            ((IJavaScriptExecutor)contexto.Navegador).ExecuteScript("arguments[0].click();", botao);
        }
    }
}
