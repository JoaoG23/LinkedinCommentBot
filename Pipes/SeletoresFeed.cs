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

    private static readonly EstrategiaLocalizacao[] ListaEstrategiasContainerPost =
    [
        new("role = listitem", ["role"], new Regex(@"^listitem$", OpcoesRegex))
    ];

    // Re-localizado a cada uso, pelo texto do post: o feed re-renderiza e reordena os elementos.
    public static IWebElement ObterContainerPost(ContextoPipeline contexto, string textoPost) =>
        contexto.Localizador
            .BuscarTodos("container do post", ListaEstrategiasContainerPost, contexto.Navegador)
            .FirstOrDefault(container => ContemTextoDoPost(contexto, container, textoPost))
        ?? throw new ElementoNaoEncontradoException($"Post não está mais no feed. URL atual: {contexto.Navegador.Url}");

    private static bool ContemTextoDoPost(ContextoPipeline contexto, IWebElement container, string textoPost) =>
        contexto.Localizador
            .BuscarTodos("texto do post", ListaEstrategiasTextoPost, container)
            .Select(caixaTexto => PostLinkedin.NormalizarTexto(caixaTexto.Text))
            // StartsWith: o post pode voltar recolhido ("… mais") após um re-render.
            .Any(textoCaixa => textoCaixa.Length > 0 && textoPost.StartsWith(textoCaixa, StringComparison.Ordinal));
}
