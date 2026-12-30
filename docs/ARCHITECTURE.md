# Arquitetura 0.5

Windows Forms e .NET Framework 4.8, sem novos pacotes. A divisão de arquivos usa classes parciais para compatibilidade com a interface anterior. A camada HTTP não conhece formulários.

| Unidade | Responsabilidade |
|---|---|
| VoxIA.cs e Central.cs | Teclado, telas, confirmação, captura de foco e gerenciamento do cancelamento |
| Selection.cs e Settings.cs | Seleção de adaptadores, validação, perfis e credenciais temporárias |
| History.cs e Speech.cs | Histórico por conexão e modelo, frases, leitura e interrupção |
| Providers.cs | Contrato IProvider, transporte HTTP, validação, protocolos e MockProvider |
| CLIProviders.cs e Comandos.cs | CodexCLIProvider, ClaudeCLIProvider, execução não interativa e comandos avançados |
| LocalEngine.cs | Localização, integridade e processo de LlamaCppProvider |
| Recursos.cs e Dosvox.cs | Ditado, edição, cópias, reversão e integração INI |
| Biblioteca.cs | Agentes e skills de texto, sem instalação automática nem execução de scripts |
| ProviderTests.cs, tests/Loopback.cs e tools/Benchmark.cs | Regressão sem contas, servidor de teste e medição local |

## Fluxo

O contrato identifica destino e classificação externa. Check valida disponibilidade ou requisitos locais. Para serviços externos, autenticação só é avaliada na consulta confirmada. Ask recebe cancelamento e notificações de texto. A tela executa em tarefa de fundo, entrega progresso na thread gráfica e ignora eventos de operações antigas. O limite das consultas é cinco minutos. O histórico de tela é completo durante a sessão. A entrada do modelo é limitada a seis trocas recentes e 16 mil caracteres anteriores. Não é uma garantia de limite de tokens.

- OllamaProvider usa [/api/chat](https://docs.ollama.com/api/chat) com NDJSON e think=false. Verifica /api/show antes de incluir a pergunta.
- LlamaCppProvider carrega um [servidor local](https://github.com/ggml-org/llama.cpp/blob/master/tools/server/README.md) por consulta e usa SSE. Consulta /health antes de enviar a pergunta. O handle do filho delimita o encerramento. Não há busca e encerramento por nome.
- OpenAIProvider usa [Responses](https://developers.openai.com/api/docs/guides/streaming-responses), com eventos de texto e conclusão. ClaudeProvider usa [Messages](https://platform.claude.com/docs/en/api/messages/create), versão 2023-06-01 e deltas de texto do [stream](https://platform.claude.com/docs/en/build-with-claude/streaming).
- GenericAPIProvider mantém Chat Completions sem exigir SSE. Ferramentas CLI devolvem texto ao final. Respostas de erro HTTP não são verbalizadas integralmente.
- A fila SAPI recebe frases. F8 interrompe e silencia a leitura incremental atual. F6 repete o último texto. Campos de raciocínio não são selecionados. Ao encontrar um possível marcador HTML, o fluxo aguarda o fim para filtrar blocos think.

## Investigações posteriores ao MVP

Para consulta local, começar com uma pasta explicitamente autorizada de manuais TXT, versão e origem registradas. Dividir por títulos, indexar termos normalizados com posição e retornar trechos com título, versão e seção. Testar busca por teclas, abreviações, acentos e ausência de resultado antes de considerar embeddings. Não indexar documentos pessoais automaticamente. Consultar os projetos [DOSVOX](https://intervox.nce.ufrj.br/dosvox/) e [ScriptVox](https://intervox.nce.ufrj.br/scriptvox/) e confirmar direitos antes de distribuir manuais.

Para ditado local, avaliar [Vosk em português](https://alphacephei.com/vosk/models) com reconhecimento contínuo e [whisper.cpp](https://github.com/ggml-org/whisper.cpp) com modelo multilíngue em CPU. Comparar consumo, latência, transcrição de acentos e erro por palavra com frases autorizadas. Exigir sinais de início e fim, corte do microfone durante a fala sintetizada, revisão antes do envio e descarte do áudio por padrão. Nenhum desses motores foi instalado ou empacotado.
