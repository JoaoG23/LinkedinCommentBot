using System.Text.RegularExpressions;

namespace LinkedinCommentBot.Core;

/// <summary>
/// Uma tentativa de localizar um elemento: procura, em qualquer tag, o primeiro elemento visível
/// cujo valor de algum dos atributos informados case com o padrão.
/// </summary>
public sealed record EstrategiaLocalizacao(string Descricao, string[] ListaAtributos, Regex Padrao);
