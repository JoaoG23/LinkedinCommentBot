using OpenQA.Selenium;

namespace LinkedinCommentBot.Core;

/// <summary>Pausa aleatória entre ações, apenas para simular ritmo humano (não sincroniza com a página).</summary>
public static class PausaHumana
{
    private const int PausaMinimaMilissegundos = 3000;
    private const int PausaMaximaMilissegundos = 8000;

    private const int PausaMinimaTeclaMilissegundos = 50;
    private const int PausaMaximaTeclaMilissegundos = 180;

    /// <summary>Digita caractere por caractere, com intervalo aleatório entre as teclas.</summary>
    public static void Digitar(IWebElement campo, string texto)
    {
        foreach (var caractere in texto)
        {
            campo.SendKeys(caractere.ToString());
            Thread.Sleep(Random.Shared.Next(PausaMinimaTeclaMilissegundos, PausaMaximaTeclaMilissegundos));
        }
    }

    public static Task AguardarAsync(
        int minimoMilissegundos = PausaMinimaMilissegundos, int maximoMilissegundos = PausaMaximaMilissegundos) =>
        Task.Delay(Random.Shared.Next(minimoMilissegundos, maximoMilissegundos));
}
