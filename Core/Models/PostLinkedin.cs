using System.Text.RegularExpressions;

namespace LinkedinCommentBot.Core.Models;

public class PostLinkedin
{
    public string? Url { get; init; }

    public string? TextoPost { get; init; }

    public string? ComentarioGerado { get; set; }

    /// <summary>Remove o sufixo "… mais" e espaços das bordas do texto visível de um post.</summary>
    public static string NormalizarTexto(string textoVisivel) =>
        Regex.Replace(textoVisivel, @"\s*(…|\.{3})\s*(mais|more)\s*$", string.Empty, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant).Trim();
}
