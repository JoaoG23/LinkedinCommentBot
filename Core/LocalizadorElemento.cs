using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Serilog;

namespace LinkedinCommentBot.Core;

public class LocalizadorElemento(IWebDriver navegador, ILogger logger, TimeSpan tempoMaximoEspera)
{
    private const string SeletorElementosClicaveis = "button, a, [role='button'], [type='submit'], [type='button']";

    public IWebElement Localizar(string nomeElemento, IReadOnlyList<EstrategiaLocalizacao> listaEstrategias)
    {
        var espera = new WebDriverWait(navegador, tempoMaximoEspera);
        espera.IgnoreExceptionTypes(typeof(StaleElementReferenceException));

        try
        {
            return espera.Until(_ => TentarEstrategiasEmCascata(nomeElemento, listaEstrategias))!;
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

    private IWebElement? TentarEstrategiasEmCascata(string nomeElemento, IReadOnlyList<EstrategiaLocalizacao> listaEstrategias)
    {
        foreach (var estrategia in listaEstrategias)
        {
            var elementoEncontrado = BuscarPorEstrategia(estrategia);
            if (elementoEncontrado is null)
            {
                continue;
            }

            logger.Information("Elemento '{Elemento}' localizado pela estratégia: {Estrategia}", nomeElemento, estrategia.Descricao);
            return elementoEncontrado;
        }

        return null;
    }

    private static string ObterValorComparado(IWebElement candidato, string atributo, bool usaTextoVisivel) =>
        (usaTextoVisivel ? candidato.Text : candidato.GetAttribute(atributo)) ?? string.Empty;

    private IWebElement? BuscarPorEstrategia(EstrategiaLocalizacao estrategia)
    {
        foreach (var atributo in estrategia.ListaAtributos)
        {
            var usaTextoVisivel = atributo == EstrategiaLocalizacao.AtributoTextoVisivel;
            var seletorCandidatos = usaTextoVisivel ? SeletorElementosClicaveis : $"*[{atributo}]";
            var listaCandidatos = navegador.FindElements(By.CssSelector(seletorCandidatos));
            var elementoEncontrado = listaCandidatos.FirstOrDefault(candidato =>
                candidato.Displayed
                && candidato.Enabled
                && estrategia.Padrao.IsMatch(ObterValorComparado(candidato, atributo, usaTextoVisivel)));

            if (elementoEncontrado is not null)
            {
                return elementoEncontrado;
            }
        }

        return null;
    }
}
