namespace LinkedinCommentBot.Core;

public interface IEtapaPipeline
{
    string Nome { get; }

    Task ExecutarAsync(ContextoPipeline contexto);
}
