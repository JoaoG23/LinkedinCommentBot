# LinkedinCommentBot

Robô (RPA) em C# / .NET com Selenium que entra no LinkedIn, lê os posts do feed, gera um comentário para cada um com o Google Gemini, curte e publica o comentário.

> **Atenção:** o bot curte e comenta na sua conta de verdade, sem revisão humana. Automação pode violar os termos de uso do LinkedIn e levar ao bloqueio da conta. Use com volume baixo, por sua conta e risco.

## Pré-requisitos

- .NET 11 SDK
- Google Chrome (o driver é obtido pelo Selenium)
- Chave de API do [Google AI Studio](https://aistudio.google.com/)

## Configuração

A configuração é lida nesta ordem, e cada fonte sobrescreve a anterior:

1. `appsettings.json` (versionado, sem segredos)
2. `appsettings.Development.json` (local, ignorado pelo git)
3. .NET User Secrets
4. Variáveis de ambiente

| Chave | Descrição | Segredo |
|---|---|---|
| `Linkedin:Email` | E-mail de login | Sim |
| `Linkedin:Senha` | Senha de login | Sim |
| `ApiKeyGoogleStudio` | Chave da API Gemini | Sim |
| `Linkedin:LimitePosts` | Quantidade máxima de posts por execução | Não |
| `ModelosIa` | Modelos separados por vírgula, na ordem de tentativa | Não |

Guarde os segredos no User Secrets, nunca no `appsettings.json`.

O prompt com o perfil e o tom dos comentários fica em `Data/PROMPT_ATUACAO.txt`.

## User Secrets

Rode os comandos na pasta do projeto (onde está o `.csproj`). Em chaves aninhadas, separe os nomes com `:`.

```powershell
# Listar todos
dotnet user-secrets list

# Criar ou alterar (o mesmo comando serve para os dois)
dotnet user-secrets set "Linkedin:Email" "seu-email@exemplo.com"
dotnet user-secrets set "Linkedin:Senha" "sua-senha"
dotnet user-secrets set "ApiKeyGoogleStudio" "sua-chave"

# Ver uma chave específica
dotnet user-secrets list | Select-String "Linkedin:Email"

# Remover uma chave
dotnet user-secrets remove "Linkedin:Senha"

# Remover todas
dotnet user-secrets clear
```

- Fora da pasta do projeto, acrescente `--project caminho\LinkedinCommentBot.csproj`.
- `list` mostra os valores em texto puro, e `set` fica no histórico do terminal.
- No Visual Studio: botão direito no projeto → **Manage User Secrets**.
- Os segredos ficam em `%APPDATA%\Microsoft\UserSecrets\LinkedinCommentBot-secrets\secrets.json`, sem criptografia.

Em outra máquina, ou na versão publicada, use variáveis de ambiente, trocando `:` por `__`: `Linkedin__Email`, `Linkedin__Senha`, `ApiKeyGoogleStudio`.

## Como executar

```powershell
dotnet run
```

Ou abra `LinkedinCommentBot.slnx` no Visual Studio e pressione F5.

Com o depurador, o Visual Studio pode pausar em `StaleElementReferenceException`, que o código trata. Desmarque essa exceção em **Debug → Windows → Exception Settings** ou rode com Ctrl+F5.

## Arquitetura

O projeto usa **Pipes and Filters**: cada etapa tem uma única responsabilidade e se comunica com as demais somente pelo `ContextoPipeline`. A ordem é definida em `Program.cs`.

```mermaid
flowchart LR
    Login[EtapaLogin] --> Buscar[EtapaBuscarPosts]
    Buscar --> Gerar[EtapaGerarComentario]
    Gerar --> Curtir[EtapaCurtirPost]
    Curtir --> Publicar[EtapaPublicarComentario]
    Publicar --> Encerrar[EtapaEncerrarNavegador]
```

| Etapa | O que faz |
|---|---|
| `EtapaLogin` | Preenche e-mail e senha e clica em Entrar |
| `EtapaBuscarPosts` | Lê o texto dos posts do feed até o limite |
| `EtapaGerarComentario` | Gera o comentário com o Gemini e limpa o texto |
| `EtapaCurtirPost` | Curte os posts que ainda não têm reação |
| `EtapaPublicarComentario` | Publica o comentário gerado, sem repetir posts |
| `EtapaEncerrarNavegador` | Fecha o navegador |

`ExecutorPipeline` executa as etapas, registra a duração de cada uma e salva um screenshot em caso de falha.

### Robustez

- Elementos são localizados por atributos estáveis, com estratégias em cascata (`LocalizadorElemento`).
- Esperas explícitas, retry com backoff e pausas aleatórias entre ações.
- Posts já comentados são registrados por hash e ignorados.

## Estrutura do projeto

```
LinkedinCommentBot/
├── Program.cs                      # monta a configuração, o contexto e as etapas
├── Core/                           # infraestrutura do pipeline
│   ├── IEtapaPipeline.cs           # contrato das etapas
│   ├── ContextoPipeline.cs         # dados compartilhados entre etapas
│   ├── ExecutorPipeline.cs         # executa as etapas em ordem
│   ├── LocalizadorElemento.cs      # busca de elementos, espera e clique
│   ├── EstrategiaLocalizacao.cs    # definição de uma estratégia de busca
│   ├── ElementoNaoEncontradoException.cs
│   ├── RetryComBackoff.cs          # repetição de ações instáveis
│   ├── PausaHumana.cs              # pausa aleatória
│   ├── ClienteGemini.cs            # chamada à IA com retry e troca de modelo
│   ├── LimpadorTexto.cs            # remove emojis e caracteres incomuns
│   ├── RegistroPostsComentados.cs  # histórico de posts comentados
│   ├── ConfiguracaoLog.cs          # configuração do Serilog
│   ├── ScreenshotDiagnostico.cs    # screenshot de erro
│   └── Models/PostLinkedin.cs
├── Pipes/                          # uma classe por etapa
│   ├── Etapa*.cs
│   └── SeletoresFeed.cs            # localização de posts usada por várias etapas
├── Data/PROMPT_ATUACAO.txt         # prompt da IA
├── Properties/launchSettings.json
└── appsettings.json
```

## Logs e dados locais

Tudo é gravado na pasta do executável (ex.: `bin/Debug/net11.0/`):

- `logs/bot-AAAAMMDD.log`: log diário (14 arquivos retidos).
- `logs/erro-*.png`: screenshots de falhas.
- `dados/posts-comentados.txt`: hashes dos posts já comentados. Se apagar, o bot pode comentar de novo.
