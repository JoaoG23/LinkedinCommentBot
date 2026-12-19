using Serilog;
using Serilog.Core;

namespace LinkedinCommentBot.Core;

public static class ConfiguracaoLog
{
    private const string PastaLogs = "logs";
    private const string TemplateSaida = "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}";

    public static string CaminhoPastaLogs => Path.Combine(AppContext.BaseDirectory, PastaLogs);

    public static Logger CriarLogger() =>
        new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console(outputTemplate: TemplateSaida)
            .WriteTo.File(
                Path.Combine(CaminhoPastaLogs, "bot-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14,
                outputTemplate: TemplateSaida)
            .CreateLogger();
}
