using System.Text.RegularExpressions;
using LinkedinCommentBot.Core;
using LinkedinCommentBot.Core.Models;
using OpenQA.Selenium;
using static LinkedinCommentBot.Pipes.SeletoresFeed;

namespace LinkedinCommentBot.Pipes;

public class EtapaBuscarPosts : IEtapaPipeline
{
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

        // Filtra antes de ler: expandir o "… mais" re-renderiza o feed e invalidaria a verificação dos seguintes.
        var listaTextosPrincipais = listaCaixasTexto.Where(caixaTexto => EhTextoPrincipalDoPost(contexto, caixaTexto)).ToList();
        var quantidadeDescartada = listaCaixasTexto.Count - listaTextosPrincipais.Count;
        if (quantidadeDescartada > 0)
        {
            contexto.Logger.Information("{Quantidade} texto(s) ignorado(s) por serem comentários de prévia, não posts", quantidadeDescartada);
        }

        contexto.ListaPostsEncontrados = listaTextosPrincipais
            .Take(contexto.LimitePosts)
            .Select((caixaTexto, indice) => LerPost(contexto, caixaTexto, indice + 1))
            .ToList();

        contexto.Logger.Information("{Quantidade} post(s) lido(s)", contexto.ListaPostsEncontrados.Count);
        return Task.CompletedTask;
    }

    private static PostLinkedin LerPost(ContextoPipeline contexto, IWebElement caixaTexto, int numeroPost)
    {
        ExpandirTextoSeNecessario(contexto, caixaTexto);

        var textoPost = PostLinkedin.NormalizarTexto(caixaTexto.Text);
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

        contexto.Localizador.Clicar(botaoVerMais);
        contexto.Localizador.AguardarDesaparecer(botaoVerMais);
    }
}
