using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Drawing;
using System.Speech.Synthesis;
using System.Diagnostics;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Collections.Generic;

partial class VoxIA : Form {
    static string Env(string key) { return Environment.GetEnvironmentVariable(key) ?? ""; }
    static string script = Path.Combine(Env("APPDATA"),@"npm\node_modules\@openai\codex\bin\codex.js");
    static string node = Path.Combine(Env("ProgramW6432").Length>0?Env("ProgramW6432"):Env("ProgramFiles"),@"nodejs\node.exe");
    static string claude = Path.Combine(Env("USERPROFILE"),@".local\bin\claude.exe");
    static JavaScriptSerializer json = new JavaScriptSerializer();
    static string[] menu = {"C  Conversar","I  Escolher inteligência artificial","E  Editor de texto","V  Voz e velocidade","A  Ajuda","S  Sair","D  Adicionar ao menu do DOSVOX"};
    dynamic speech;
    bool voice=true,dirty=false;
    int rate,provider;
    string file, last="Bem-vindo ao Vox IA.";
    TextBox question=Box("Pergunta"), history=Box("Histórico desta sessão"), editor=Box("Texto do editor");
    Label status=new Label {Dock=DockStyle.Bottom,Height=66};
    Panel body=new Panel {Dock=DockStyle.Fill};
    CancellationTokenSource pending;
    int page;
    static TextBox Box(string name) {
        return new TextBox {Multiline=true,AccessibleName=name,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,MaxLength=0,AcceptsReturn=true};
    }
    void StopVoice(){Interrupt();try{if(speech!=null)speech.Speak("",3);}catch{status.Text="Voz indisponível.";}} 
    void Say(string s) {
        Interrupt();last=s;
        status.Text=s;
        if(speech==null){status.Text="Voz indisponível. "+status.Text;return;}
        try {if(voice && s.Trim().Length>0)speech.Speak(s, 19);} catch {status.Text="Falha ao falar. Confira a voz no Windows.";}
    }
    public VoxIA() {
        Text="VoxIA 0.4";WindowState=FormWindowState.Maximized; Font=new Font("Segoe UI",14);Size=new Size(850,610);MinimumSize=new Size(550,440);
        Padding=new Padding(0);Controls.Add(body);Controls.Add(status);
        history.ReadOnly=true;
        editor.TextChanged+=(s,e)=>dirty=true;
        try {
            speech=Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice"));
            dynamic voices=speech.GetVoices("Language=416","");
            if(voices.Count>0)speech.Voice=voices.Item(0);        } catch {speech=null;}
        if(!File.Exists(script))provider=File.Exists(claude)?1:2;
        Shown+=(s,e)=>{if(Environment.GetCommandLineArgs().Contains("--ia"))Choose(1);else Home();};
        FormClosing+=(s,e)=>{if(!Discard())e.Cancel=true;else if(pending!=null)pending.Cancel();};
        FormClosed+=(s,e)=>{StopVoice();};
    }
    bool Discard(){return !dirty || MessageBox.Show("Descartar alterações do editor e sair?","VoxIA",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
    void Screen(int id,string title) {
        StopVoice();if(banner!=null&&banner.Image!=null){banner.Image.Dispose();banner.Image=null;}
        body.BackColor=Color.Black;body.ForeColor=Color.White;body.Font=Font;status.Visible=true;page=id;body.Controls.Clear(); Text="VoxIA • "+title;
        body.Controls.Add(new Label{Text=title,Dock=DockStyle.Top,Height=48});
    }
    void List(int id,string title,string[] items,int selected,Action<int> choose) {
        Screen(id,title);
        var list=new ListBox {Font=new Font("Consolas",Math.Max(16,Math.Min(32,body.Width/43)),FontStyle.Regular,GraphicsUnit.Pixel),BackColor=Color.FromArgb(86,0,96),ForeColor=Color.White,HorizontalScrollbar=true,AccessibleName=title,Dock=DockStyle.Fill,IntegralHeight=false};
        list.Items.AddRange(items);list.SelectedIndex=selected;
        list.SelectedIndexChanged+=(s,e)=>Say(list.Text);
        list.DoubleClick+=(s,e)=>{if(list.SelectedIndex>=0)choose(list.SelectedIndex);};
        list.KeyDown+=(s,e)=>{
            int i=e.KeyCode==Keys.Enter?list.SelectedIndex:id==9?"CIEVASD".IndexOf((char)e.KeyValue):-1;
            if(i>=0){e.SuppressKeyPress=true;choose(i);}
        };
        body.Controls.Add(list);list.BringToFront();list.Focus();Say(title+". Use as setas e Enter. "+list.Text);
    }

    const string root=@"C:\Winvox";
    const string letters="TELIJADSURMPVC";
    static string[] titles={"Testar o teclado","Editar texto","Ler texto","Imprimir","Jogos","Arquivos","Discos e mídias","Subdiretórios","Utilitários falados","Rede e internet","Multimídia","Executar programa","Outra janela","Configuração"};
    static string Greeting(int h){return h<5||h>=18?"DV_BOANOI":h<12?"DV_BOMDIA":"DV_BOATAR";}
    static string Wave(string id){return Path.Combine(root,id.StartsWith("_")?@"som\Letras":@"som\dosvox50",id+".wav");}
    volatile int sequence;
    readonly object audioLock=new object();
    void Interrupt(){sequence++;try{new System.Media.SoundPlayer().Stop();}catch{}}
    void Recorded(string text,params string[] ids){
        StopVoice();last=text;
        if(!voice)return;
        if(ids.Any(id=>!File.Exists(Wave(id)))){Say(text);return;}
        int ticket=sequence;
        Task.Run(()=>{
            try{
                lock(audioLock)foreach(string id in ids){
                    if(ticket!=sequence)return;
                    using(var wav=new System.Media.SoundPlayer(Wave(id)))wav.PlaySync();
                }
            }catch{if(IsHandleCreated&&!IsDisposed)BeginInvoke(new Action(()=>{if(ticket==sequence)Say(text);}));}
        });
    }
    bool first=true,confirm;
    ListBox options;
    Label prompt;
    PictureBox banner;
    void Home(){
        Screen(0,"Modo clássico");body.Controls.Clear();status.Visible=false;
        body.BackColor=Color.Black;body.ForeColor=Color.White;
        body.Font=new Font("Consolas",14);
        options=null;confirm=false;
        string id=Greeting(DateTime.Now.Hour);
        string greeting=id=="DV_BOMDIA"?"Bom dia !":id=="DV_BOATAR"?"Boa tarde !":"Boa noite !";
        var grid=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=7,Margin=Padding.Empty};
        foreach(int n in new[]{8,1,1,1,11,1,2})grid.RowStyles.Add(new RowStyle(SizeType.Percent,n*4));
        banner=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,Margin=Padding.Empty,AccessibleName="DOSVOX"};
        try{using(var img=Image.FromFile(Path.Combine(root,"dosvox_logo.jpg")))banner.Image=new Bitmap(img);}catch{}
        grid.Controls.Add(banner,0,0);
        Func<string,Color,Label> line=(text,color)=>new Label{Text=text,ForeColor=color,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,Margin=Padding.Empty};
        grid.Controls.Add(line("Sistema DOSVOX - Versão 6.3",Color.Lime),0,1);
        grid.Controls.Add(line("Instituto Tércio Pacitti - NCE/UFRJ",Color.White),0,2);
        var hello=line(greeting,Color.White);hello.Dock=DockStyle.Right;hello.AutoSize=true;hello.BackColor=Color.DarkBlue;grid.Controls.Add(hello,0,3);
        var info=new TableLayoutPanel{Dock=DockStyle.Fill,BackColor=Color.FromArgb(78,78,78),ColumnCount=2,RowCount=10,Margin=Padding.Empty};
        info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,44));info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,56));
        string[] labels={"Projeto DOSVOX","","Dúvidas técnicas","","Responsável técnico","","","Autores da versão 1.0 (1993)","Versão 6.1 (2021)",""};
        string[] credits={"http://intervox.nce.ufrj.br/dosvox","","(021)3938-3198 - CAEC - UFRJ","","Prof. Dr. Antonio Borges","(021)3938-3339 - antonio2@nce.ufrj.br","","Antonio Borges e Marcelo Pimentel","Antonio Borges, Neno Albernaz,","Júlio Silveira, Bruna Lima e Patrick Barboza"};
        for(int i=0;i<10;i++){
            info.RowStyles.Add(new RowStyle(SizeType.Percent,10));
            var a=line("   "+labels[i],Color.White);var b=line(credits[i],Color.Yellow);
            a.TextAlign=b.TextAlign=ContentAlignment.MiddleLeft;info.Controls.Add(a,0,i);info.Controls.Add(b,1,i);
        }
        grid.Controls.Add(info,0,4);
        prompt=line("DOSVOX - O que você deseja ? ",Color.White);prompt.BackColor=Color.DarkBlue;prompt.TextAlign=ContentAlignment.MiddleLeft;prompt.AccessibleRole=AccessibleRole.Alert;
        grid.Controls.Add(prompt,0,5);
        grid.Controls.Add(line("F1 Ajuda   F9 Opções   F4 Conversar   F5 Conexões e instalações   F7 VoxIA",Color.White),0,6);
        grid.Resize+=(o,e)=>{
            float px=Math.Max(9,Math.Min(grid.ClientSize.Height/32f,grid.ClientSize.Width/50f));
            var prev=grid.Font;grid.Font=new Font("Consolas",px,FontStyle.Regular,GraphicsUnit.Pixel);
            if(prev!=body.Font)prev.Dispose();
        };
        body.Controls.Add(grid);
        if(first)Recorded("Sistema DOSVOX. Versão 6.3. Instituto Tércio Pacitti. "+greeting+" "+prompt.Text,"DV_SISTOP","DV_VERSAO","_seis","_tres","DV_NCE",id,"DV_DOSVOX","DV_OQUE");
        else Recorded(prompt.Text,"DV_DOSVOX","DV_OQUE");
        first=false;
    }
    void Options(bool help){
        if(options!=null)return;
        options=new ListBox{Dock=DockStyle.Fill,BackColor=Color.Purple,ForeColor=Color.White,AccessibleName=help?"Ajuda":"Opções",IntegralHeight=false};
        for(int i=0;i<letters.Length;i++)options.Items.Add(letters[i]+" - "+titles[i]);
        options.Items.Add("F4 - Inteligência artificial");
        options.Items.Add("F5 - Conexões e instalações");options.Items.Add("F7 - Recursos VoxIA");
        options.SelectedIndexChanged+=(a,b)=>{
            int i=options.SelectedIndex;
            if(i<0)return;
            if(i<letters.Length)Recorded(options.Text,"DV_AJU_"+letters[i]);else Say(options.Text);
        };
        body.Controls.Add(options);options.BringToFront();options.Focus();options.SelectedIndex=0;
    }
    bool ClassicKey(Keys k){
        if(k==Keys.F8||k==(Keys.Control|Keys.Shift|Keys.F9)||k==(Keys.Alt|Keys.F4))return false;
        if(confirm){
            if(k==Keys.S)Close();
            else if(k==Keys.N||k==Keys.Escape)Home();
            return true;
        }
        if(k==Keys.Escape){
            if(options!=null)Home();
            else{confirm=true;prompt.Text="Confirma o fim do VoxIA (S/N) ?";Recorded(prompt.Text,"DV_CONFFIM");}
            return true;
        }
        if(k==Keys.F1||k==Keys.F9||k==Keys.Down||k==Keys.Up){
            if(options==null)Options(k==Keys.F1);
            else if(k==Keys.Down||k==Keys.Up)options.SelectedIndex=(options.SelectedIndex+(k==Keys.Down?1:-1)+options.Items.Count)%options.Items.Count;
            return true;
        }
        if(k==Keys.Enter&&options!=null){
            int i=options.SelectedIndex;
            k=i<letters.Length?(Keys)letters[i]:i==letters.Length?Keys.F4:i==letters.Length+1?Keys.F5:Keys.F7;
        }
        if(k==Keys.F4)Choose(1);
        else if(k==Keys.F5)Central();else if(k==Keys.F7)ResourcesMenu();
        else if(k==Keys.E)Choose(2);
        else if(k==Keys.L){Choose(2);Document(false);}
        else if(k==Keys.C)Choose(3);
        else if(k==Keys.H)Say(DateTime.Now.ToString("HH:mm"));
        else if(k==Keys.G)Say(DateTime.Now.ToLongDateString());
        else if(k==Keys.Enter||k==Keys.F6)Home();
        else if(letters.Contains((char)k)){
            prompt.Text="Função disponível apenas no DOSVOX original. Esc volta.";
            Say(prompt.Text);
        }
        else return false;
        return true;
    }
    void ResourcesMenu(){
        List(9,"Recursos VoxIA",menu,0,Choose);
    }
    void Choose(int i){
            if(i==0)Chat();
            if(i==1)List(1,"Escolha a IA",names.Concat(new[]{"Conexões e instalações"}).ToArray(),provider,n=>{if(n==names.Length)Central();else{provider=n;Chat();}});
            if(i==2){Screen(2,"Editor • F2 dita • Ctrl O abre • Ctrl S salva");body.Controls.Add(editor);editor.BringToFront();editor.Focus();Say("Editor. F2 dita. Control O abre. Control S salva. F5 lê.");}
            if(i==3)List(3,"Voz",new[]{"Alternar fala automática","Mais rápido","Mais devagar","Velocidade normal"},0,n=>{
                if(n==0){voice=!voice;if(!voice)StopVoice();}
                rate=n==0?rate:n==3?0:Math.Max(-10,Math.Min(10,rate+(n==1?1:-1)));
                try{if(speech!=null)speech.Rate=rate;}catch{Say("Voz indisponível");return;}
                Say(speech==null?"Voz indisponível":voice?"Voz ativa. Velocidade "+rate:"Fala desativada");
            });
            if(i==4)HelpPage();
            if(i==5)Close();if(i==6)InstallMenu();
    }
    void HelpPage(){
        Screen(4,"Ajuda");
        var help=Box("Ajuda");help.ReadOnly=true;
        help.Text="Esc volta ou cancela a consulta. F6 repete. F8 interrompe a fala. Ctrl Shift F9 alterna a voz. F4 abre a IA. F5 no início abre conexões e instalações. F7 abre os recursos VoxIA.\r\nTab muda de campo. Ctrl Enter envia a pergunta. F2 abre o ditado do Windows no editor e na pergunta. F3 na conversa propõe editar o TXT aberto. Control Shift Z desfaz a última edição do agente. Control L limpa a conversa atual. Até seis trocas recentes são reenviadas à mesma IA. O VoxIA passa a pergunta ao conector. Agentes podem consultar arquivos locais. Evite dados sensíveis. O serviço pode cobrar pelo uso.\r\nNo editor, Ctrl O abre TXT em UTF-8, Ctrl S salva e F5 lê o texto ou a seleção.";
        body.Controls.Add(help);help.BringToFront();help.Focus();Say(help.Text);
    }
    void Chat(){if(!Ready())return;
        SwitchChat(); Screen(5,names[provider]+" • F2 dita • Ctrl Enter envia • F3 agente");
        question.Dock=DockStyle.Top;question.Height=100;question.TabIndex=0;history.TabIndex=1;
        body.Controls.Add(question);question.BringToFront();body.Controls.Add(history);history.BringToFront();question.Focus();
        Say(names[provider]+". F2 dita. F5 lê. F3 edita o TXT. Conversa com memória. Control L limpa. Control Enter envia. Tab acessa o histórico.");
    }
    void Document(bool save){
        try {
            if(save){
                using(var d=new SaveFileDialog {Filter="Texto|*.txt",FileName=file??"Texto.txt"}){
                    if(d.ShowDialog()!=DialogResult.OK)return;
                    File.WriteAllText(d.FileName,editor.Text,Encoding.UTF8);file=d.FileName;
                }
            } else {
                if(dirty && MessageBox.Show("Descartar alterações e abrir outro texto?","Editor",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                using(var d=new OpenFileDialog {Filter="Texto|*.txt"}){
                    if(d.ShowDialog()!=DialogResult.OK)return;
                    editor.Text=File.ReadAllText(d.FileName,new UTF8Encoding(false,true));file=d.FileName;
                }
            }
            dirty=false;Say(save?"Texto salvo":"Texto aberto");
        } catch(Exception ex){Say("Erro no arquivo. "+ex.Message);}
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys k){
        if(page==0 && ClassicKey(k))return true;
        if(pending==null && (page==2 || page==5)){
            if(k==Keys.F2){if((msg.LParam.ToInt64() & 0x40000000)==0)Dictate();return true;}
            if(k==(Keys.Control|Keys.Shift|Keys.Z)){UndoEdit();return true;}
            if(page==5 && k==Keys.F3){SendQuestion(true);return true;}
            if(page==5 && k==(Keys.Control|Keys.L)){
                if(Confirm("Limpar conversa e rascunho desta IA?")){
                    current.turns.Clear();current.transcript=current.draft="";
                    question.Clear();history.Clear();Say("Conversa limpa.");
                }
                return true;
            }
        }
        if(page==5 && k==Keys.F5){Say(history.Focused?history.SelectedText.Length>0?history.SelectedText:history.Text:question.Text);return true;}
        if(k==Keys.F8){StopVoice();}
        else if(k==(Keys.Control|Keys.Shift|Keys.F9)){voice=!voice;if(!voice)StopVoice();Say(speech==null?"Voz indisponível":voice?"Voz ativa":"Fala desativada");}
        else if(k==Keys.F6)Say(last);
        else if(k==Keys.Escape && pending!=null)pending.Cancel();
        else if(pending!=null && k==Keys.F1)Say("Esc cancela a consulta");
        else if(k==Keys.Escape && page>=11)Central();else if(k==Keys.Escape && Environment.GetCommandLineArgs().Contains("--ia"))Close();else if(k==Keys.Escape)Home();
        else if(k==Keys.F1)HelpPage();
        else if(page==2 && k==Keys.F5)Say(editor.SelectionLength>0?editor.SelectedText:editor.Text);
        else if(page==2 && k==(Keys.Control|Keys.S))Document(true);
        else if(page==2 && k==(Keys.Control|Keys.O))Document(false);
        else if(page==5 && k==(Keys.Control|Keys.Enter))SendQuestion();
        else return base.ProcessCmdKey(ref msg,k);
        return true;
    }
    async void SendQuestion(bool agent=false){
        if(pending!=null)return;
        string q=question.Text.Trim();if(q==""){Say("Digite uma pergunta");return;}
        string path=file;
        byte[] before=null;
        string request=current.Prompt(q);
        if(agent){
            if(path==null || dirty){Say("Abra ou salve um TXT no editor antes de usar F3.");return;}
            try{
                before=ReadSmall(path);
                string source=Decode(before);
                if(source.Replace("\r\n","\n")!=editor.Text.Replace("\r\n","\n")){
                    Say("O texto no disco mudou. Abra novamente.");return;
                }
                if(!Confirm("Enviar a instrução e todo o texto de "+path+" para "+names[provider]+"? Você revisará a proposta antes de salvar."))return;
                request="Edite o texto conforme o pedido. Responda somente com o texto integral revisado, sem cercas Markdown. Pedido: "+q+"\nTexto original:\n"+source;
            }catch(Exception e){Say(e.Message);return;}
        }
        pending=new CancellationTokenSource(300000);var token=pending.Token;question.ReadOnly=true;
        Say("Consultando. Esc cancela.");
        try {
            int p=provider;
            string result=await Task.Run(()=>Ask(p,request,token));
            token.ThrowIfCancellationRequested();
            if(String.IsNullOrWhiteSpace(result))throw new Exception("Resposta vazia.");
            if(agent){Review(path,before,result);return;}
            string turn="Você:\r\n"+q+"\r\n\r\n"+names[p]+":\r\n"+result+"\r\n\r\n";
            current.Add(turn);history.AppendText(turn);question.Clear();Say(result);
        } catch(OperationCanceledException){Say("Consulta cancelada ou tempo esgotado.");}
        catch(Exception ex){Say(token.IsCancellationRequested?"Consulta interrompida.":"Falha na consulta. "+ex.Message);}
        finally {pending.Dispose();pending=null;question.ReadOnly=false;}
    }
    static async Task<string> Ask(int p,string q,CancellationToken ct){
        if(p<2){
            string direct=Path.Combine(Path.GetDirectoryName(script),@"..\node_modules\@openai\codex-win32-x64\vendor\x86_64-pc-windows-msvc\bin\codex.exe");string exe=p==0?(File.Exists(direct)?direct:node):claude;
            if(!File.Exists(exe)||p==0&&!File.Exists(script))throw new Exception("Instale o programa indicado no manual.");
            string args=p==0?"\""+script+"\" exec --ephemeral --skip-git-repo-check --sandbox read-only -":"-p --tools \"\" --no-session-persistence";
            if(exe==direct)args="exec --ephemeral --skip-git-repo-check --sandbox read-only -";string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"VoxIA-"+Guid.NewGuid())).FullName;
            try {
                var info=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir,RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8};
                using(var proc=Process.Start(info))
                using(ct.Register(()=>{try{proc.Kill();}catch{}})){
                    var output=proc.StandardOutput.ReadToEndAsync();var errors=proc.StandardError.ReadToEndAsync();
                    byte[] data=Encoding.UTF8.GetBytes(q+"\n");
                    proc.StandardInput.BaseStream.Write(data,0,data.Length);proc.StandardInput.Close();
                    proc.WaitForExit();ct.ThrowIfCancellationRequested();
                    await errors;
                    if(proc.ExitCode!=0)throw new Exception("Confira o login e a versão do "+names[p]+".");
                    return (await output).Trim();
                }
            } finally {try{Directory.Delete(dir);}catch{}}
        }
        Profile saved=p>=4?profiles[p-4]:null;
        if(saved!=null)p=saved.Url=="local"?2:3;
        string model=saved!=null?saved.Model:Env(p==2?"VOXIA_OLLAMA":"VOXIA_MODEL");
        string url=p==2?"http://127.0.0.1:11434/v1/chat/completions":saved!=null?saved.Url:Env("VOXIA_URL");
        string key=p==2?"":saved==null?Env("VOXIA_KEY"):saved.SessionKey;
        Uri endpoint;
        if(model=="" || !Uri.TryCreate(url,UriKind.Absolute,out endpoint) || p==3 && (endpoint.Scheme!="https" || key==""))throw new Exception("Configure o modelo e a conexão conforme o manual.");
        using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseProxy=p!=2})){
            client.Timeout=TimeSpan.FromMinutes(5);
            if(p==3)client.DefaultRequestHeaders.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",key);
            var payload=json.Serialize(new {model=model,messages=new[]{new {role="user",content=q}},stream=false});
            using(var response=await client.PostAsync(endpoint,new StringContent(payload,Encoding.UTF8,"application/json"),ct)){
                response.EnsureSuccessStatusCode();
                return Parse(await response.Content.ReadAsStringAsync());
            }
        }
    }
    static string Parse(string s){
        var obj=json.Deserialize<Dictionary<string,object>>(s);
        var choice=(Dictionary<string,object>)((System.Collections.ArrayList)obj["choices"])[0];
        return (string)((Dictionary<string,object>)choice["message"])["content"];
    }
    [STAThread] static int Main(string[] args){
        Application.EnableVisualStyles();
        if(args.Contains("--teste")){
            try{
                if(Parse("{\"choices\":[{\"message\":{\"content\":\"olá\"}}]}")!="olá")return 2;
                using(var app=new VoxIA()){
                    app.voice=false;app.Opacity=0;app.ShowInTaskbar=false;app.Show();Application.DoEvents();using(var bmp=new Bitmap(app.Width,app.Height)){app.DrawToBitmap(bmp,new Rectangle(0,0,app.Width,app.Height));bmp.Save("menu.png");}if(Greeting(4)!="DV_BOANOI"||Greeting(5)!="DV_BOMDIA"||Greeting(11)!="DV_BOMDIA"||Greeting(12)!="DV_BOATAR"||Greeting(17)!="DV_BOATAR"||Greeting(18)!="DV_BOANOI")return 5;
                    app.ClassicKey(Keys.F5);if(app.page!=10)return 9;
                    using(var snap=new Bitmap(app.Width,app.Height)){
                        app.DrawToBitmap(snap,new Rectangle(0,0,app.Width,app.Height));snap.Save("central.png");
                    }
                    {
                        folder=Path.Combine(Path.GetTempPath(),"VoxIATeste-"+Guid.NewGuid());
                        database=Path.Combine(folder,"teste.json");
                        string address="https://example.org/v1/chat/completions";
                        string dummy="chave-ficticia-de-teste";
                        try{
                            var sample=new Profile{Name="Teste",Url=address,Model="demo",SessionKey=dummy};
                            Commit(new List<Profile>{sample});
                            profiles.Clear();LoadProfiles();
                            if(profiles.Count!=1||File.ReadAllText(database).Contains(dummy)||profiles[0].SessionKey!=null)return 14;
                            Commit(new List<Profile>());LoadProfiles();if(profiles.Count!=0)return 15;
                        }finally{if(File.Exists(database))File.Delete(database);if(Directory.Exists(folder))Directory.Delete(folder);}
                    }
                    app.FormFields(false);if(app.page!=12)return 10;using(var snap=new Bitmap(app.Width,app.Height)){app.DrawToBitmap(snap,new Rectangle(0,0,app.Width,app.Height));snap.Save("campos.png");}
                    app.FormFields(true);app.Home();
                    if(!ValidModel("llama3:8b")||ValidModel("a & b")||ValidUrl("http://example.org/chat/completions")||!ValidUrl("https://example.org/v1/chat/completions"))return 11;
                    if(Models("{\"models\":[{\"name\":\"exemplo\"}]}")[0]!="exemplo")return 12;
                    app.ClassicKey(Keys.F9);app.ClassicKey(Keys.Down);if(app.options.SelectedIndex!=1)return 6;
                    app.ClassicKey(Keys.Escape);app.ClassicKey(Keys.Escape);if(!app.confirm)return 7;
                    app.ClassicKey(Keys.N);app.ClassicKey(Keys.F4);if(app.page!=1)return 8;
                    app.TestResources();app.Chat();if(app.history.Height<50 || app.question.Top<40)return 4;app.HelpPage();app.Home();
                    if(app.page!=0 || app.body.Controls.Count!=1)return 3;
                    File.WriteAllText("teste.log","VoxIA 0.4. Contexto, isolamento, backup, restauração, conflito, menu simulado, conexão sem chave no disco, campos, validação, catálogo simulado, horários, F9, seta, Esc, N, F4, telas e resposta simulada OK. Voz inicializada: "+(app.speech==null?"não":(string)app.speech.Voice.GetDescription())+" Codex: "+(File.Exists(node)&&File.Exists(script))+" Claude: "+File.Exists(claude));
                }
                return 0;
            }catch(Exception e){File.WriteAllText("teste.log",e.ToString());return 1;}
        }
        LoadProfiles();Application.Run(new VoxIA());return 0;
    }
}










