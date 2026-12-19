using System.Text.RegularExpressions;
using LinkedinCommentBot.Core;
using OpenQA.Selenium;
using static LinkedinCommentBot.Pipes.SeletoresFeed;

namespace LinkedinCommentBot.Pipes;

public class EtapaCurtirPost : IEtapaPipeline
{
    private static readonly Regex PadraoSemReacao = new(@"nenhuma rea[cç][aã]o|no reaction", OpcoesRegex);

    private static readonly EstrategiaLocalizacao[] ListaEstrategiasBotaoReacao =
    [
        new("aria-label = situação do botão de reação", ["aria-label"], new Regex(@"bot[aã]o de rea[cç][aã]o|reaction button", OpcoesRegex)),
        new("aria-label = nenhuma reação", ["aria-label"], PadraoSemReacao)
    ];

    public string Nome => nameof(EtapaCurtirPost);

    public async Task ExecutarAsync(ContextoPipeline contexto)
    {
        var quantidadeCurtidos = 0;

        foreach (var post in contexto.ListaPostsEncontrados.Take(contexto.LimitePosts))
        {
            if (string.IsNullOrWhiteSpace(post.TextoPost))
            {
                continue;
            }

            if (quantidadeCurtidos > 0)
            {
                await PausaHumana.AguardarAsync();
            }

            if (TentarCurtir(contexto, post.TextoPost))
            {
                quantidadeCurtidos++;
            }
        }

        contexto.Logger.Information("{Quantidade} post(s) curtido(s)", quantidadeCurtidos);
    }

    // Falha em um post não interrompe os demais.
    private bool TentarCurtir(ContextoPipeline contexto, string textoPost)
    {
        try
        {
            var curtiu = false;
            // Repetir é seguro: a cada tentativa o estado da reação é verificado antes do clique.
            RetryComBackoff.Executar("curtir post", contexto.Logger, () => curtiu = CurtirSeSemReacao(contexto, textoPost));

            if (curtiu)
            {
                ConfirmarCurtida(contexto, textoPost);
            }

            return curtiu;
        }
        catch (Exception excecao) when (excecao is ElementoNaoEncontradoException or WebDriverException)
        {
            contexto.Logger.Error(excecao, "Não foi possível curtir o post: {TrechoPost}", textoPost[..Math.Min(80, textoPost.Length)]);
            ScreenshotDiagnostico.Salvar(contexto.Navegador, contexto.Logger, Nome);
            return false;
        }
    }

    private static bool CurtirSeSemReacao(ContextoPipeline contexto, string textoPost)
    {
        var botaoReacao = contexto.Localizador.Localizar(
            "botão gostei", ListaEstrategiasBotaoReacao, ObterContainerPost(contexto, textoPost));

        if (!EstaSemReacao(botaoReacao))
        {
            contexto.Logger.Information("Post já possui reação; nada a fazer");
            return false;
        }

        contexto.Localizador.Clicar(botaoReacao);
        return true;
    }

    private static void ConfirmarCurtida(ContextoPipeline contexto, string textoPost)
    {
        var curtidaRegistrada = contexto.Localizador.Aguardar(() =>
            contexto.Localizador
                .BuscarTodos("botão gostei", ListaEstrategiasBotaoReacao, ObterContainerPost(contexto, textoPost))
                .Any(botaoReacao => !EstaSemReacao(botaoReacao)));

        if (curtidaRegistrada)
        {
            contexto.Logger.Information("Post curtido");
            return;
        }

        contexto.Logger.Warning("Curtida não confirmada. Verifique o post manualmente");
        ScreenshotDiagnostico.Salvar(contexto.Navegador, contexto.Logger, nameof(EtapaCurtirPost));
    }

    private static bool EstaSemReacao(IWebElement botaoReacao) =>
        PadraoSemReacao.IsMatch(botaoReacao.GetAttribute("aria-label") ?? string.Empty);
}
