using System.Text.RegularExpressions;
using LinkedinCommentBot.Core;
using LinkedinCommentBot.Core.Models;
using OpenQA.Selenium;

namespace LinkedinCommentBot.Pipes;

/// <summary>Localização de elementos do feed usada por mais de uma etapa.</summary>
internal static class SeletoresFeed
{
    public const RegexOptions OpcoesRegex = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    public static readonly EstrategiaLocalizacao[] ListaEstrategiasTextoPost =
    [
        new("data-testid = expandable-text-box", ["data-testid"], new Regex(@"^expandable-text-box$", OpcoesRegex))
    ];

    public static readonly EstrategiaLocalizacao[] ListaEstrategiasBotaoAbrirComentario =
    [
        new("aria-label = comentar/comment", ["aria-label"], new Regex(@"^\s*(comentar|comment)\s*$", OpcoesRegex))
    ];

    private static readonly EstrategiaLocalizacao[] ListaEstrategiasContainerPost =
    [
        new("role = listitem", ["role"], new Regex(@"^listitem$", OpcoesRegex))
    ];

    // Relativo à caixa de texto: o listitem mais externo é o post (comentários podem ser listitems aninhados).
    private const string XPathContainerExternoPost = "ancestor::*[@role='listitem'][last()]";

    private const string ScriptElementoVemAntes =
        "return (arguments[0].compareDocumentPosition(arguments[1]) & Node.DOCUMENT_POSITION_FOLLOWING) !== 0;";

    /// <summary>
    /// Indica se a caixa de texto é o texto do autor do post, e não um comentário de prévia exibido no feed:
    /// precisa ser a primeira caixa de texto do post e vir antes do botão "Comentar".
    /// </summary>
    public static bool EhTextoPrincipalDoPost(ContextoPipeline contexto, IWebElement caixaTexto)
    {
        try
        {
            var containerPost = caixaTexto.FindElements(By.XPath(XPathContainerExternoPost)).FirstOrDefault();
            if (containerPost is null)
            {
                // Layout sem container reconhecível: não descarta, para o bot continuar funcionando.
                return true;
            }

            var primeiraCaixaTexto = contexto.Localizador
                .BuscarTodos("texto do post", ListaEstrategiasTextoPost, containerPost)
                .FirstOrDefault();
            if (!caixaTexto.Equals(primeiraCaixaTexto))
            {
                return false;
            }

            var botaoAbrirComentario = contexto.Localizador
                .BuscarTodos("botão abrir comentário", ListaEstrategiasBotaoAbrirComentario, containerPost)
                .FirstOrDefault();
            return botaoAbrirComentario is null || ElementoVemAntes(contexto, caixaTexto, botaoAbrirComentario);
        }
        catch (StaleElementReferenceException)
        {
            // Re-render removeu o elemento durante a verificação: descarta em vez de arriscar comentário duplicado.
            return false;
        }
    }

    private static bool ElementoVemAntes(ContextoPipeline contexto, IWebElement elemento, IWebElement elementoReferencia) =>
        ((IJavaScriptExecutor)contexto.Navegador).ExecuteScript(ScriptElementoVemAntes, elemento, elementoReferencia) is true;

    // Re-localizado a cada uso, pelo texto do post: o feed re-renderiza e reordena os elementos.
    public static IWebElement ObterContainerPost(ContextoPipeline contexto, string textoPost) =>
        contexto.Localizador
            .BuscarTodos("container do post", ListaEstrategiasContainerPost, contexto.Navegador)
            .FirstOrDefault(container => ContemTextoDoPost(contexto, container, textoPost))
        ?? throw new ElementoNaoEncontradoException($"Post não está mais no feed. URL atual: {contexto.Navegador.Url}");

    private static bool ContemTextoDoPost(ContextoPipeline contexto, IWebElement container, string textoPost) =>
        contexto.Localizador
            .BuscarTodos("texto do post", ListaEstrategiasTextoPost, container)
            // Só a primeira caixa (texto do autor): comentários de prévia do mesmo post não podem casar.
            .Take(1)
            .Select(caixaTexto => PostLinkedin.NormalizarTexto(caixaTexto.Text))
            // StartsWith: o post pode voltar recolhido ("… mais") após um re-render.
            .Any(textoCaixa => textoCaixa.Length > 0 && textoPost.StartsWith(textoCaixa, StringComparison.Ordinal));
}
