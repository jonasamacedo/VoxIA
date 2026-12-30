using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;

partial class VoxIA {
    [DllImport("user32.dll")]
    static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);
    const string DictationHelp="Windows mais H inicia o ditado. Para parar, diga parar de ouvir. Windows mais Alt mais H acessa o painel do ditado pelo teclado. F5 lê o texto no Vox IA.";
    void ReadEditor(){
        Say(editor.TextLength==0?"Editor vazio. F2 abre o ditado.":editor.SelectionLength>0?editor.SelectedText:editor.Text);
    }
    void EditorMenu(){
        using(var dialog=new Form{Text="Menu do editor",Font=Font,Width=600,Height=400,StartPosition=FormStartPosition.CenterParent}){
            var list=new ListBox{Dock=DockStyle.Fill,AccessibleName="Ações do editor"};
            list.Items.AddRange(new[]{"F5 • Ler seleção ou texto inteiro","F2 • Abrir ditado do Windows","Como parar o ditado","Ctrl O • Abrir texto","Ctrl S • Salvar texto","F8 • Interromper leitura","Ajuda geral"});
            list.SelectedIndex=0;
            list.SelectedIndexChanged+=(s,e)=>Say(list.Text);
            list.DoubleClick+=(s,e)=>dialog.DialogResult=DialogResult.OK;
            list.KeyDown+=(s,e)=>{
                if(e.KeyCode==Keys.F8){StopVoice();return;}
                if(e.KeyCode==Keys.Escape){dialog.Close();return;}
                if(e.KeyCode==Keys.F5)list.SelectedIndex=0;
                if(e.KeyCode==Keys.F2)list.SelectedIndex=1;
                if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.F5||e.KeyCode==Keys.F2){
                    e.SuppressKeyPress=true;dialog.DialogResult=DialogResult.OK;
                }
            };
            dialog.Controls.Add(list);
            dialog.Shown+=(s,e)=>Say("Menu do editor. Setas e Enter. Esc volta. "+list.Text);
            if(dialog.ShowDialog(this)!=DialogResult.OK){Say("Editor.");return;}
            editor.Focus();
            switch(list.SelectedIndex){
                case 0: ReadEditor();break;
                case 1: Dictate();break;
                case 2: Say(DictationHelp);break;
                case 3: Document(false);break;
                case 4: Document(true);break;
                case 5: StopVoice();break;
                case 6: HelpPage();break;
            }
        }
    }
    bool dictationAccepted;
    void Dictate(){
        var field=page==2?editor:question;
        if(!dictationAccepted){
            if(!Confirm("Abrir o ditado do Windows? O áudio pode ser enviado à Microsoft. "+DictationHelp))return;
            dictationAccepted=true;
        }
        field.Focus();
        StopVoice();
        if(!field.Focused || ActiveForm!=this)return;
        last=DictationHelp;
        status.Text="Diga “parar de ouvir” • Win + Alt + H acessa o painel • F5 lê";
        keybd_event(0x5B,0,1,UIntPtr.Zero);
        keybd_event(0x48,0,0,UIntPtr.Zero);
        keybd_event(0x48,0,2,UIntPtr.Zero);
        keybd_event(0x5B,0,3,UIntPtr.Zero);
    }

    class Conversation {
        public List<Instruction> enabled=new List<Instruction>();
        public string transcript="", draft="";
        public List<string> responses=new List<string>();
        public int position;
        public Queue<string> turns=new Queue<string>();
        public string Prompt(string q){
            return turns.Count==0?q:"Histórico anterior:\n"+String.Concat(turns)+"\nPergunta atual:\n"+q;
        }
        public void Add(string turn){
            transcript+=turn;
            turns.Enqueue(turn);
            while(turns.Count>6 || turns.Sum(t=>t.Length)>16000)turns.Dequeue();
        }
    }
    readonly Dictionary<object,Conversation> sessions=new Dictionary<object,Conversation>();
    Conversation current;
    void SwitchChat(){
        if(current!=null)current.draft=question.Text;
        object key=provider==4?(object)("gguf:"+gguf):provider<SavedStart?(object)provider:profiles[provider-SavedStart];
        if(!sessions.TryGetValue(key,out current))sessions[key]=current=new Conversation();
        question.Text=current.draft;
        history.Text=current.transcript;
    }

    string undoPath,backupPath;
    byte[] written,original;
    static byte[] ReadSmall(string path){
        if(!String.Equals(Path.GetExtension(path),".txt",StringComparison.OrdinalIgnoreCase) ||
           (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0 || new FileInfo(path).Length>128*1024)
            throw new IOException("Use um TXT comum de até 128 KB.");
        return File.ReadAllBytes(path);
    }
    static string Decode(byte[] data){
        return new UTF8Encoding(false,true).GetString(data).TrimStart('\uFEFF');
    }
    static string ReplaceChecked(string path,byte[] before,byte[] after){
        string temp=path+"."+Guid.NewGuid()+".tmp";
        string backup=path+"."+Guid.NewGuid()+".bak";
        try{
            File.WriteAllBytes(temp,after);
            if(!ReadSmall(path).SequenceEqual(before))throw new IOException("O arquivo mudou. Abra novamente.");
            File.Replace(temp,path,backup);
            return backup;
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    void ApplyEdit(string path,byte[] before,string proposal){
        var bytes=Encoding.UTF8.GetBytes(proposal);
        if(before.Take(3).SequenceEqual(Encoding.UTF8.GetPreamble()))
            bytes=Encoding.UTF8.GetPreamble().Concat(bytes).ToArray();
        if(bytes.Length>128*1024)throw new IOException("Proposta maior que 128 KB.");
        backupPath=ReplaceChecked(path,before,bytes);
        written=bytes;original=before;undoPath=path;
        editor.Text=proposal;dirty=false;
    }
    void UndoEdit(){
        try{
            if(undoPath==null){Say("Nenhuma alteração do agente nesta sessão.");return;}
            if(dirty || file!=undoPath){Say("Abra o último TXT alterado pelo agente sem alterações pendentes.");return;}
            if(!Confirm("Restaurar a versão anterior de "+file+"?"))return;
            if(!File.ReadAllBytes(backupPath).SequenceEqual(original))throw new IOException("Cópia de segurança alterada.");
            ReplaceChecked(file,written,original);
            editor.Text=Decode(original);dirty=false;undoPath=null;
            Say("Texto restaurado. As cópias permanecem junto ao arquivo.");
        }catch(Exception e){Say("Não foi possível restaurar. "+e.Message);}
    }
    void Review(string path,byte[] before,string proposal){
        using(var dialog=new Form{Text="Proposta do agente",Width=780,Height=540,Font=Font,StartPosition=FormStartPosition.CenterParent}){
            var preview=Box("Texto proposto");preview.ReadOnly=true;preview.Text=proposal;
            var apply=new Button{Text="&Salvar com cópia de segurança",Dock=DockStyle.Bottom,Height=50,DialogResult=DialogResult.OK};
            var cancel=new Button{Text="&Cancelar",Dock=DockStyle.Bottom,Height=50,DialogResult=DialogResult.Cancel};
            dialog.Controls.AddRange(new Control[]{preview,apply,cancel});dialog.CancelButton=cancel;
            dialog.KeyPreview=true;
            dialog.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.F8)StopVoice();if(e.KeyCode==Keys.F5)Say(preview.Text);};
            Say("Proposta. F5 lê, F8 interrompe. Tab para salvar. Esc cancela. "+proposal);
            if(dialog.ShowDialog(this)!=DialogResult.OK){Say("Proposta descartada.");return;}
        }
        if(!Confirm("Substituir "+path+" pelo texto proposto e manter uma cópia na mesma pasta?"))return;
        ApplyEdit(path,before,proposal);
        question.Clear();Say("Alteração salva. Control Shift Z desfaz a última alteração.");
    }

    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern uint GetPrivateProfileString(string section,string key,string def,StringBuilder result,uint size,string path);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern bool WritePrivateProfileString(string section,string key,string value,string path);
    static string RegisterMenu(string ini,string exe){
        CheckIni(ini);exe=MenuPath(exe);
        string slot=null; bool found=false;
        var value=new StringBuilder(2048);
        for(int i=1;i<=20;i++){
            string key="Rede"+i;
            GetPrivateProfileString("PROGREDE",key,"",value,2048,ini);
            if(value.Length>0)found=true;
            if(value.Length==0 && i>=16 && i<20 && slot==null)slot=key;
            if(value.ToString().TrimStart().StartsWith("x,",StringComparison.OrdinalIgnoreCase))
                throw new IOException("Tecla X já cadastrada no menu de rede.");
        }
        if(!found)throw new IOException("Menu PROGREDE não encontrado. Confira o arquivo.");
        if(slot==null)throw new IOException("Sem posição livre entre Rede16 e Rede19.");
        string backup=BackupIni(ini);
        if(!WritePrivateProfileString("PROGREDE",slot,"x,"+exe+",-voxia, VoxIA",ini))
            throw new IOException("Erro ao gravar o menu.");
        return backup;
    }
    void InstallMenu(){
        try{
            using(var d=new OpenFileDialog{InitialDirectory=root,Filter="Configuração DOSVOX|Dosvox.ini"}){
                if(d.ShowDialog(this)!=DialogResult.OK)return;
                if(!String.Equals(Path.GetFileName(d.FileName),"Dosvox.ini",StringComparison.OrdinalIgnoreCase))return;
                if(d.FileName.IndexOf(@"\iniOriginal\",StringComparison.OrdinalIgnoreCase)>=0){Say("Escolha o arquivo ativo, fora da pasta iniOriginal.");return;}
                if(!Confirm("Adicionar VoxIA ao menu de rede, tecla X, em "+d.FileName+"? Será criada uma cópia de segurança."))return;
                string backup=RegisterMenu(d.FileName,Application.ExecutablePath);
                Say("Reabra o DOSVOX e use R, X. Cópia em "+backup);
            }
        }catch(Exception e){Say("Integração não concluída. "+e.Message);}
    }
    void TestResources(){
        int previous=provider;
        provider=0;SwitchChat();question.Text="rascunho";
        current.Add("pergunta fictícia");
        provider=1;SwitchChat();
        if(question.Text!="" || current.Prompt("nova")!="nova")throw new Exception("Isolamento");
        provider=0;SwitchChat();
        if(question.Text!="rascunho" || !current.Prompt("nova").Contains("fictícia"))throw new Exception("Contexto");
        for(int i=0;i<8;i++)current.Add("teste");
        if(current.turns.Count!=6)throw new Exception("Limite");
        sessions.Clear();current=null;provider=previous;question.Clear();
        string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"VoxTeste-"+Guid.NewGuid())).FullName;
        string path=Path.Combine(dir,"texto.txt"),ini=Path.Combine(dir,"Dosvox.ini");
        File.WriteAllText(path,"ação");
        byte[] source=ReadSmall(path);
        ApplyEdit(path,source,"edição");
        if(File.ReadAllText(backupPath)!="ação" || File.ReadAllText(path)!="edição")throw new Exception("Backup");
        string restored=ReplaceChecked(path,written,original);
        try{ReplaceChecked(path,written,original);throw new Exception("Conflito");}catch(IOException){}
        if(File.ReadAllText(path)!="ação")throw new Exception("Restaurar");
        File.WriteAllText(ini,"[PROGREDE]\r\nRede9=V,teste\r\nRede20=K,teste\r\n");
        string copy=RegisterMenu(ini,@"C:\Teste\VoxIA.exe");
        if(!File.ReadAllText(ini).Contains("Rede16=x,") || !File.ReadAllText(ini).Contains("Rede20=K,"))throw new Exception("Menu");
        try{RegisterMenu(ini,@"C:\Teste\VoxIA.exe");throw new Exception("Duplicado");}catch(IOException){}
        string removed=RemoveMenu(ini,@"C:\Teste\VoxIA.exe");
        if(File.ReadAllText(ini).Contains("Rede16="))throw new Exception("Remoção");
        string rollback=RestoreIni(ini,removed);
        if(!File.ReadAllBytes(ini).SequenceEqual(File.ReadAllBytes(removed)))throw new Exception("Restauração");
        string finalCopy=RestoreIni(ini,copy);
        if(!File.ReadAllBytes(ini).SequenceEqual(File.ReadAllBytes(copy)))throw new Exception("INI original");
        foreach(string f in new[]{ini,copy,removed,rollback,finalCopy,restored,backupPath,path})File.Delete(f);
        Directory.Delete(dir);
        undoPath=null;editor.Clear();dirty=false;
        Choose(2);
        if(!Text.Contains("F5"))throw new Exception("Atalho de leitura ausente");
        editor.Text="Texto de teste";editor.Select(0,5);
        var key=new Message();
        ProcessCmdKey(ref key,Keys.F5);
        if(last!="Texto")throw new Exception("Leitura da seleção");
        editor.Select(0,0);ProcessCmdKey(ref key,Keys.F5);
        if(last!=editor.Text)throw new Exception("Leitura integral");
        editor.Clear();dirty=false;
        using(var snap=new System.Drawing.Bitmap(Width,Height)){
            DrawToBitmap(snap,new System.Drawing.Rectangle(0,0,Width,Height));snap.Save("editor05.png");
        }
    }
}



