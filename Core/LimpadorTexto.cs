using System.Text;
using System.Text.RegularExpressions;

namespace LinkedinCommentBot.Core;

public static partial class LimpadorTexto
{
    // Tudo que não é letra, acento, número, pontuação, espaço ou + = $ (remove emojis, inclusive os fora do BMP),
    // além dos seletores de variação de emoji e do @ (abriria o menu de menções).
    [GeneratedRegex(@"[^\p{L}\p{M}\p{N}\p{P}\s+=$]|[\uFE00-\uFE0F\u20D0-\u20FF@]")]
    private static partial Regex CaracteresNaoPermitidos();

    [GeneratedRegex(@"\s+")]
    private static partial Regex EspacosRepetidos();

    /// <summary>Remove emojis e caracteres incomuns e deixa o texto em uma única linha (Enter poderia enviar).</summary>
    public static string Limpar(string texto)
    {
        var textoSemSimbolos = CaracteresNaoPermitidos().Replace(texto.Normalize(NormalizationForm.FormC), string.Empty);
        return EspacosRepetidos().Replace(textoSemSimbolos, " ").Trim().Trim('"').Trim();
    }
}
