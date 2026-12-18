using LinkedinCommentBot.Core.Models;
using OpenQA.Selenium;

namespace LinkedinCommentBot.Core;

public class ContextoPipeline
{
    public required IWebDriver Navegador { get; init; }

    public List<PostLinkedin> ListaPostsEncontrados { get; set; } = [];
}
