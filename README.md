# VoxIA 0.5 experimental para Windows

Assistente independente em português brasileiro, com editor TXT, voz SAPI e integração opcional com o DOSVOX. A interface funciona sem conta e sem internet. Para gerar respostas offline, é preciso instalar um motor e um modelo local. Esta branch é de avaliação. A inferência com os modelos reais ainda aguarda validação.

**[Baixar VoxIA 0.5 experimental para Windows (ZIP)](https://raw.githubusercontent.com/jonasamacedo/VoxIA/refs/heads/feature/voxia-0.5-offline-first/VoxIA-0.5-correio-Windows.zip)** · [Conferir SHA-256](VoxIA-0.5-correio-Windows.zip.sha256)

Extraia todos os arquivos e abra VoxIA.exe. Você pode testar o editor e a leitura sem instalar IA. O ZIP não inclui modelos nem instaladores de motores.

Na primeira pergunta online, tecle **S** para autorizar a conexão até fechar o VoxIA. **N** ou **Esc** cancela e mantém o texto. As próximas perguntas nessa conexão seguem sem novos avisos. Documentos e comandos avançados exigem confirmação separada.

## Correio e agenda

F11 abre o leitor de cartas baixadas e a agenda local. Veja [o roteiro do teste](docs/CORREIO-AGENDA.md) e a carta fictícia Exemplo.eml. A leitura e a agenda funcionam sem conta e sem modelo de IA.

## Primeiro uso

1. Extraia o pacote e abra VoxIA.exe. Não desative as proteções do Windows. O executável de teste não tem assinatura digital.
2. Pressione **E** para editar. **F5** lê o texto e **F8** interrompe a leitura. **F1** abre o menu do editor.
3. Volte com **Esc**. **F5** no início abre a configuração. **F4** no início escolhe a IA, com Ollama local pré-selecionado. Na conversa, F4 abre as opções de configuração.
4. Use **Ctrl+Enter** para perguntar, **Esc** para cancelar, **F6** para repetir e **Ctrl+↑** ou **Ctrl+↓** para navegar pelas respostas.

O modelo inicial é Qwen3 0.6B, provisoriamente, pelo tamanho. Não há migração automática para a nuvem. O ditado F2 é um recurso separado do Windows que pode transmitir áudio à Microsoft. Verifique o aviso antes de ativá-lo.

## Compilação e testes

No Windows x64, com .NET Framework 4.8 ou 4.8.1 e compilador C# do Framework, execute a partir desta pasta.

```powershell
.\build.cmd qa
.\out\VoxIA.exe --ia
```

O build também está em `build.ps1` para ambientes que permitem scripts. Ambos usam `VoxIA.rsp`. Os testes são locais. Não é preciso fornecer chaves, baixar modelos ou alterar o DOSVOX.

## Documentos

- [Primeiro teste](LEIA-PRIMEIRO.txt) e [manual completo](Manual.txt)
- [Instalação e configuração](docs/INSTALLATION.md)
- [Segurança e privacidade](docs/SECURITY.md)
- [Arquitetura](docs/ARCHITECTURE.md) e [roadmap original](docs/ROADMAP-0.5.md)
- [Resultados e limitações](docs/QA-REPORT-0.5.md) e [alterações](CHANGELOG.md)

O projeto preserva os créditos do [DOSVOX, NCE/UFRJ](https://intervox.nce.ufrj.br/dosvox/) e a referência ao [ScriptVox](https://intervox.nce.ufrj.br/scriptvox/). A interface e os recursos do VoxIA são independentes. Logo, gravações, modelos e binários de terceiros não são distribuídos no ZIP. A licença do projeto aguarda decisão do mantenedor e revisão dos componentes.
