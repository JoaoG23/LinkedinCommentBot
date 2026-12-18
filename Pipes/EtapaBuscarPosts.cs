using LinkedinCommentBot.Core;

namespace LinkedinCommentBot.Pipes;

public class EtapaBuscarPosts : IEtapaPipeline
{
    public string Nome => nameof(EtapaBuscarPosts);

    public Task ExecutarAsync(ContextoPipeline contexto)
    {
        // TODO: localizar posts usando o finder robusto (ver CLAUDE.md) e preencher contexto.ListaPostsEncontrados.
        throw new NotImplementedException();
    }
}
