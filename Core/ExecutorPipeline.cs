using System.Diagnostics;
using OpenQA.Selenium;

namespace LinkedinCommentBot.Core;

public class ExecutorPipeline(IEnumerable<IEtapaPipeline> listaEtapas)
{
    public async Task ExecutarAsync(ContextoPipeline contexto)
    {
        var logger = contexto.Logger;
        var cronometroPipeline = Stopwatch.StartNew();
        logger.Information("Pipeline iniciado");

        foreach (var etapa in listaEtapas)
        {
            await ExecutarEtapaAsync(etapa, contexto);
        }

        logger.Information("Pipeline finalizado em {DuracaoMs} ms", cronometroPipeline.ElapsedMilliseconds);
    }

    private static async Task ExecutarEtapaAsync(IEtapaPipeline etapa, ContextoPipeline contexto)
    {
        var logger = contexto.Logger;
        var cronometroEtapa = Stopwatch.StartNew();
        logger.Information("[{Etapa}] Iniciada", etapa.Nome);

        try
        {
            await etapa.ExecutarAsync(contexto);
            logger.Information("[{Etapa}] Concluída em {DuracaoMs} ms", etapa.Nome, cronometroEtapa.ElapsedMilliseconds);
        }
        catch (Exception excecao)
        {
            logger.Error(excecao, "[{Etapa}] Falhou após {DuracaoMs} ms. URL atual: {UrlAtual}",
                etapa.Nome, cronometroEtapa.ElapsedMilliseconds, ObterUrlAtual(contexto.Navegador));
            ScreenshotDiagnostico.Salvar(contexto.Navegador, logger, etapa.Nome);
            throw;
        }
    }

    private static string ObterUrlAtual(IWebDriver navegador)
    {
        try
        {
            return navegador.Url;
        }
        catch (WebDriverException)
        {
            return "(indisponível)";
        }
    }
}
