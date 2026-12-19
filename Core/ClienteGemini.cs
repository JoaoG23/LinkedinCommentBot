using Google.GenAI;
using Serilog;
using Tipos = Google.GenAI.Types;

namespace LinkedinCommentBot.Core;

/// <summary>
/// Acesso à API Gemini com retry (backoff exponencial) e troca de modelo quando um deles falha.
/// Os modelos são tentados na ordem informada (do mais barato para o mais caro).
/// </summary>
public sealed class ClienteGemini(string chaveApi, IReadOnlyList<string> listaModelos, ILogger logger, int maximoTentativas = 3)
    : IDisposable
{
    private const int TempoMaximoRequisicaoMilissegundos = 30_000;
    private const int MaximoTokensSaida = 1024;

    private readonly Client clienteApi = new(
        apiKey: chaveApi,
        httpOptions: new Tipos.HttpOptions { Timeout = TempoMaximoRequisicaoMilissegundos });

    /// <summary>
    /// Devolve a resposta já tratada, ou null se nenhum modelo produzir resposta válida.
    /// O tratamento devolve null para rejeitar uma resposta (conta como tentativa falha).
    /// </summary>
    public async Task<string?> GerarAsync(
        string instrucaoSistema, string conteudo, Tipos.Schema esquemaResposta, Func<string, string?> tratarResposta)
    {
        var configuracaoGeracao = new Tipos.GenerateContentConfig
        {
            SystemInstruction = new Tipos.Content { Parts = [new Tipos.Part { Text = instrucaoSistema }] },
            ResponseMimeType = "application/json",
            ResponseSchema = esquemaResposta,
            MaxOutputTokens = MaximoTokensSaida
        };

        foreach (var modelo in listaModelos)
        {
            var respostaTratada = await TentarModeloAsync(modelo, conteudo, configuracaoGeracao, tratarResposta);
            if (respostaTratada is not null)
            {
                return respostaTratada;
            }
        }

        logger.Error("Nenhum modelo gerou resposta válida: {Modelos}", string.Join(", ", listaModelos));
        return null;
    }

    public void Dispose() => clienteApi.Dispose();

    private async Task<string?> TentarModeloAsync(
        string modelo, string conteudo, Tipos.GenerateContentConfig configuracaoGeracao, Func<string, string?> tratarResposta)
    {
        for (var numeroTentativa = 1; numeroTentativa <= maximoTentativas; numeroTentativa++)
        {
            try
            {
                var resposta = await clienteApi.Models.GenerateContentAsync(modelo, conteudo, configuracaoGeracao);
                logger.Information("Modelo {Modelo} respondeu usando {TotalTokens} tokens", modelo, resposta.UsageMetadata?.TotalTokenCount);

                var respostaTratada = tratarResposta(resposta.Text ?? string.Empty);
                if (respostaTratada is not null)
                {
                    return respostaTratada;
                }

                logger.Warning("Resposta inválida do modelo {Modelo} (tentativa {Tentativa}/{Maximo})", modelo, numeroTentativa, maximoTentativas);
            }
            catch (ApiException excecao) when (excecao.StatusCode is 400 or 404)
            {
                // Modelo indisponível ou requisição recusada: repetir não adianta, passa para o próximo.
                logger.Warning(excecao, "Modelo {Modelo} recusou a requisição (HTTP {Status})", modelo, excecao.StatusCode);
                return null;
            }
            // Chave sem permissão (401/403) não é tratada aqui: deve interromper a etapa.
            catch (HttpRequestException excecao) when (excecao is not ApiException erroApi || EhErroTransitorio(erroApi.StatusCode))
            {
                logger.Warning(excecao, "Falha no modelo {Modelo} (tentativa {Tentativa}/{Maximo})", modelo, numeroTentativa, maximoTentativas);
            }
            catch (TaskCanceledException excecao)
            {
                logger.Warning(excecao, "Tempo esgotado no modelo {Modelo} (tentativa {Tentativa}/{Maximo})", modelo, numeroTentativa, maximoTentativas);
            }

            if (numeroTentativa < maximoTentativas)
            {
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, numeroTentativa)));
            }
        }

        return null;
    }

    private static bool EhErroTransitorio(int codigoHttp) => codigoHttp is 408 or 429 or >= 500;
}
