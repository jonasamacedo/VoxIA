# VoxIA 0.4 experimental para Windows

[Baixar VoxIA 0.4 para teste (ZIP)](https://raw.githubusercontent.com/jonasamacedo/VoxIA/main/VoxIA-0.4-teste-Windows.zip) · [Versão anterior 0.3](https://raw.githubusercontent.com/jonasamacedo/VoxIA/main/VoxIA-0.3-teste-Windows.zip)

Windows 64 bits com .NET Framework 4.8. Extraia o ZIP e abra VoxIA.exe. O executável não tem assinatura digital. A versão 0.4 compilou, mas o Windows bloqueou a execução no ambiente de desenvolvimento. Se houver bloqueio, mantenha as proteções ativas e informe o aviso.

1. Pressione E para abrir o editor. F2 aciona o ditado do Windows. O áudio pode ser enviado à Microsoft. Pare pelo painel de voz ou Windows + H.
2. F5 lê o texto e F8 interrompe a leitura.
3. Esc volta ao início. F4 escolhe a IA. F2 dita, Ctrl Enter envia e Ctrl L limpa a memória da conexão.
4. F3 na conversa propõe editar o TXT aberto e salvo. Confirme o envio, revise e confirme antes de substituir. Ctrl Shift Z restaura a última edição do agente na sessão.
5. F7 e D na tela inicial oferecem integração opcional com o DOSVOX pelo menu R, X.

Consulte [o roteiro](LEIA-PRIMEIRO.txt) e [o manual](Manual.txt). Para o primeiro teste, use apenas textos fictícios.

## Compilação e testes

Execute `.\build.ps1` com o compilador do .NET Framework e System.Speech instalados. Execute `.\VoxIA.exe --teste` para gerar teste.log e capturas locais. O teste usa arquivos fictícios. Ditado, síntese de voz e consultas reais exigem validação manual.

SHA-256 do ZIP 0.4
`DE30244578E3F03E3BFB2C2B616453A09FD30DB9620EE7E387E5EFEF7569B32B`
