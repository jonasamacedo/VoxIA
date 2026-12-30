using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;
using System.Net.Http;

using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class VoxIA {
    public class Profile {
        public string Name,Url,Model; [System.Web.Script.Serialization.ScriptIgnore] public string SessionKey;
    }
    static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VoxIA");
    static string database=Path.Combine(folder,"conexoes.json");
    static List<Profile> profiles=new List<Profile>();
    static bool locked;
    static string[] names {get{return new[]{"Codex CLI • online","Claude CLI • online","Ollama local • "+DefaultModel,"API por ambiente • online","llama.cpp • local"}.Concat(profiles.Select(x=>x.Name+" / "+x.Model+(x.Url=="local"?" • local":" • online"))).ToArray();}}
    static void LoadProfiles(){
        if(!File.Exists(database))return;
        try{
            var saved=json.Deserialize<List<Profile>>(File.ReadAllText(database));
            if(saved==null||saved.Any(x=>x==null||String.IsNullOrEmpty(x.Model)||String.IsNullOrEmpty(x.Name)||String.IsNullOrEmpty(x.Url)))throw new InvalidDataException();
            profiles=saved;
        }catch{locked=true;}
    }
    static void Commit(List<Profile> next){
        if(locked)throw new IOException();
        Directory.CreateDirectory(folder);
        string temp=Path.Combine(folder,Guid.NewGuid()+".tmp");
        File.WriteAllText(temp,json.Serialize(next.Select(x=>new {x.Name,x.Url,x.Model}).ToArray()));
        if(File.Exists(database))File.Replace(temp,database,null);else File.Move(temp,database);
        profiles=next;
    }
    static bool ValidUrl(string url){
        Uri uri;
        return Uri.TryCreate(url,UriKind.Absolute,out uri)&&uri.Scheme=="https"&&uri.UserInfo==""&&uri.Query==""&&uri.Fragment==""&&uri.AbsolutePath.EndsWith("/chat/completions",StringComparison.OrdinalIgnoreCase);
    }
    static bool ValidModel(string model){
        return System.Text.RegularExpressions.Regex.IsMatch(model,@"\A[a-zA-Z0-9][a-zA-Z0-9_-]*(?:/[a-zA-Z0-9_-]+)?(?::[a-zA-Z0-9._-]+)?\z")&&model.Length<=120;
    }
    void Central(){
        string codex=File.Exists(script)&&File.Exists(node)?"encontrado":"não encontrado";
        string anth=File.Exists(claude)?"encontrado":"não encontrado";
        List(10,"Conexões e instalações",new[]{
            "Escolher IA para conversar",
            "Adicionar conexão por API",
            "Procurar modelos instalados no Ollama",
            "Instalar modelo pelo Ollama",
            "Obter Ollama para Windows no site oficial",
            "Remover conexão salva",
            "Codex "+codex+" • Claude "+anth+" • detalhes",
            "Escolher modelo GGUF do llama.cpp",
            "Adicionar OpenAI Responses",
            "Adicionar Anthropic Messages",
            "Configurar pasta do DOSVOX",
            "Remover integração do menu DOSVOX",
            "Restaurar backup do Dosvox.ini",
            "Instalar Qwen3 0.6B pelo Ollama • 523 MB",
            "Instalar Qwen3 1.7B pelo Ollama • 1,4 GB"
        },0,i=>{
            if(i==0)Choose(1);
            if(i==1)FormFields(false);
            if(i==2)Local("");
            if(i==3)FormFields(true);
            if(i==4 && Confirm("Abrir o site externo do Ollama no navegador?"))try{Process.Start("https://ollama.com/download/windows");}catch{Say("Abra ollama.com/download/windows");}
            if(i==5)RemoveProfile();
            if(i==7)ChooseGGUF();
            if(i==8)FormFields(false,"openai");
            if(i==9)FormFields(false,"anthropic");
            if(i==10)ConfigureDosvox();
            if(i==11||i==12)ManageIni(i==12);
            if(i==13||i==14){
                string model=i==13?"qwen3:0.6b":"qwen3:1.7b";
                if(Confirm("Usar internet para baixar "+model+" pelo Ollama? Aproximadamente "+(i==13?"523 MB":"1,4 GB")+"."))Local(model);
            }
            if(i==6)Say("Codex "+codex+". Claude "+anth+". Login não verificado. "+profiles.Count+" conexões salvas.");
        });
        if(locked)Say("Erro de leitura. Conexões salvas bloqueadas para evitar perda de dados.");
    }
    void RemoveProfile(){
        if(profiles.Count==0){Say("Não há conexões salvas.");return;}
        List(11,"Remover apenas do VoxIA",names.Skip(SavedStart).ToArray(),0,i=>{
            if(!Confirm("Remover "+names[i+SavedStart]+" do VoxIA? O modelo e a conta serão mantidos."))return;
            try{var next=profiles.ToList();next.RemoveAt(i);Commit(next);provider=2;Central();Say("Conexão removida.");}
            catch{Say("Erro ao remover a conexão.");}
        });
    }
    bool Confirm(string msg){
        Say(msg);
        return MessageBox.Show(this,msg,"VoxIA",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
    }
    void FormFields(bool local,string official=null){
        Screen(12,local?"Instalar modelo local":official==null?"Nova conexão compatível com Chat Completions":"Nova conexão "+official);
        var fields=local?new[]{"Modelo do catálogo Ollama, por exemplo llama3:8b"}:
            new[]{"Nome da conexão","URL HTTPS completa terminada em /chat/completions","Identificador do modelo","Chave da API, somente nesta sessão"};
        var boxes=new TextBox[fields.Length];
        var panel=new Panel{Dock=DockStyle.Fill,AutoScroll=true};
        body.Controls.Add(panel);panel.BringToFront();
        for(int i=0;i<fields.Length;i++){
            int y=i*74;
            panel.Controls.Add(new Label{Text=fields[i],Top=y,Width=panel.Width,Height=34,Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top});
            var field=new TextBox{Top=y+34,AccessibleName=fields[i],Width=panel.Width-20,Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top,TabIndex=i,UseSystemPasswordChar=i==3};
            field.Enter+=(s,e)=>Say(field.AccessibleName);
            boxes[i]=field;panel.Controls.Add(field);
        }
        if(official!=null){
            boxes[0].Text=official;boxes[1].ReadOnly=true;boxes[1].Text=Address(official);
            boxes[1].AccessibleName="Endereço oficial "+Address(official);
        }
        var button=new Button{BackColor=Color.White,ForeColor=Color.Black,Text=local?"Confirmar instalação":"Salvar conexão",Width=280,Height=44,Top=fields.Length*74,TabIndex=fields.Length};
        panel.Controls.Add(button);
        button.Enter+=(s,e)=>Say(button.Text);
        button.Click+=(s,e)=>{
            var v=boxes.Select(b=>b.Text.Trim()).ToArray();
            if(local){
                if(!ValidModel(v[0])){Say("Nome inválido. Use nome e versão do catálogo.");return;}
                if(Confirm("Baixar "+v[0]+" pelo Ollama? Pode consumir vários gigabytes de internet e disco."))Local(v[0]);
                return;
            }
            if(v.Any(String.IsNullOrWhiteSpace)||(official==null&&!ValidUrl(v[1]))){Say("Preencha todos os campos e confira a URL HTTPS.");return;}
            if(profiles.Any(x=>String.Equals(x.Name,v[0],StringComparison.OrdinalIgnoreCase))){Say("Use outro nome para esta conexão.");return;}
            if(!Confirm("Salvar "+v[0]+"? A chave não será salva. Ao conversar, a chave e as perguntas serão enviadas para "+new Uri(v[1]).IdnHost+". Pode haver cobrança."))return;
            try{
                var profile=new Profile{Name=v[0],Url=official??v[1],Model=v[2]};
                profile.SessionKey=v[3];SaveProfile(profile);boxes[3].Clear();
            }
            catch{Say("Não foi possível proteger ou salvar a conexão.");}
        };
        boxes[0].Focus();Say(fields[0]+". Tab avança. Esc volta.");
    }
    bool Ready(){
        if(provider<SavedStart)return true;
        var item=profiles[provider-SavedStart];
        if(item.Url=="local"||!String.IsNullOrEmpty(item.SessionKey))return true;
        if(!Allowed(item.Url)){Say("Endereço inválido. Confira a conexão.");return false;}
        Screen(15,"Chave temporária para "+new Uri(Address(item.Url)).IdnHost);
        var field=new TextBox{Dock=DockStyle.Top,UseSystemPasswordChar=true,AccessibleName="Chave da API"};
        body.Controls.Add(field);field.BringToFront();field.Focus();
        Say("Chave para "+new Uri(Address(item.Url)).IdnHost+". Digite e pressione Enter. Vale só nesta sessão.");
        field.KeyDown+=(s,e)=>{
            if(e.KeyCode!=Keys.Enter)return;
            e.SuppressKeyPress=true;
            if(String.IsNullOrWhiteSpace(field.Text)){Say("Digite a chave.");return;}
            item.SessionKey=field.Text.Trim();field.Clear();Chat();
        };
        return false;
    }
    void SaveProfile(Profile profile){
        var next=profiles.ToList();next.Add(profile);Commit(next);provider=names.Length-1;Choose(1);
        Say("Conexão salva. Enter para conversar com "+profile.Name+".");
    }
    const string localApi="http://127.0.0.1:11434/api/";
    static string[] Models(string data){
        var obj=json.Deserialize<Dictionary<string,object>>(data);
        return ((System.Collections.ArrayList)obj["models"]).Cast<Dictionary<string,object>>().Select(m=>(string)m["name"]).Where(x=>!String.IsNullOrWhiteSpace(x)).ToArray();
    }
    async void Local(string model){
        if(pending!=null)return;
        Screen(13,model==""?"Procurando modelos":"Baixando "+model);Say("Aguarde. Esc cancela.");
        pending=new CancellationTokenSource();var ct=pending.Token;
        try{
            using(var h=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false})){
                h.Timeout=TimeSpan.FromMinutes(90);
                if(model!=""){
                    var payload=json.Serialize(new {model=model,stream=false});
                    using(var result=await h.PostAsync(localApi+"pull",new StringContent(payload,Encoding.UTF8,"application/json"),ct)){
                        result.EnsureSuccessStatusCode();
                        var state=json.Deserialize<Dictionary<string,object>>(await result.Content.ReadAsStringAsync());
                        if((string)state["status"]!="success")throw new InvalidDataException();
                    }
                }
                using(var reply=await h.GetAsync(localApi+"tags",ct)){
                    reply.EnsureSuccessStatusCode();
                    var models=Models(await reply.Content.ReadAsStringAsync());ct.ThrowIfCancellationRequested();
                    if(models.Length==0){Central();Say("Nenhum modelo encontrado. Escolha Instalar modelo.");return;}
                    List(14,"Modelos locais • Enter conecta",models,Math.Max(0,Array.FindIndex(models,m=>m==model||m==model+":latest")),i=>{
                        int index=profiles.FindIndex(x=>x.Url=="local"&&x.Model==models[i]);
                        if(index>=0){provider=index+SavedStart;Chat();return;}
                        try{SaveProfile(new Profile{Name="Ollama",Model=models[i],Url="local"});}catch{Say("Erro ao salvar o modelo.");}
                    });
                }
            }
        }catch(Exception){if(!IsDisposed){Central();Say(ct.IsCancellationRequested?"Operação cancelada.":"Confira se o Ollama está aberto, o modelo existe e há espaço no disco.");}}
        finally{pending.Dispose();pending=null;}
    }
}



