# VoxIA 0.5 — plano técnico e critérios de aceitação

**Estado:** proposta de evolução, não uma release aprovada.
**Baseline:** VoxIA 0.4 experimental (30/12/2026).
**Objetivo:** assistente acessível, local por padrão, com integração opcional a serviços comerciais.

## 1. Baseline e escopo

A versão 0.4 usa C#, Windows Forms e .NET Framework 4.8. O código está em `VoxIA.cs`, `Central.cs` e `Recursos.cs`, com build em `build.ps1`. Já contém SAPI, cadastro de APIs compatíveis com Chat Completions, Ollama, Codex CLI, Claude CLI, editor TXT, ditado Windows, histórico por conexão, edição assistida com revisão/backup e integração opcional ao menu DOSVOX. Preservar essas funcionalidades. O README relata compilação bem-sucedida e bloqueio na execução; a validação Windows permanece pendente.

Não reescrever em Python, não modificar o núcleo do DOSVOX e não recriar sua interface: o VoxIA é um aplicativo independente, com identidade própria e integração documentada. Não redistribuir recursos/áudios de terceiros sem verificar autorização. Preservar créditos dos componentes existentes.

## 2. Arquitetura alvo

- Interface Windows Forms e acessibilidade SAPI desacopladas da comunicação com a IA.
- Contrato de fornecedor C# compatível com .NET Framework 4.8, para disponibilidade, consulta, cancelamento e, quando suportado, streaming.
- Ollama local como primeira opção simples; Qwen3 0.6B e 1.7B quantizados como candidatos de benchmark.
- llama.cpp como segundo backend local opcional, processo independente, modelo GGUF verificado, servidor vinculado a 127.0.0.1 e porta configurável. Não depender de Ollama nesse modo.
- Preservar Codex CLI, Claude CLI e API genérica. OpenAI Responses API e Anthropic Messages API com adaptadores explícitos, opcionais, credenciais separadas e consentimento. Não confundir assinatura ChatGPT/Claude com cobrança de API.
- Interface acessível disponível mesmo sem modelo ou credenciais; nunca migrar automaticamente para nuvem.
- Resultado normalizado para fala, sem ler metadados de raciocínio; texto completo acessível para releitura. Timeout, cancelamento, mensagens de erro claras e histórico por fornecedor.

## 3. Backlog prioritário

| ID | Prioridade | Entrega / critério de aceitação |
|---|---|---|
| VOXIA-001 | P0 | Diagnosticar bloqueio do executável; registrar evidências; build e execução em Windows sem desativar proteções. Se ambiente impedir execução, declarar bloqueio. |
| VOXIA-002 | P0 | Modo local padrão; seleção de nuvem explícita, aviso de envio e custos; teste sem rede externa. |
| VOXIA-003 | P1 | Descobrir DOSVOX, Ollama, Codex, Claude e binários locais via configuração/PATH/instalação; caminhos com espaços e acentos; não sobrescrever preferências. |
| VOXIA-004 | P1 | Implementar contrato de fornecedores e refatorar sem quebrar integrações existentes. |
| VOXIA-005 | P1 | Descoberta e instalação opcional de Qwen3 pelo Ollama; informar tamanho e confirmar download; não instalar automaticamente sem consentimento. Medir RAM, tempo até primeira resposta e tokens/s. |
| VOXIA-006 | P1 | Integrar llama.cpp com GGUF local e somente loopback; verificar versão/arquitetura/hash, controlar apenas processos pertencentes ao VoxIA. |
| VOXIA-007 | P1 | Streaming quando suportado, fila de fala por frases, Esc cancela consulta, F8 interrompe leitura, F6 repete; sem congelar a interface; descartar chunks atrasados. |
| VOXIA-008 | P1 | OpenAI e Anthropic APIs como opções explícitas; preservar CLI e API genérica; chaves só na sessão ou armazenamento seguro opt-in. Testes com mocks, consultas reais apenas com autorização. |
| VOXIA-009 | P1 | Testar menu DOSVOX em INI fictício, backup, conflitos, rollback/desinstalação; alterar instalação real somente após confirmação. |
| VOXIA-010 | P1 | Documentação, testes reproduzíveis, checksum do ZIP, notas de release e matriz Windows x64/DOSVOX x86. Definir licença do código com o mantenedor antes de publicar como open source. |
| VOXIA-011 | P2 | RAG offline com manuais autorizados, fonte/versão da resposta, pesquisa local leve; ditado offline opcional (Vosk/whisper.cpp), avaliar após estabilização. |

## 4. QA e privacidade

- Testes de regressão: menu/atalhos, editor, histórico, backup/restauração, cadastro de perfis, falhas de rede e de modelo, caracteres PT-BR, cancelamento, retomada de foco.
- Validar `VoxIA.exe --teste` sem depender de serviços reais ou tocar em perfis pessoais; registrar resultados efetivos e testes bloqueados.
- Testar 32/64 bits separadamente: DOSVOX x86 em Windows x64 não equivale a Windows x86; não prometer inferência local em Windows 32 bits.
- Modo local: loopback sem proxy, sem conexão de saída pela aplicação, sem telemetria, sem fallback cloud. O ditado Windows pode transmitir áudio à Microsoft e deve ser anunciado e consentido separadamente.
- Não logar chaves, prompts ou conteúdo de documentos; preservar confirmação/revisão/backup/undo do agente. Sem execução de comandos gerados pelo modelo. CLI de agentes só em modo avançado com aviso de risco.
- Testar com pessoas cegas e com baixa visão; não usar apenas inspeção visual como evidência de acessibilidade.
- Metas propostas (não medidas): navegação essencial 100% por teclado, zero envios externos no modo offline, feedback de cancelamento em até 1 s e aprovação de todos os testes críticos.

## 5. Sequência de trabalho e entrega

1. Inspecionar estado Git/local e versões instaladas; preservar alterações não commitadas.
2. Criar branch de trabalho `feature/voxia-0.5-offline-first` sem sobrescrever trabalho existente.
3. Executar baseline e estabilizar build; refatorar adaptadores; testar primeiro com mocks.
4. Adicionar Ollama/Qwen e llama.cpp incrementalmente; adicionar APIs opcionais e streaming.
5. Validar em Windows e com DOSVOX; preparar pacote de teste e documentação. Não publicar ou mesclar release sem revisão.
6. Registrar alterações, comandos, versões, resultados, limitações e passos manuais em relatório de QA.

## Referências

- DOSVOX: https://intervox.nce.ufrj.br/dosvox/
- ScriptVox: https://intervox.nce.ufrj.br/scriptvox/
- Código histórico independente (não é distribuição oficial): https://github.com/niqueborges/dosvox-historico
- DVCS: https://github.com/thgcode/dvcs
- CodexVox: https://github.com/jonasamacedo/codexvox
- AVAI (iniciativa comunitária existente): https://winvox.com.br/programas/
- Ollama: https://docs.ollama.com/
- llama.cpp: https://github.com/ggml-org/llama.cpp
- Qwen3 GGUF: https://huggingface.co/Qwen/Qwen3-1.7B-GGUF e https://huggingface.co/Qwen/Qwen3-0.6B-GGUF
- OpenAI: https://developers.openai.com/api/docs/quickstart
- Anthropic: https://platform.claude.com/docs/

Os requisitos acima são propostas, não resultados de execução. Confirmar versões, suporte das APIs e condições de redistribuição antes de empacotar.
