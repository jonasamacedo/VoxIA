using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;

partial class VoxIA {
    public class Instruction {
        public string Name,Body;
        public bool Skill;
    }
    List<Instruction> library=new List<Instruction>();
    string libraryFile=Path.Combine(folder,"instrucoes.json");
    bool libraryLocked;
    void LoadLibrary(){
        try{
            if(!File.Exists(libraryFile))return;
            var items=json.Deserialize<List<Instruction>>(File.ReadAllText(libraryFile));
            if(items==null || items.Any(x=>x==null||String.IsNullOrWhiteSpace(x.Name)||String.IsNullOrWhiteSpace(x.Body)))throw new InvalidDataException();
            library=items;
        }catch{libraryLocked=true;}
    }
    void SaveLibrary(List<Instruction> items){
        Directory.CreateDirectory(Path.GetDirectoryName(libraryFile));
        string temp=libraryFile+"."+Guid.NewGuid()+".tmp";
        try{
            File.WriteAllText(temp,json.Serialize(items));
            if(File.Exists(libraryFile))File.Replace(temp,libraryFile,null);else File.Move(temp,libraryFile);
            library=items;
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    string WithInstructions(string request){
        return String.Concat(current.enabled.OrderBy(x=>x.Skill).Select(x=>(x.Skill?"Skill ":"Agente ")+x.Name+":\n"+x.Body+"\n\n"))+request;
    }
    void ToggleInstruction(Instruction item){
        if(!current.enabled.Remove(item)){
            if(!item.Skill)current.enabled.RemoveAll(x=>!x.Skill);
            current.enabled.Add(item);
        }
    }
    Instruction EditInstruction(Form owner,bool skill,Instruction old){
        using(var dlg=new Form{Text=skill?"Skill":"Agente",Font=Font,Width=740,Height=510,StartPosition=FormStartPosition.CenterParent}){
            var name=new TextBox{Dock=DockStyle.Top,AccessibleName="Nome",MaxLength=70,TabIndex=0,Text=old==null?"":old.Name};
            var bodyText=Box("Instruções");bodyText.TabIndex=1;bodyText.Text=old==null?"":old.Body;
            var save=new Button{Text="&Salvar",Dock=DockStyle.Bottom,Height=45,TabIndex=3};
            var import=new Button{Text="&Importar arquivo Markdown ou TXT",Dock=DockStyle.Bottom,Height=45,TabIndex=2};
            var cancel=new Button{Text="&Cancelar",Dock=DockStyle.Bottom,Height=45,DialogResult=DialogResult.Cancel,TabIndex=4};
            dlg.Controls.AddRange(new Control[]{bodyText,import,save,cancel,name,new Label{Text="Nome e instruções • texto local sem senhas",Dock=DockStyle.Top,Height=40}});
            dlg.CancelButton=cancel;
            name.Enter+=(s,e)=>Say("Nome. "+name.Text);
            bodyText.Enter+=(s,e)=>Say("Instruções. F5 lê. Tab para importar ou salvar.");
            foreach(var b in new[]{save,import,cancel})b.Enter+=(s,e)=>Say(b.Text.Replace("&",""));
            dlg.KeyPreview=true;dlg.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.F5)Say(bodyText.Text);if(e.KeyCode==Keys.F8)StopVoice();};
            import.Click+=(s,e)=>{
                using(var d=new OpenFileDialog{Filter="Texto UTF-8|*.md;*.txt"}){
                    if(d.ShowDialog(dlg)!=DialogResult.OK)return;
                    try{
                        if(new FileInfo(d.FileName).Length>65536)throw new IOException("Limite de 64 KB.");
                        string content=File.ReadAllText(d.FileName,new UTF8Encoding(false,true));
                        if(bodyText.Text!="" && MessageBox.Show(dlg,"Substituir as instruções em edição?","Importar",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                        bodyText.Text=content;
                        if(name.Text=="")name.Text=Path.GetFileNameWithoutExtension(d.FileName).Equals("SKILL",StringComparison.OrdinalIgnoreCase)?new FileInfo(d.FileName).Directory.Name:Path.GetFileNameWithoutExtension(d.FileName);
                        bodyText.Focus();
                    }catch(Exception ex){Say("Erro ao importar. "+ex.Message);}
                }
            };
            save.Click+=(s,e)=>{
                string title=name.Text.Trim();
                if(title==""||title.Length>70||String.IsNullOrWhiteSpace(bodyText.Text)||bodyText.Text.Length>16000){
                    Say("Use nome de até 70 caracteres e instruções de até 16 mil caracteres.");return;
                }
                if(library.Any(x=>x!=old && x.Skill==skill && String.Equals(x.Name,title,StringComparison.OrdinalIgnoreCase))){Say("Nome já cadastrado.");return;}
                dlg.DialogResult=DialogResult.OK;
            };
            dlg.Shown+=(s,e)=>{name.Focus();Say("Nome. "+name.Text+". Tab para instruções.");};
            if(dlg.ShowDialog(owner)!=DialogResult.OK)return null;
            return new Instruction{Name=name.Text.Trim(),Body=bodyText.Text.Trim(),Skill=skill};
        }
    }
    void Manage(bool skill){
        if(libraryLocked){Say("Arquivo de instruções inválido. Nenhuma alteração foi feita.");return;}
        string title=(skill?"Skills":"Agentes")+" • "+names[provider];
        using(var dlg=new Form{Text=title,Font=Font,Width=800,Height=490,StartPosition=FormStartPosition.CenterParent}){
            var list=new ListBox{Dock=DockStyle.Fill,AccessibleName=title,TabIndex=0};
            var hint=new Label{Dock=DockStyle.Top,Height=88,Text="Enter ativa ou desativa • N novo • E editar • Delete excluir\r\nF5 lê instruções • F8 interrompe • Esc volta"};
            dlg.Controls.AddRange(new Control[]{list,hint});
            Func<Instruction> selected=()=>library.Where(x=>x.Skill==skill).ElementAtOrDefault(Math.Max(0,list.SelectedIndex));
            Action refresh=()=>{
                int pos=list.SelectedIndex;list.Items.Clear();
                foreach(var x in library.Where(x=>x.Skill==skill))list.Items.Add((current.enabled.Contains(x)?"Ativo • ":"Inativo • ")+x.Name);
                if(list.Items.Count>0)list.SelectedIndex=Math.Max(0,Math.Min(pos,list.Items.Count-1));
                else Say("Lista vazia. N para criar ou importar.");
            };
            list.SelectedIndexChanged+=(s,e)=>{if(list.SelectedIndex>=0)Say(list.Text);};
            list.KeyDown+=(s,e)=>{
                var item=selected();
                if(e.KeyCode==Keys.Escape){dlg.Close();return;}
                if(e.KeyCode==Keys.F8){StopVoice();return;}
                if(e.KeyCode==Keys.F5 && item!=null){Say(item.Body);return;}
                if(e.KeyCode!=Keys.N && item==null)return;
                if(e.KeyCode==Keys.Enter){
                    e.SuppressKeyPress=true;
                    if(!current.enabled.Contains(item)){
                        string msg="Enviar as instruções de "+item.Name+" para "+names[provider]+" nas próximas perguntas e edições?"+(skill?"":" Substitui o agente ativo.");
                        Say(msg);
                        if(MessageBox.Show(dlg,msg,title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                    }
                    ToggleInstruction(item);refresh();return;
                }
                if(e.KeyCode!=Keys.N && e.KeyCode!=Keys.E && e.KeyCode!=Keys.Delete)return;
                e.SuppressKeyPress=true;
                var next=library.ToList();
                if(e.KeyCode==Keys.N)item=null;
                if(e.KeyCode==Keys.Delete){
                    string msg="Excluir "+item.Name+" da biblioteca de todas as conexões?";
                    Say(msg);
                    if(MessageBox.Show(dlg,msg,title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                    next.Remove(item);
                }else{
                    var edited=EditInstruction(dlg,skill,item);
                    if(edited==null)return;
                    if(item==null)next.Add(edited);else next[next.IndexOf(item)]=edited;
                }
                try{
                    SaveLibrary(next);
                    if(item!=null)foreach(var session in sessions.Values)session.enabled.Remove(item);
                    refresh();if(e.KeyCode==Keys.N)list.SelectedIndex=list.Items.Count-1;
                }catch(Exception ex){Say("Erro ao salvar. "+ex.Message);}
            };
            dlg.Shown+=(s,e)=>{refresh();Say(title+". "+hint.Text+". "+(list.Items.Count==0?"Lista vazia.":list.Text));};
            dlg.ShowDialog(this);Say("Conversa. Instruções ativas: "+(current.enabled.Count==0?"nenhuma":String.Join(", ",current.enabled.Select(x=>x.Name))));
        }
    }
}

