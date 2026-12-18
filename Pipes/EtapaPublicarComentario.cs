using LinkedinCommentBot.Core;

namespace LinkedinCommentBot.Pipes;

public class EtapaPublicarComentario : IEtapaPipeline
{
    public string Nome => nameof(EtapaPublicarComentario);

    public Task ExecutarAsync(ContextoPipeline contexto)
    {
        // TODO: comentar nos posts de contexto.ListaPostsEncontrados (idempotente, ver CLAUDE.md).
        throw new NotImplementedException();
    }
}
