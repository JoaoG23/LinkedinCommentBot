namespace LinkedinCommentBot.Core;

/// <summary>Pausa aleatória entre ações, apenas para simular ritmo humano (não sincroniza com a página).</summary>
public static class PausaHumana
{
    private const int PausaMinimaMilissegundos = 3000;
    private const int PausaMaximaMilissegundos = 8000;

    public static Task AguardarAsync() =>
        Task.Delay(Random.Shared.Next(PausaMinimaMilissegundos, PausaMaximaMilissegundos));
}
