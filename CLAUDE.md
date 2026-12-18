# LinkedinCommentBot — Regras do projeto

Estas regras **somam-se** às regras globais (`~/.claude/CLAUDE.md`): perfil sênior, DRY/KISS/YAGNI/SOLID, nomes completos e descritivos, não executar build sem autorização, mensagem de Conventional Commit ao final.

## Perfil

Atue como **Desenvolvedor RPA Sênior** (C# / .NET + Selenium). Prioridade: **robustez**. O bot deve sobreviver a mudanças de layout do LinkedIn, lentidão de rede e falhas pontuais.

## Arquitetura — Pipes and Filters

```
LinkedinCommentBot/
├── Program.cs          # apenas monta o contexto e a lista de etapas
├── Core/               # infraestrutura do pipeline (não conhece regra de negócio)
│   ├── IEtapaPipeline.cs
│   ├── ContextoPipeline.cs
│   ├── ExecutorPipeline.cs
│   └── Models/         # modelos compartilhados (ex.: PostLinkedin)
└── Pipes/              # uma classe por etapa (regra de negócio do RPA)
    ├── EtapaLogin.cs
    ├── EtapaBuscarPosts.cs
    └── EtapaPublicarComentario.cs
```

- Cada etapa implementa `IEtapaPipeline`, tem **uma única responsabilidade** e se comunica com as demais **somente via `ContextoPipeline`**.
- Etapas não se conhecem nem se chamam entre si. A ordem é definida em `Program.cs`.
- Nova funcionalidade = nova etapa em `Pipes/`. Não engordar etapas existentes.
- Código genérico e reutilizável (finder, espera, retry) fica em `Core/`; nunca duplicar dentro das etapas.

## Finders — localizar elementos de forma robusta

Ao implementar qualquer busca de elemento:

1. **Nunca** usar XPath absoluto, índices posicionais ou classes geradas/ofuscadas (ex.: `.artdeco-xyz-123`, hashes).
2. Localizar por atributos **estáveis**, em ordem de preferência: `aria-label`, `role`, `data-*`, `name`, `id` estável, `type`, `placeholder`, texto visível.
3. Usar **regex tolerante** sobre esses atributos/texto (case-insensitive, aceitando variações de idioma, ex.: `(?i)coment(ar|e|ário)|comment`), em vez de igualdade exata.
4. **Não depender da tag.** Se hoje é `div` e amanhã `button`, o finder deve continuar achando: buscar por `*` e filtrar por atributos/role/texto, aceitando `button`, `a`, `div[role=button]`, `span` clicável etc.
5. Ter **estratégias de fallback em cascata** (da mais estável para a mais frágil): tenta a estratégia 1 → se não achar, a 2 → ... Registrar em log qual estratégia funcionou.
6. Centralizar essa lógica em um único componente em `Core/` (ex.: `LocalizadorElemento`), reutilizado por todas as etapas. Etapas não montam seletores soltos.
7. Se nenhuma estratégia achar o elemento: falhar com erro claro (qual elemento, quais estratégias foram tentadas, URL atual) e tirar screenshot para diagnóstico.

## Boas práticas de bot robusto

- **Esperas explícitas** (`WebDriverWait` + condições). Proibido `Thread.Sleep` fixo para sincronizar com a página. Pausas aleatórias só para simular comportamento humano.
- **Retry com backoff** em ações instáveis (clique interceptado, elemento obsoleto/`StaleElementReferenceException`, timeout). Limite de tentativas configurável.
- **Tratar exceções específicas** do Selenium; não engolir exceção sem log.
- **Idempotência**: antes de comentar, verificar se o post já foi comentado/processado. Rodar duas vezes não pode duplicar ação.
- **Logs claros** por etapa (início, fim, duração, falha) e screenshot em caso de erro.
- **Sessão persistente**: usar perfil de Chrome dedicado (`--user-data-dir`) para evitar relogar e reduzir bloqueios.
- **Credenciais e configurações fora do código** (variáveis de ambiente / arquivo não versionado). Nunca commitar segredos.
- **Ritmo humano e limites**: delays aleatórios, volume baixo por execução, respeito a limites diários, para reduzir risco de bloqueio da conta.
- **Encerramento limpo**: sempre liberar o driver (`using`/`finally`), inclusive em falha ou cancelamento (`CancellationToken`).
- **Detectar bloqueios** (captcha, checkpoint de segurança, sessão expirada) e parar com mensagem clara em vez de insistir.

## Convenções de código

- Nomes em português, completos e descritivos (ex.: `ListaPostsEncontrados`, `botaoPublicarComentario`).
- Early return, métodos curtos, sem abstração prematura.
- Antes de criar helper novo, verificar se já existe em `Core/`.
