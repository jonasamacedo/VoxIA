using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Text.RegularExpressions;

partial class VoxIA {
    string workspace=Path.Combine(folder,"Trabalho");
    static string codexNative {get{return LocalPaths.Find("VOXIA_CODEX","codex.exe",Path.GetFullPath(Path.Combine(Path.GetDirectoryName(script),@"..\node_modules\@openai\codex-win32-x64\vendor\x86_64-pc-windows-msvc\bin\codex.exe")));}}
    static ProcessStartInfo CommandInfo(bool isClaude,string args,string cwd){
        string exe=isClaude?claude:codexNative;
        if(!isClaude && !File.Exists(exe) && File.Exists(script)){
            exe=node;
            args="\""+script+"\" "+args;
        }
        if(!File.Exists(exe))throw new IOException(isClaude?"Claude Code não encontrado.":"Codex não encontrado.");
        return new ProcessStartInfo(exe,args){
            WorkingDirectory=cwd,UseShellExecute=false,CreateNoWindow=true,
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8
        };
    }
    static async Task<string> RunDirect(bool isClaude,string args,string cwd,CancellationToken token){
        token.ThrowIfCancellationRequested();
        using(var proc=Process.Start(CommandInfo(isClaude,args,cwd)))
        using(token.Register(()=>{try{proc.Kill();}catch{}})){
            proc.StandardInput.Close();
            var output=proc.StandardOutput.ReadToEndAsync();
            var errors=proc.StandardError.ReadToEndAsync();
            while(!proc.WaitForExit(100))token.ThrowIfCancellationRequested();
            var streams=Task.WhenAll(output,errors);
            if(await Task.WhenAny(streams,Task.Delay(3000,token))!=streams){
                token.ThrowIfCancellationRequested();
                throw new IOException("O comando manteve processos abertos.");
            }
            token.ThrowIfCancellationRequested();
            string text=String.Join("\n",await streams).Trim();
            text=Regex.Replace(text,@"\x1b\[[0-9;?]*[ -/]*[@-~]","").Replace("\r\n","\n").Replace("\n","\r\n");
            return "Código de saída "+proc.ExitCode+".\r\n"+text;
        }
    }
    void ShowResult(string title,string result){
        using(var window=new Form{Text=title,Font=Font,Width=850,Height=580,StartPosition=FormStartPosition.CenterParent}){
            var box=Box("Resultado do comando");box.ReadOnly=true;box.Text=result;
            window.Controls.Add(box);window.KeyPreview=true;
            window.KeyDown+=(s,e)=>{
                if(e.KeyCode==Keys.Escape)window.Close();
                if(e.KeyCode==Keys.F5)Say(box.SelectionLength>0?box.SelectedText:box.Text);
                if(e.KeyCode==Keys.F8)StopVoice();
            };
            window.Shown+=(s,e)=>Say("Resultado. F5 lê. F8 interrompe. Esc volta. "+result);
            window.ShowDialog(this);StopVoice();Say("De volta à conversa.");
        }
    }
    async void Direct(bool isClaude,string args){
        string name=isClaude?"claude":"codex";
        if(args.StartsWith(name+" ",StringComparison.OrdinalIgnoreCase))args=args.Substring(name.Length).Trim();
        if(args==""||args==name)args="--help";
        if(args.IndexOfAny(new[]{'\n','\r','\0'})>=0){Say("Use uma única linha.");return;}
        if(!await AskInsideChat("Modo avançado. Serviço externo com possível cobrança. Executar "+name+" "+args+" na pasta "+workspace+"? O comando usa suas permissões, pode enviar dados, alterar arquivos e gerar custos. Sem backup automático."))return;
        pending=new CancellationTokenSource(300000);var token=pending.Token;
        question.ReadOnly=true;Say("Executando. Esc cancela.");
        try{
            if(workspace==Path.Combine(folder,"Trabalho"))Directory.CreateDirectory(workspace);
            string result=await Task.Run(()=>RunDirect(isClaude,args,workspace,token));
            token.ThrowIfCancellationRequested();
            question.Clear();ShowResult(name+" • saída",result);
        }catch(Exception e){if(!IsDisposed)Say(token.IsCancellationRequested?"Comando interrompido.":"Falha. "+e.Message);}
        finally{pending.Dispose();pending=null;if(!IsDisposed)question.ReadOnly=false;}
    }
    void PickWorkspace(){
        using(var dialog=new FolderBrowserDialog{Description="Pasta para os comandos diretos",SelectedPath=workspace}){
            if(dialog.ShowDialog(this)==DialogResult.OK){workspace=dialog.SelectedPath;Say("Pasta dos comandos. "+workspace);}
        }
    }
    bool Dispatch(string input){
        if(!input.StartsWith("/"))return false;
        int n=input.IndexOfAny(new[]{' ','\t','\r','\n'});
        string cmd=(n<0?input:input.Substring(0,n)).ToLowerInvariant();
        string args=n<0?"":input.Substring(n).Trim();
        if(cmd=="/codex"||cmd=="/claude")Direct(cmd=="/claude",args);
        else if(cmd=="/pasta"){question.Clear();PickWorkspace();}
        else if(cmd=="/agentes"||cmd=="/skills"){question.Clear();Manage(cmd=="/skills");}
        else if(cmd=="/nova"){question.Clear();ClearChat();}
        else if(cmd=="/desfazer"){question.Clear();UndoEdit();}
        else Say("Comando desconhecido. F10 abre o menu. Para enviar uma barra literal, digite duas barras.");
        return true;
    }
    void ClearChat(){
        if(!Confirm("Limpar conversa e rascunho desta IA?"))return;
        current.responses.Clear();current.position=0;current.turns.Clear();current.transcript=current.draft="";
        question.Clear();history.Clear();Say("Conversa limpa.");
    }
    void Toolbox(){
        var labels=new[]{"Comando Codex","Comando Claude Code","Pasta dos comandos","Agentes","Skills","Limpar conversa","Desfazer edição"};
        using(var dlg=new Form{Text="Ferramentas",Width=540,Height=390,Font=Font,StartPosition=FormStartPosition.CenterParent}){
            var list=new ListBox{Dock=DockStyle.Fill,AccessibleName="Ferramentas"};
            list.Items.AddRange(labels);list.SelectedIndex=0;
            list.SelectedIndexChanged+=(s,e)=>Say(list.Text);
            list.DoubleClick+=(s,e)=>dlg.DialogResult=DialogResult.OK;
            list.KeyDown+=(s,e)=>{
                if(e.KeyCode==Keys.Escape)dlg.Close();
                if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;dlg.DialogResult=DialogResult.OK;}
            };
            dlg.Controls.Add(list);Say("Ferramentas. Setas e Enter. "+list.Text);
            if(dlg.ShowDialog(this)!=DialogResult.OK)return;
            int i=list.SelectedIndex;
            if(i<2){
                if(question.Text.Length>0 && !Confirm("Substituir o rascunho pelo comando?"))return;
                question.Text=i==0?"/codex ":"/claude ";question.Focus();question.Select(question.TextLength,0);
                Say("Digite os argumentos ou pressione Control Enter para a ajuda.");
            }
            if(i==2)PickWorkspace();
            if(i==3||i==4)Manage(i==4);
            if(i==5)ClearChat();
            if(i==6)UndoEdit();
        }
    }
    void TestTools(){
        int saved=provider;
        provider=0;SwitchChat();
        var a=new Instruction{Name="A",Body="primeiro"};
        var b=new Instruction{Name="B",Body="segundo"};
        var skill=new Instruction{Name="Teste",Body="formato",Skill=true};
        ToggleInstruction(a);ToggleInstruction(b);ToggleInstruction(skill);
        if(WithInstructions("q").Contains("primeiro") || !WithInstructions("q").Contains("formato") || current.enabled.Count!=2)throw new Exception("Ativação");
        provider=1;SwitchChat();
        if(WithInstructions("q")!="q")throw new Exception("Vazamento de perfil");
        provider=0;SwitchChat();ToggleInstruction(skill);
        if(WithInstructions("q").Contains("formato"))throw new Exception("Desativação");
        libraryFile=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
        try{
            SaveLibrary(new List<Instruction>{a,skill});library.Clear();LoadLibrary();
            if(library.Count!=2 || library[1].Body!="formato")throw new Exception("Biblioteca");
            SaveLibrary(new List<Instruction>());LoadLibrary();
            if(library.Count!=0)throw new Exception("Exclusão");
        }finally{if(File.Exists(libraryFile))File.Delete(libraryFile);}
        foreach(bool useClaude in new[]{true,false}){
            if(!File.Exists(useClaude?claude:codexNative))continue;
            var info=CommandInfo(useClaude,"--version",Path.GetTempPath());
            if(info.UseShellExecute || info.Arguments!="--version" || !info.RedirectStandardInput)throw new Exception("Comandos");
        }
        sessions.Clear();current=null;provider=saved;
    }
}
