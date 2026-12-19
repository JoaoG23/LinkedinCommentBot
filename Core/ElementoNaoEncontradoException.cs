namespace LinkedinCommentBot.Core;

public class ElementoNaoEncontradoException(string mensagem, Exception? excecaoInterna = null)
    : Exception(mensagem, excecaoInterna);
