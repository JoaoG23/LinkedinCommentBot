using System.Text.RegularExpressions;

namespace LinkedinCommentBot.Core;

/// <summary>
/// Uma tentativa de localizar um elemento: procura, em qualquer tag, o primeiro elemento visível
/// cujo valor de algum dos atributos informados case com o padrão.
/// </summary>
public sealed record EstrategiaLocalizacao(string Descricao, string[] ListaAtributos, Regex Padrao)
{
    /// <summary>
    /// Atributo especial: em vez de um atributo HTML, compara o texto visível de elementos clicáveis
    /// (button, a, role=button, submit).
    /// </summary>
    public const string AtributoTextoVisivel = "#texto-visivel";
}
