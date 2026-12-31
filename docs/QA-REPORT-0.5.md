# VoxIA 0.5 • relatório de validação experimental

31/12/2026 • Windows x64 • branch feature/voxia-0.5-offline-first

**Decisão de QA** — pacote para avaliação controlada. A aprovação para produção e a homologação de inferência local estão pendentes.

## Escopo do teste

O inventário da máquina e os registros completos ficam restritos ao ambiente local. Não foram instalados programas, modelos ou pacotes. A autorização solicitada para downloads não havia sido recebida nesta rodada.

## Linha de base e correções

- As versões 0.4 e 0.5 revisão 2 retornaram 0 no autoteste. Um bloqueio anterior por integridade de código não voltou a ocorrer. A execução não certifica compatibilidade com todas as políticas do Windows.
- A execução direta de build.ps1 foi recusada pela política de scripts. O build.cmd usa a mesma lista de fontes VoxIA.rsp. Não houve alteração de proteções.
- Uma execução intermediária retornou 1 com TypeInitializationException após separar configurações. A causa foi dependência da ordem de inicialização estática do caminho DOSVOX. A resolução passou a ocorrer sob demanda. A suíte foi recompilada e repetida.

## Revisão de correio e agenda

build.cmd qa retornou 0 após corrigir o processamento assíncrono do autoteste. O primeiro ensaio falhou ao atualizar controles em outra thread. O teste agora executa o loop do Windows Forms e o build recusa encerramento anormal ou ausência de registro novo. Foram testados arquivo CAR fictício multipart, acentos, cabeçalhos codificados, anexo ignorado, original preservado, resumo e rascunho simulados, recusa de IA, data inválida, conflito, confirmação, cancelamento e releitura de ICS com acentos. A carta EML de exemplo foi lida pelo executável com a sugestão de 18/03/2030 às 14h30. Validação com cartas reais anonimizadas, voz e leitores de tela continua pendente.

## Revisão de conversa

Autorização falada dentro da tela por conexão. Os testes com fornecedor simulado verificam as teclas S e N no controle, Esc, preservação do rascunho, ausência de segundo aviso, troca e retorno entre conexões e autorização separada dos comandos. Não foram enviadas perguntas a serviços reais. A captura gerada em out/permissao.png mostra o aviso simulado.

## Evidências

| Ensaio | Resultado observado |
|---|---|
| build.cmd qa | Saída 0 no build final. Executável SHA-256 7DE438D27C4B79969236F51FA71C4F1888ADF7F5EDBAA624BB389F61D8689D54 |
| VoxIA.exe --teste | Saída 0. Editor, seleção, leitura solicitada, F9, setas, Esc, confirmação, F4, biblioteca, memória, perfis, cópias, conflito e restauração |
| Conversa simulada pela interface | Ctrl Enter, texto em português, F6, F8, navegação, cancelamento sem histórico parcial, sugestão F4 após falha local e nenhuma troca de fornecedor |
| Transporte com handlers simulados | NDJSON, SSE, Chat Completions, Responses e Messages. Filtro de raciocínio inclusive marcador dividido, fim truncado, 401, HTTP recusado, modelo remoto, modelo ausente e servidor indisponível |
| Credencial fictícia | Chave ausente do JSON após salvar e recarregar. Nenhum token real foi usado |
| INI fictício | Cadastro R, X, conflito, preservação da entrada K, remoção, restauração byte a byte e backup |
| tests/Loopback.cs | Filho x64 simulado, caminho com espaço e acento, porta já ocupada preservada, health e POST com chave efêmera em 127.0.0.1, SSE, encerramento ao concluir e cancelar, recusa de GGUF modificado |
| Desempenho de cancelamento | 5 ms no mock e 8 ms no processo simulado na rodada final de build.cmd qa. Medidas pontuais. Não são latências de modelo |
| --ia | Processo respondeu com a janela de seleção de IA e fechou normalmente. Não foi iniciado pelo DOSVOX real |
| build.cmd benchmark | Código 2. HttpRequestException para os dois modelos. Nenhum resultado real de inferência disponível |

Arquivos gerados localmente em out incluem teste.log, qa-tempo.txt, menu.png, central.png, campos.png, editor05.png e conversa.png. A captura da conversa é simulada. O teste verifica a inicialização do objeto de voz e o texto enviado à fila, sem confirmar som audível. O mantenedor confirmou voz, ditado e F5 em versão anterior. A homologação atual com pessoas cegas e com baixa visão ainda é necessária.

O pacote de teste foi extraído em uma pasta nova. Os nove arquivos foram comparados com os originais por SHA-256. O executável extraído passou no autoteste e abriu a seleção de IA com --ia. O arquivo .zip.sha256 identifica este pacote experimental local.

## Benchmark e critérios pendentes

| Modelo | RAM do motor | Primeiro token | Tokens/s | Português | Impacto Windows e DOSVOX |
|---|---|---|---|---|---|
| Qwen3 0.6B | Não medido | Não medido | Não medido | Pendente | Pendente |
| Qwen3 1.7B | Não medido | Não medido | Não medido | Pendente | Pendente |

O 0.6B é provisório pelo menor tamanho e margem de memória observada, sem conclusão sobre qualidade. Após instalação autorizada, executar build.cmd benchmark com o Ollama local disponível e nuvem desabilitada. O utilitário usa três perguntas fixas por modelo, mede tempo até conteúdo visível, tokens/s informados pelo servidor e soma aproximada da memória residente dos processos Ollama em intervalos de 250 ms. As duas primeiras verificações de português e cálculo são exatas. A explicação final é para avaliação auditiva. Não grava o texto. Repetir com cache frio e quente, primeiro sem DOSVOX e depois com ele aberto. Anotar fluidez, latência de teclas, interrupções da fala, uso de CPU e memória do sistema. Não escolher o maior modelo se comprometer a navegação.

## Validação manual ainda necessária

1. Repetir sem rede física com modelos reais em Ollama e llama.cpp. Confirmar com monitor de rede que o servidor foi configurado sem acesso externo. A simulação de rede indisponível não substitui esse teste.
2. Verificar leitura por frases, teclado sem mouse, retorno do foco, F8 durante a geração, F6, ampliação e leitor de tela. Testar microfone separadamente, com consentimento.
3. Avaliar o DOSVOX x86 real em Windows x64 após autorização do mantenedor. Não inferir compatibilidade com Windows x86.
4. Apenas se autorizado, verificar provedores pagos com credenciais de teste e limites de gastos. As ferramentas CLI não foram usadas para consultas reais.
5. Validar assinatura, licenciamento, origem dos modelos e permissões de distribuição antes de uma release.
