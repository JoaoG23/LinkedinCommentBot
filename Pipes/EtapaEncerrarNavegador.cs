using LinkedinCommentBot.Core;

namespace LinkedinCommentBot.Pipes;

public class EtapaEncerrarNavegador : IEtapaPipeline
{
    public string Nome => nameof(EtapaEncerrarNavegador);

    public Task ExecutarAsync(ContextoPipeline contexto)
    {
        contexto.Logger.Information("Encerrando o navegador");
        contexto.Navegador.Quit();
        return Task.CompletedTask;
    }
}
