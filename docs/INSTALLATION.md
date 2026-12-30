# Instalação para teste

Use Windows x64 com .NET Framework 4.8 ou posterior da mesma família. Extraia todo o ZIP para uma pasta local. Confira o SHA-256 com Get-FileHash e compare com o valor fornecido separadamente. Se o Windows impedir a abertura, registre o aviso e a hora. Preserve as proteções.

## Compilar

No PowerShell, na pasta do projeto, execute .\build.cmd qa. Outra opção é .\build.ps1 quando permitido, seguida de .\out\VoxIA.exe --teste. A saída é out\VoxIA.exe. O script CMD também compila o servidor simulado de QA. Em CMD, use start /wait para esperar um aplicativo gráfico. A partir do PowerShell, use Start-Process com -Wait e -PassThru. Não distribua as capturas e os executáveis de teste auxiliares.

## Ollama local

Só faça downloads depois de autorizar o uso de rede e disco. Use o [instalador oficial do Ollama](https://docs.ollama.com/windows). Reserve pelo menos 4 GB para o programa, mais espaço para os modelos e temporários. Para uma sessão dedicada, feche pelo menu do próprio Ollama uma instância pessoal já ativa antes de iniciar outra. As variáveis precisam estar no processo servidor.

```powershell
$env:OLLAMA_NO_CLOUD = '1'
$env:OLLAMA_HOST = '127.0.0.1:11434'
ollama serve
```

Em outro terminal, após autorizar cada download, use os comandos abaixo ou as opções de instalação Qwen3 na central F5.

```powershell
ollama pull qwen3:0.6b
ollama pull qwen3:1.7b
ollama list
```

Os catálogos [0.6B](https://ollama.com/library/qwen3:0.6b) e [1.7B](https://ollama.com/library/qwen3:1.7b) informam aproximadamente 523 MB e 1,4 GB em Q4_K_M. Com o servidor em execução, use F5 e procure os modelos. Para testar sem internet, desconecte a rede após a instalação e faça uma pergunta fictícia. A variável VOXIA_OLLAMA define o nome inicial. VOXIA_OLLAMA_EXE informa o caminho para diagnóstico. A aplicação usa HTTP local e não inicia o Ollama automaticamente. Consulte o [modo sem nuvem](https://docs.ollama.com/faq).

## llama.cpp sem Ollama

1. Selecione uma [release oficial](https://github.com/ggml-org/llama.cpp/releases) para CPU Windows x64 compatível com o processador. Verifique a versão, arquitetura e o hash publicado do arquivo antes de extrair. Se não houver fonte confiável para comparação, interrompa a instalação. Confira as DLLs do mesmo pacote e a versão com llama-server.exe --version após verificar o pacote.
2. Use a pasta llama ao lado de VoxIA.exe ou a variável VOXIA_LLAMA_SERVER com o caminho completo. O PATH é a alternativa. Use a pasta modelos ao lado do programa, VOXIA_MODELS ou VOXIA_GGUF para indicar um arquivo. F5 permite escolher um GGUF. Os diretórios oficiais [0.6B](https://huggingface.co/Qwen/Qwen3-0.6B-GGUF/tree/main) e [1.7B](https://huggingface.co/Qwen/Qwen3-1.7B-GGUF/tree/main) mostravam Q8_0 na inspeção. Para Q4_K_M, use um GGUF de origem verificada e confira sua quantização e licença. Não renomeie um Q8 como Q4.
3. Depois de validar a origem, registre o SHA-256 do executável e de cada modelo em arquivos com sufixo .sha256 ao lado de cada arquivo, por exemplo modelo.gguf.sha256. Use 64 dígitos hexadecimais em texto ASCII. Também é possível definir VOXIA_LLAMA_SHA256 e VOXIA_GGUF_SHA256. Elas têm prioridade e o último valor vale para o arquivo escolhido. Um hash calculado do próprio download sem referência confiável não comprova autenticidade.
4. VOXIA_LLAMA_PORT aceita uma porta livre de 1024 a 65535. Por padrão usa uma porta dinâmica. O [servidor](https://github.com/ggml-org/llama.cpp/blob/master/tools/server/README.md) precisa aceitar --host, --port, --model, --alias, --ctx-size, --no-webui e --api-key e expor /health e /v1/chat/completions. Um processo é iniciado por consulta. O carregamento a frio e a verificação de hash acrescentam latência.
5. Se o caminho não tiver sido encontrado, confira a pasta e os arquivos. Se a porta estiver ocupada, escolha outra. Não encerre servidores de terceiros.

## DOSVOX e ferramentas opcionais

F5 permite escolher a pasta com dosvox.exe. VOXIA_DOSVOX indica uma pasta e prevalece na abertura seguinte. DOSVOX_EXE indica o executável alternativo. A descoberta também usa a raiz do sistema com Winvox e o PATH. Para registro R, X, use F7, D com o INI ativo, após fechar o DOSVOX e autorizar a alteração. Evite iniOriginal. Se o nome curto do Windows estiver indisponível, use uma pasta sem espaços nem vírgulas. A remoção e a restauração ficam em F5. Restaurar substitui o INI inteiro, inclusive alterações posteriores, após backup e confirmação.

VOXIA_CODEX, VOXIA_CLAUDE e VOXIA_NODE indicam executáveis confiáveis. Há descoberta das instalações usuais e pelo PATH. Codex via npm também pode usar Node.js. Faça o login no programa correspondente antes de selecioná-lo. As APIs são opcionais e independentes das assinaturas de chat. Consulte o manual para a configuração.

## Instalação portátil na pasta de desenvolvimento

O utilitário auxiliar usa Python 3.11 ou posterior e uma unidade NTFS. O aplicativo continua em C# e não depende de Python para uso normal. Com out\VoxIA.exe e out\Benchmark.exe compilados, execute Instalar-IA.cmd no Explorador de Arquivos. Reserve 10 GiB e mantenha a conexão durante os downloads. Use uma pasta confiável. Não é preciso elevar permissões.

O utilitário usa as versões estáveis indicadas pelas APIs de releases de ollama/ollama e ggml-org/llama.cpp. Verifica o SHA-256 publicado para cada ZIP e o cabeçalho PE x64. Usa a pasta out\motores, baixa os dois Qwen3 pelo Ollama, verifica a quantização Q4_K_M e o hash da camada GGUF e cria links físicos para o llama.cpp. Não modifique o conteúdo desses arquivos, pois os dois motores compartilham os mesmos dados. A porta 11434 precisa estar livre. Um processo externo não é encerrado pelo instalador.

Após instalar, use Abrir-VoxIA.cmd para carregar os caminhos e iniciar o servidor Ollama em loopback durante a sessão do VoxIA. Os resultados do benchmark ficam em out\benchmark-local.txt. O script não faz parte do ZIP experimental anterior. A instalação com downloads reais ainda requer validação.
