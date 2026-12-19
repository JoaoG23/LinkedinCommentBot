using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Serilog;

namespace LinkedinCommentBot.Core;

public class LocalizadorElemento(IWebDriver navegador, ILogger logger, TimeSpan tempoMaximoEspera)
{
    private const string SeletorElementosClicaveis = "button, a, [role='button'], [type='submit'], [type='button']";

    private sealed record ResultadoBusca(IReadOnlyList<IWebElement> ListaElementos, EstrategiaLocalizacao Estrategia);

    public IWebElement Localizar(
        string nomeElemento, IReadOnlyList<EstrategiaLocalizacao> listaEstrategias, ISearchContext? raiz = null) =>
        AguardarElementos(nomeElemento, listaEstrategias, raiz ?? navegador)[0];

    /// <summary>
    /// Aguarda o primeiro elemento e, se houver menos que a quantidade desejada, rola até o último
    /// para carregar mais (listas com carregamento sob demanda). Se parar de carregar, devolve o que achou.
    /// </summary>
    public IReadOnlyList<IWebElement> LocalizarVarios(
        string nomeElemento, IReadOnlyList<EstrategiaLocalizacao> listaEstrategias, int quantidadeDesejada)
    {
        var listaElementos = AguardarElementos(nomeElemento, listaEstrategias, navegador);

        while (listaElementos.Count < quantidadeDesejada)
        {
            var quantidadeAnterior = listaElementos.Count;
            RolarAteElemento(listaElementos[^1]);

            var listaAtualizada = AguardarMaisElementos(listaEstrategias, quantidadeAnterior);
            if (listaAtualizada is null)
            {
                logger.Warning(
                    "'{Elemento}': encontrados apenas {Quantidade} de {QuantidadeDesejada} desejados; nada novo carregou em {Segundos:0}s",
                    nomeElemento, quantidadeAnterior, quantidadeDesejada, tempoMaximoEspera.TotalSeconds);
                break;
            }

            listaElementos = listaAtualizada;
        }

        return listaElementos;
    }

    /// <summary>Busca imediata (sem espera) dentro de uma raiz; devolve lista vazia se não achar.</summary>
    public IReadOnlyList<IWebElement> BuscarTodos(
        string nomeElemento, IReadOnlyList<EstrategiaLocalizacao> listaEstrategias, ISearchContext raiz)
    {
        var resultado = BuscarEmCascata(listaEstrategias, raiz);
        if (resultado is null)
        {
            return [];
        }

        logger.Information("Elemento '{Elemento}' localizado pela estratégia: {Estrategia}", nomeElemento, resultado.Estrategia.Descricao);
        return resultado.ListaElementos;
    }

    public void RolarAteElemento(IWebElement elemento) =>
        ((IJavaScriptExecutor)navegador).ExecuteScript("arguments[0].scrollIntoView({block: 'center'});", elemento);

    public void Clicar(IWebElement elemento)
    {
        RolarAteElemento(elemento);

        try
        {
            elemento.Click();
        }
        catch (ElementClickInterceptedException)
        {
            logger.Warning("Clique interceptado; usando clique via JavaScript");
            ((IJavaScriptExecutor)navegador).ExecuteScript("arguments[0].click();", elemento);
        }
    }

    /// <summary>Espera explícita por uma condição; devolve false se o tempo máximo acabar.</summary>
    public bool Aguardar(Func<bool> condicao)
    {
        try
        {
            return CriarEspera().Until(_ => condicao());
        }
        catch (WebDriverTimeoutException)
        {
            return false;
        }
    }

    public void AguardarDesaparecer(IWebElement elemento)
    {
        if (!Aguardar(() => ElementoSumiu(elemento)))
        {
            logger.Warning("Elemento continuou visível após {Segundos:0}s", tempoMaximoEspera.TotalSeconds);
        }
    }

