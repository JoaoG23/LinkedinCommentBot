using System.Text.RegularExpressions;
using LinkedinCommentBot.Core;

namespace LinkedinCommentBot.Pipes;

/// <summary>Estratégias de localização do feed usadas por mais de uma etapa.</summary>
internal static class SeletoresFeed
{
    public const RegexOptions OpcoesRegex = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    public static readonly EstrategiaLocalizacao[] ListaEstrategiasTextoPost =
    [
        new("data-testid = expandable-text-box", ["data-testid"], new Regex(@"^expandable-text-box$", OpcoesRegex))
    ];
}
