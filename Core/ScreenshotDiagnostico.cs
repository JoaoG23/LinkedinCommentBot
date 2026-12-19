using OpenQA.Selenium;
using Serilog;

namespace LinkedinCommentBot.Core;

public static class ScreenshotDiagnostico
{
    public static void Salvar(IWebDriver navegador, ILogger logger, string nomeOrigem)
    {
        if (navegador is not ITakesScreenshot navegadorComScreenshot)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(ConfiguracaoLog.CaminhoPastaLogs);
            var caminhoArquivo = Path.Combine(
                ConfiguracaoLog.CaminhoPastaLogs,
                $"erro-{nomeOrigem}-{DateTime.Now:yyyyMMdd-HHmmss}.png");
            navegadorComScreenshot.GetScreenshot().SaveAsFile(caminhoArquivo);
            logger.Information("Screenshot de diagnóstico salvo em {CaminhoArquivo}", caminhoArquivo);
        }
        catch (Exception excecao) when (excecao is WebDriverException or IOException)
        {
            logger.Warning(excecao, "Não foi possível salvar o screenshot de diagnóstico");
        }
    }
}
