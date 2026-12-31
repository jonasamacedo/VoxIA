# Alterações

## Experimento de correio e agenda

- F11 lê cartas CAR e EML, destaca pedidos, oferece resumo e rascunho com consentimento e cria compromissos locais exportáveis em ICS.
- Autoteste com janela Windows Forms e detecção de encerramento anormal no build.cmd.

## 0.5 experimental • revisão de conversa

- Perguntas online pedem autorização uma vez por conexão, com S ou N na própria conversa. Documentos e comandos diretos continuam exigindo confirmação separada.

## 0.5 experimental • branch offline-first

- Preserva editor, biblioteca de instruções, ditado, comandos com confirmação e atalhos da revisão 2.
- Ollama local passa a ser o padrão. Opções de instalação Qwen3 na central e alternativa llama.cpp em loopback.
- Adiciona contrato de fornecedores, OpenAI Responses e Anthropic Messages, com consentimento e separação de credenciais.
- Acrescenta leitura por frases, navegação por respostas, configuração da pasta DOSVOX e restauração do INI.
- Inclui testes isolados, simulador de servidor local, benchmark reproduzível e build alternativo por CMD.
- Pendências incluem inferência com os modelos reais, testes com leitores de tela, homologação no DOSVOX real e revisão de licenças.

## 0.4 experimental

Versão de referência com SAPI, editor, histórico, integrações de IA e menu opcional. O ZIP anterior permanece intacto.
