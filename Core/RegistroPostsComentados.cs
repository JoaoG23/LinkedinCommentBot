using System.Security.Cryptography;
using System.Text;

namespace LinkedinCommentBot.Core;

/// <summary>Guarda em arquivo local o hash dos posts já comentados, para não repetir entre execuções.</summary>
public class RegistroPostsComentados(string caminhoArquivo)
{
    public static string CaminhoPadrao => Path.Combine(AppContext.BaseDirectory, "dados", "posts-comentados.txt");

    private readonly HashSet<string> conjuntoHashes = File.Exists(caminhoArquivo) ? [.. File.ReadAllLines(caminhoArquivo)] : [];

    public bool JaComentado(string textoPost) => conjuntoHashes.Contains(CalcularHash(textoPost));

    public void Registrar(string textoPost)
    {
        var hashPost = CalcularHash(textoPost);
        if (!conjuntoHashes.Add(hashPost))
        {
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(caminhoArquivo)!);
        File.AppendAllLines(caminhoArquivo, [hashPost]);
    }

    private static string CalcularHash(string texto) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(texto)));
}
