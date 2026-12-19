using OpenQA.Selenium;
using Serilog;

namespace LinkedinCommentBot.Core;

/// <summary>
/// Repete ações instáveis (elemento obsoleto por re-render da página, clique interceptado)
/// com espera crescente. A ação deve re-localizar os elementos que usa e poder ser repetida sem efeito duplicado.
/// </summary>
public static class RetryComBackoff
{
    private const int MaximoTentativasPadrao = 3;
    private const int AtrasoInicialMilissegundos = 300;

    public static void Executar(string descricaoAcao, ILogger logger, Action acao, int maximoTentativas = MaximoTentativasPadrao)
    {
        for (var numeroTentativa = 1; ; numeroTentativa++)
        {
            try
            {
                acao();
                return;
            }
            catch (Exception excecao) when (EhFalhaTransitoria(excecao) && numeroTentativa < maximoTentativas)
            {
                var atrasoMilissegundos = AtrasoInicialMilissegundos * (1 << (numeroTentativa - 1));
                logger.Warning("{Acao}: {TipoExcecao} na tentativa {Tentativa}/{Maximo}; nova tentativa em {Atraso} ms",
                    descricaoAcao, excecao.GetType().Name, numeroTentativa, maximoTentativas, atrasoMilissegundos);

                // Backoff entre tentativas (não é sincronização com a página).
                Thread.Sleep(atrasoMilissegundos);
            }
        }
    }

    private static bool EhFalhaTransitoria(Exception excecao) =>
        excecao is StaleElementReferenceException or ElementClickInterceptedException;
}
