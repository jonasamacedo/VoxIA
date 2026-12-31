# Correio e agenda • avaliação local

## O que já existe no DOSVOX

Foram examinados os manuais de Cartavox, Imaputil, Agenda e Lembretevox e os fontes distribuídos na instalação. Nenhum arquivo pessoal foi usado para desenvolver os testes.

- **Cartavox** recebe, organiza, pesquisa, responde e envia cartas, inclusive com anexos e regras. Em Fontes\CARTAVOX\CARUTIL.PAS a rotina de nomes usa a extensão .car para recebimento. CAREST.PAS lê os cabeçalhos e partes MIME. O arquivo .car de cada versão precisa conter uma mensagem RFC 822/MIME reconhecível pelo Windows para esta integração funcionar.
- **Imaputil** gerencia pastas e mensagens no servidor. O manual apresenta G para gravar uma carta. Não há necessidade de importar senhas ou consultar a conta para trabalhar com cartas que já estejam em disco.
- **Agenda** permite procurar e folhear compromissos por calendário e horário e configurar avisos. **Lembretevox** gerencia lembretes diários, incluindo comandos próprios de consulta e inclusão. O F11 do VoxIA não grava nos formatos internos desses programas nem interfere nos atalhos Delete.
- **VoxIA** acrescenta leitura em lote, destaques locais, resumo e rascunho opcionais, sugestão de data, detecção de conflito e exportação ICS. Esta primeira integração usa arquivos e uma agenda própria. Não sincroniza caixas postais ou calendários.

## Teste pelo teclado

1. Extraia o ZIP. Abra VoxIA.exe e pressione F11 no início. Selecione Abrir cartas e use o arquivo Exemplo.eml extraído. Você também pode selecionar até 30 arquivos locais .car ou .eml de até 5 MiB cada. A nova seleção substitui a lista anterior.
2. Use as setas para ouvir o assunto, o remetente e a data quando disponível. Enter abre as ações. Escolha Ler a carta. F5 lê a seleção ou o texto, F8 interrompe e Esc volta.
3. Experimente Ouvir destaques sem IA. O programa seleciona frases com possíveis pedidos, prazos, datas e horários. É uma seleção de trechos e pode omitir contexto. Confira a carta.
4. Para usar IA, selecione antes o fornecedor com F4 na tela inicial. Abra a conversa, volte com Esc e use F11. O padrão é Ollama local. Também funcionam llama.cpp ou uma API HTTP configurada. Comandos CLI não recebem cartas, porque mensagens não confiáveis podem tentar induzir ações. Sem modelo instalado, use os destaques. Cada resumo ou rascunho pede S ou N. Um serviço externo pode cobrar e receber dados pessoais do assunto e do corpo, inclusive assinaturas e mensagens citadas. Não são adicionados histórico de conversa, skills ou anexos.
5. O rascunho pode ser editado e salvo em TXT com Ctrl S. Esc descarta o texto em edição. Revise e envie por seu programa de e-mail se desejar. O VoxIA não envia mensagens.
6. Na leitura, pressione Ctrl M ou escolha Marcar reunião. Confira a linha proposta. Para o exemplo ela é "18/03/2030 14:30 60 Encontro de leitura". São data, hora local do Windows, duração em minutos e título. Selecione a linha com Ctrl A para substituir tudo. F5 lê. Ctrl Enter revisa, S confirma e N cancela.
7. A sugestão usa a primeira data explícita com ano de quatro dígitos e o primeiro horário reconhecido. Não resolve datas relativas, fusos ou mensagens com múltiplos eventos. A duração inicial é 60 minutos. Revise sempre. Datas inválidas ou passadas e sobreposições na agenda do VoxIA são recusadas.
8. F11 também permite marcar uma reunião sem e-mail. Em Próximos compromissos, Enter abre opções para exportar um .ics ou cancelar localmente. Importar o arquivo num calendário externo é uma ação separada. Não há sincronização, convite a participantes ou alarme automático.

## Armazenamento e limites

A leitura usa CDO.Message do Windows e não abre links nem executa anexos. Se o componente estiver ausente ou o formato não for reconhecido, a carta pode ser recusada. Mensagens HTML têm conversão limitada. A lista é temporária. Para esvaziá-la, use Limpar cartas da memória ou feche o VoxIA. Os textos selecionados não são copiados para um banco de mensagens. Não há garantia de apagamento físico da memória.

Os compromissos são gravados em %LOCALAPPDATA%\VoxIA\Agenda como arquivos .ics com título e horário em UTC. Cancelar move o arquivo para a subpasta Cancelados. Os arquivos não são cifrados. A agenda não inclui o corpo do e-mail, mas o título pode conter informações pessoais. Use títulos adequados. A exportação não substitui arquivos existentes.

Antes de ampliar o acesso a contas reais, validar amostras anonimizadas do Cartavox e do Imaputil, navegação por leitor de tela e diferentes formatos de data. Numa fase posterior, avaliar IMAP com autenticação moderna, calendário com permissões mínimas, alertas falados e uma revisão separada de participantes e horário antes de qualquer convite.
