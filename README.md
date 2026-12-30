# VoxIA 0.3 para Windows

[Baixar VoxIA 0.3 para teste (ZIP)](https://raw.githubusercontent.com/jonasamacedo/VoxIA/main/VoxIA-0.3-teste-Windows.zip)

Versão experimental para Windows 64 bits com .NET Framework 4.8.

1. Extraia todos os arquivos do ZIP e abra VoxIA.exe.
2. Ouça a saudação. Pressione F9, use as setas e volte com Esc.
3. Pressione E, digite uma frase e use F5 para ouvi-la. F8 interrompe a leitura.

Este teste funciona sem conta e sem internet. Sem o DOSVOX em C:\Winvox, o aplicativo tenta usar a voz do Windows. O executável não tem assinatura digital. Se o Windows bloquear a abertura, anote o aviso e mantenha as proteções ativas.

Consulte [o roteiro de teste](LEIA-PRIMEIRO.txt) e [o manual](Manual.txt) para configurar a IA.

## Compilação

Execute `.\build.ps1` no PowerShell com o compilador do .NET Framework e System.Speech instalados.

SHA-256 do ZIP
`7BB1557C308096EE1BD9A774CB680806436B543F357D5C23E8C906E273D2FCD8`
