using LinkedinCommentBot.Core.Models;
using OpenQA.Selenium;
using Serilog;

namespace LinkedinCommentBot.Core;

public class ContextoPipeline
{
    public required IWebDriver Navegador { get; init; }

    public required ILogger Logger { get; init; }

    public required LocalizadorElemento Localizador { get; init; }

    public required string EmailLinkedin { get; init; }

    public required string SenhaLinkedin { get; init; }

    public required int LimitePosts { get; init; }

    public required string MensagemComentario { get; init; }

    public List<PostLinkedin> ListaPostsEncontrados { get; set; } = [];
}
