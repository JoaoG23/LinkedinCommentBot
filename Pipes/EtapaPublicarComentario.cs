using System.Text.RegularExpressions;
using LinkedinCommentBot.Core;
using OpenQA.Selenium;
using static LinkedinCommentBot.Pipes.SeletoresFeed;

namespace LinkedinCommentBot.Pipes;

public class EtapaPublicarComentario : IEtapaPipeline
{
    private const int MaximoTabsAteBotaoEnviar = 10;
    private const int PausaMinimaComentarioMilissegundos = 20_000;
    private const int PausaMaximaComentarioMilissegundos = 35_000;
    private const string PadraoTextoBotaoEnviar = @"^\s*(comentar|comment|publicar|post)\s*$";

    private static readonly EstrategiaLocalizacao[] ListaEstrategiasBotaoAbrirComentario =
    [
        new("aria-label = comentar/comment", ["aria-label"], new Regex(@"^\s*(comentar|comment)\s*$", OpcoesRegex))
    ];

    private static readonly EstrategiaLocalizacao[] ListaEstrategiasEditorComentario =
    [
        new("aria-label = editor de comentário", ["aria-label"], new Regex(@"coment[aá]ri|comment.*editor|editor.*comment", OpcoesRegex)),
        new("aria-placeholder = adicionar comentário", ["aria-placeholder"], new Regex(@"adicion.*coment|add.*comment", OpcoesRegex)),
        new("role = textbox", ["role"], new Regex(@"^textbox$", OpcoesRegex))
    ];

    private static readonly EstrategiaLocalizacao[] ListaEstrategiasBotaoEnviar =
    [
        new("texto visível = comentar/publicar", [EstrategiaLocalizacao.AtributoTextoVisivel], new Regex(PadraoTextoBotaoEnviar, OpcoesRegex))
    ];

    public string Nome => nameof(EtapaPublicarComentario);

    public async Task ExecutarAsync(ContextoPipeline contexto)
    {
        var registroPosts = new RegistroPostsComentados(RegistroPostsComentados.CaminhoPadrao);
        var quantidadeComentados = 0;

        foreach (var post in contexto.ListaPostsEncontrados.Take(contexto.LimitePosts))
        {
            if (string.IsNullOrWhiteSpace(post.TextoPost) || post.ComentarioGerado is null || registroPosts.JaComentado(post.TextoPost))
            {
                contexto.Logger.Information("Post ignorado (sem texto, sem comentário gerado ou já comentado)");
                continue;
            }

            // Tempo de "ler e escrever" antes de cada comentário, para o ritmo não parecer robótico.
            await PausaHumana.AguardarAsync(PausaMinimaComentarioMilissegundos, PausaMaximaComentarioMilissegundos);

            if (TentarComentar(contexto, registroPosts, post.TextoPost, post.ComentarioGerado))
            {
                quantidadeComentados++;
            }
        }

        contexto.Logger.Information("{Quantidade} comentário(s) enviado(s)", quantidadeComentados);
    }

    // Falha em um post não interrompe os demais.
    private bool TentarComentar(
        ContextoPipeline contexto, RegistroPostsComentados registroPosts, string textoPost, string comentario)
    {
        try
        {
            RetryComBackoff.Executar("abrir comentário", contexto.Logger, () => AbrirCaixaComentario(contexto, textoPost));
            RetryComBackoff.Executar("digitar comentário", contexto.Logger, () => DigitarComentario(contexto, textoPost, comentario));
            EnviarComentario(contexto, textoPost);

            // Registra logo após o envio: na dúvida, é melhor não comentar do que comentar duas vezes.
            registroPosts.Registrar(textoPost);
            ConfirmarEnvio(contexto, textoPost, comentario);
            return true;
        }
        catch (Exception excecao) when (excecao is ElementoNaoEncontradoException or WebDriverException)
        {
            contexto.Logger.Error(excecao, "Não foi possível comentar o post: {TrechoPost}", textoPost[..Math.Min(80, textoPost.Length)]);
            ScreenshotDiagnostico.Salvar(contexto.Navegador, contexto.Logger, Nome);
            return false;
        }
    }

    private static void AbrirCaixaComentario(ContextoPipeline contexto, string textoPost)
    {
        var botaoAbrirComentario = contexto.Localizador.Localizar(
            "botão abrir comentário", ListaEstrategiasBotaoAbrirComentario, ObterContainerPost(contexto, textoPost));
        contexto.Localizador.Clicar(botaoAbrirComentario);
    }

    private static void DigitarComentario(ContextoPipeline contexto, string textoPost, string comentario)
    {
        var editorComentario = ObterEditorComentario(contexto, textoPost);
        contexto.Localizador.Clicar(editorComentario);

        // Limpa antes de digitar para uma nova tentativa não duplicar o texto.
        editorComentario.SendKeys(Keys.Control + "a");
        editorComentario.SendKeys(Keys.Delete);
        PausaHumana.Digitar(editorComentario, comentario);
        contexto.Logger.Information("Comentário digitado");
    }

    private static void EnviarComentario(ContextoPipeline contexto, string textoPost)
    {
        try
        {
            RetryComBackoff.Executar("enviar comentário", contexto.Logger, () =>
                contexto.Localizador.Clicar(contexto.Localizador.Localizar(
                    "botão enviar comentário", ListaEstrategiasBotaoEnviar, ObterContainerPost(contexto, textoPost))));
        }
        catch (ElementoNaoEncontradoException excecao)
        {
            contexto.Logger.Warning(excecao, "Botão de envio não localizado; tentando pelo teclado (Tab + Enter)");
            EnviarPeloTeclado(contexto, textoPost);
        }
    }

    private static void EnviarPeloTeclado(ContextoPipeline contexto, string textoPost)
    {
        var elementoFocado = ObterEditorComentario(contexto, textoPost);

        for (var quantidadeTabs = 1; quantidadeTabs <= MaximoTabsAteBotaoEnviar; quantidadeTabs++)
        {
            elementoFocado.SendKeys(Keys.Tab);
            elementoFocado = contexto.Navegador.SwitchTo().ActiveElement();

            if (Regex.IsMatch(elementoFocado.Text, PadraoTextoBotaoEnviar, OpcoesRegex))
            {
                elementoFocado.SendKeys(Keys.Enter);
                return;
            }
        }

        throw new ElementoNaoEncontradoException(
            $"Botão enviar comentário não alcançado com {MaximoTabsAteBotaoEnviar} Tabs. URL atual: {contexto.Navegador.Url}");
    }

    private static void ConfirmarEnvio(ContextoPipeline contexto, string textoPost, string comentario)
    {
        var comentarioEnviado = contexto.Localizador.Aguardar(() =>
            contexto.Localizador
                .BuscarTodos("editor de comentário", ListaEstrategiasEditorComentario, ObterContainerPost(contexto, textoPost))
                .All(editor => !editor.Text.Contains(comentario, StringComparison.Ordinal)));

        if (comentarioEnviado)
        {
            contexto.Logger.Information("Comentário enviado");
            return;
        }

        contexto.Logger.Warning("Envio não confirmado: o texto continua no editor. Verifique o post manualmente");
        ScreenshotDiagnostico.Salvar(contexto.Navegador, contexto.Logger, nameof(EtapaPublicarComentario));
    }

    private static IWebElement ObterEditorComentario(ContextoPipeline contexto, string textoPost) =>
        contexto.Localizador.Localizar("editor de comentário", ListaEstrategiasEditorComentario, ObterContainerPost(contexto, textoPost));
}
