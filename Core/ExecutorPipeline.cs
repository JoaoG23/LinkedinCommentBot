namespace LinkedinCommentBot.Core;

public class ExecutorPipeline(IEnumerable<IEtapaPipeline> listaEtapas)
{
    public async Task ExecutarAsync(ContextoPipeline contexto)
    {
        foreach (var etapa in listaEtapas)
        {
            Console.WriteLine($"Executando etapa: {etapa.Nome}");
            await etapa.ExecutarAsync(contexto);
        }
    }
}