    private static bool ElementoSumiu(IWebElement elemento)
    {
        try
        {
            return !elemento.Displayed;
        }
        catch (StaleElementReferenceException)
        {
            return true;
        }
    }

    private WebDriverWait CriarEspera()
    {
        var espera = new WebDriverWait(navegador, tempoMaximoEspera);
        espera.IgnoreExceptionTypes(typeof(StaleElementReferenceException));
        return espera;
    }

    private IReadOnlyList<IWebElement> AguardarElementos(
        string nomeElemento, IReadOnlyList<EstrategiaLocalizacao> listaEstrategias, ISearchContext raiz)
    {
        try
        {
            var resultado = CriarEspera().Until(_ => BuscarEmCascata(listaEstrategias, raiz))!;
            logger.Information("Elemento '{Elemento}' localizado pela estratégia: {Estrategia}", nomeElemento, resultado.Estrategia.Descricao);
            return resultado.ListaElementos;
        }
        catch (WebDriverTimeoutException excecaoTimeout)
        {
            var descricaoEstrategias = string.Join("; ", listaEstrategias.Select(estrategia => estrategia.Descricao));
            throw new ElementoNaoEncontradoException(
                $"Elemento '{nomeElemento}' não encontrado após {tempoMaximoEspera.TotalSeconds:0}s. " +
                $"Estratégias tentadas: {descricaoEstrategias}. URL atual: {navegador.Url}",
                excecaoTimeout);
        }
    }

    private IReadOnlyList<IWebElement>? AguardarMaisElementos(IReadOnlyList<EstrategiaLocalizacao> listaEstrategias, int quantidadeAnterior)
    {
        try
        {
            return CriarEspera().Until(_ =>
            {
                var resultado = BuscarEmCascata(listaEstrategias, navegador);
                return resultado?.ListaElementos.Count > quantidadeAnterior ? resultado.ListaElementos : null;
            });
        }
        catch (WebDriverTimeoutException)
        {
            return null;
        }
    }

    private ResultadoBusca? BuscarEmCascata(IReadOnlyList<EstrategiaLocalizacao> listaEstrategias, ISearchContext raiz)
    {
        foreach (var estrategia in listaEstrategias)
        {
            var listaElementos = BuscarPorEstrategia(estrategia, raiz);
            if (listaElementos.Count > 0)
            {
                return new ResultadoBusca(listaElementos, estrategia);
            }
        }

        return null;
    }

    private static IReadOnlyList<IWebElement> BuscarPorEstrategia(EstrategiaLocalizacao estrategia, ISearchContext raiz)
    {
        foreach (var atributo in estrategia.ListaAtributos)
        {
            var usaTextoVisivel = atributo == EstrategiaLocalizacao.AtributoTextoVisivel;
            var seletorCandidatos = usaTextoVisivel ? SeletorElementosClicaveis : $"*[{atributo}]";

            var listaEncontrados = raiz.FindElements(By.CssSelector(seletorCandidatos))
                .Where(candidato => CandidatoCorresponde(candidato, estrategia, atributo, usaTextoVisivel))
                .ToList();

            if (listaEncontrados.Count > 0)
            {
                return listaEncontrados;
            }
        }

        return [];
    }

    private static bool CandidatoCorresponde(IWebElement candidato, EstrategiaLocalizacao estrategia, string atributo, bool usaTextoVisivel)
    {
        try
        {
            return candidato.Displayed
                && candidato.Enabled
                && estrategia.Padrao.IsMatch(ObterValorComparado(candidato, atributo, usaTextoVisivel));
        }
        catch (StaleElementReferenceException)
        {
            // Re-render da página removeu o candidato durante a varredura: descarta; a próxima varredura (polling) reencontra.
            return false;
        }
    }

    private static string ObterValorComparado(IWebElement candidato, string atributo, bool usaTextoVisivel) =>
        (usaTextoVisivel ? candidato.Text : candidato.GetAttribute(atributo)) ?? string.Empty;
}
