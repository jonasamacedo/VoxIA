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
using System.Web.Script.Serialization;
using System.Collections.Generic;

partial class VoxIA : Form {
    static string Env(string key) { return Environment.GetEnvironmentVariable(key) ?? ""; }
    static string script = Path.Combine(Env("APPDATA"),@"npm\node_modules\@openai\codex\bin\codex.js");
    static string node = LocalPaths.Find("VOXIA_NODE","node.exe",Path.Combine(Env("ProgramFiles"),@"nodejs\node.exe"));
    static string claude = LocalPaths.Find("VOXIA_CLAUDE","claude.exe",Path.Combine(Env("USERPROFILE"),@".local\bin\claude.exe"));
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
    public VoxIA() {
        Text="VoxIA 0.5";WindowState=FormWindowState.Maximized; Font=new Font("Segoe UI",14);Size=new Size(850,610);MinimumSize=new Size(550,440);
        Padding=new Padding(0);Controls.Add(body);Controls.Add(status);
        history.ReadOnly=true;
        editor.TextChanged+=(s,e)=>dirty=true;
        try {
            speech=Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice"));
            dynamic voices=speech.GetVoices("Language=416","");
            if(voices.Count>0)speech.Voice=voices.Item(0);        } catch {speech=null;}
        provider=2;
        Shown+=(s,e)=>{if(Environment.GetCommandLineArgs().Contains("--ia"))Choose(1);else Home();};
        FormClosing+=(s,e)=>{if(!Discard())e.Cancel=true;else if(pending!=null)pending.Cancel();};
        FormClosed+=(s,e)=>{StopVoice();};
    }
    bool Discard(){return !dirty || MessageBox.Show("Descartar alterações do editor e sair?","VoxIA",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
    void Screen(int id,string title) {
        StopVoice();if(banner!=null&&banner.Image!=null){banner.Image.Dispose();banner.Image=null;}
        body.BackColor=Color.Black;body.ForeColor=Color.White;body.Font=Font;status.Visible=true;page=id;body.Controls.Clear(); Text="VoxIA • "+title;
        body.Controls.Add(new Label{Text=title,Dock=DockStyle.Top,Height=id==2||id==5?76:48});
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
        grid.Controls.Add(line("Versão teste VoxIA 0.5",Color.Lime),0,1);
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
        prompt=line("VoxIA - O que você deseja?",Color.White);prompt.BackColor=Color.DarkBlue;prompt.TextAlign=ContentAlignment.MiddleLeft;prompt.AccessibleRole=AccessibleRole.Alert;
        grid.Controls.Add(prompt,0,5);
        grid.Controls.Add(line("F1 Ajuda   F9 Opções   F4 Conversar   F5 Conexões e instalações   F7 VoxIA   F11 Correio",Color.White),0,6);
        grid.Resize+=(o,e)=>{
            float px=Math.Max(9,Math.Min(grid.ClientSize.Height/32f,grid.ClientSize.Width/50f));
            var prev=grid.Font;grid.Font=new Font("Consolas",px,FontStyle.Regular,GraphicsUnit.Pixel);
            if(prev!=body.Font)prev.Dispose();
        };
        body.Controls.Add(grid);
        Say(first?greeting+" Versão teste Vox IA, zero ponto cinco. O que você deseja?":prompt.Text);
        first=false;
    }
    void Options(bool help){
        if(options!=null)return;
        options=new ListBox{Dock=DockStyle.Fill,BackColor=Color.Purple,ForeColor=Color.White,AccessibleName=help?"Ajuda":"Opções",IntegralHeight=false};
        for(int i=0;i<letters.Length;i++)options.Items.Add(letters[i]+" - "+titles[i]);
        options.Items.Add("F4 - Inteligência artificial");
        options.Items.Add("F5 - Conexões e instalações");options.Items.Add("F7 - Recursos VoxIA");options.Items.Add("F11 - Correio e agenda");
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
            k=i<letters.Length?(Keys)letters[i]:i==letters.Length?Keys.F4:i==letters.Length+1?Keys.F5:i==letters.Length+2?Keys.F7:Keys.F11;
        }
        if(k==Keys.F4)Choose(1);
        else if(k==Keys.F5)Central();else if(k==Keys.F7)ResourcesMenu();else if(k==Keys.F11)MailMenu();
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
            if(i==1)List(1,"Escolha a IA",names.Concat(new[]{"Conexões e instalações"}).ToArray(),provider,n=>{if(n==names.Length)Central();else if(n==4)ChooseGGUF();else{provider=n;Chat();}});
            if(i==2){Screen(2,"Editor • F2 dita • F5 lê • F8 para a leitura • F1 menu");body.Controls.Add(editor);editor.BringToFront();editor.Focus();Say("Editor. F2 abre o ditado. F5 lê. F8 interrompe a leitura. F1 abre o menu.");}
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
        help.Text="Esc volta ou cancela a consulta. F6 repete. F8 interrompe a fala. Ctrl Shift F9 alterna a voz. F4 abre a IA. F5 no início abre conexões e instalações. F7 abre os recursos VoxIA. F11 no início abre correio e agenda.\r\nNa primeira pergunta online, S autoriza a conexão até fechar o VoxIA. N ou Esc cancela. F10 abre comandos, agentes e skills. Use /codex ou /claude com argumentos e Control Enter. Tab muda de campo. Ctrl Enter envia a pergunta. Control e setas para cima ou baixo percorrem respostas. F4 na conversa abre a configuração. F2 abre o ditado do Windows no editor e na pergunta. F3 na conversa propõe editar o TXT aberto. Control Shift Z desfaz a última edição do agente. Control L limpa a conversa atual. Até seis trocas recentes são reenviadas à mesma IA. O VoxIA passa a pergunta ao conector. Agentes podem consultar arquivos locais. Evite dados sensíveis. O serviço pode cobrar pelo uso.\r\nNo editor, F1 e F9 abrem o menu. "+DictationHelp+" Ctrl O abre TXT em UTF-8, Ctrl S salva e F5 lê o texto ou a seleção.";
        body.Controls.Add(help);help.BringToFront();help.Focus();Say(help.Text);
    }
    void Chat(){if(!Ready())return;
        IProvider active;
        try{active=testProvider??Selected();}catch{Say("Confira as configurações do fornecedor em F5.");return;}
        SwitchChat(); Screen(5,(testProvider==null?names[provider]:testProvider.Label)+" • F2 dita • F5 lê • Ctrl Enter envia • F10 ferramentas");
        question.Dock=DockStyle.Top;question.Height=100;question.TabIndex=0;history.TabIndex=1;
        body.Controls.Add(question);question.BringToFront();body.Controls.Add(history);history.BringToFront();question.Focus();
        Say(active.Label+(active.External?". Online. Dados externos e possível cobrança.":". Offline. Sem envio para a nuvem.")+" F10 abre comandos, agentes e skills. "+current.enabled.Count+" instruções ativas. F2 dita. F5 lê. F3 edita o TXT. Conversa com memória. Control L limpa. Control Enter envia. Tab acessa o histórico.");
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
    TaskCompletionSource<bool> answer;
    TextBox noticeBox;
    Task<bool> AskInsideChat(string message){
        var choice=new TaskCompletionSource<bool>();
        answer=choice;
        question.ReadOnly=true;
        noticeBox=Box("Confirmação. S para sim, N para não.");
        noticeBox.ReadOnly=true;
        noticeBox.Dock=DockStyle.Top;
        noticeBox.Height=Math.Min(body.Height/2,190);
        noticeBox.BackColor=Color.FromArgb(52,0,85);
        noticeBox.ForeColor=Color.White;
        noticeBox.Text=message+"\r\nS para sim. N ou Esc para cancelar. F6 repete.";
        body.Controls.Add(noticeBox);
        noticeBox.BringToFront();
        foreach(Control c in body.Controls.Cast<Control>().ToArray())if(c.Dock==DockStyle.Fill)c.BringToFront();
        noticeBox.Focus();noticeBox.Select(0,0);
        Say(noticeBox.Text);
        return choice.Task;
    }
    void AnswerInsideChat(bool yes){
        var choice=answer;
        answer=null;
        noticeBox.Dispose();
        noticeBox=null;
        question.ReadOnly=false;
        question.Focus();
        StopVoice();
        if(!yes)Say(page>=20?"Operação cancelada.":"Envio cancelado. O texto foi mantido.");
        choice.SetResult(yes);
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys k){
        if(answer!=null){
            if(k==Keys.S || k==Keys.N || k==Keys.Escape)AnswerInsideChat(k==Keys.S);
            else if(k==Keys.F6)Say(noticeBox.Text);
            else if(k==Keys.F8)StopVoice();
            else if(k==(Keys.Alt|Keys.F4))return base.ProcessCmdKey(ref msg,k);
            return true;
        }
        if(MailKey(k))return true;
        if(page==0 && ClassicKey(k))return true;
        if(pending==null && (page==2 || page==5)){
            if(page==2 && (k==Keys.F1 || k==Keys.F9)){EditorMenu();return true;}
            if(k==Keys.F2){if((msg.LParam.ToInt64() & 0x40000000)==0)Dictate();return true;}
            if(k==(Keys.Control|Keys.Shift|Keys.Z)){UndoEdit();return true;}
            if(page==5 && k==Keys.F4){Central();return true;}
            if(page==5 && k==Keys.F3){SendQuestion(true);return true;}
            if(page==5 && k==(Keys.Control|Keys.L)){ClearChat();return true;}
            if(page==5 && (k==(Keys.Control|Keys.Up)||k==(Keys.Control|Keys.Down))){ReadTurn(k==(Keys.Control|Keys.Up)?-1:1);return true;}
            if(page==5 && k==Keys.F10){Toolbox();return true;}
        }
        if(page==5 && k==Keys.F5){Say(history.Focused?history.SelectedText.Length>0?history.SelectedText:history.Text:question.Text);return true;}
        if(k==Keys.F8){mutedReply=true;StopVoice();}
        else if(k==(Keys.Control|Keys.Shift|Keys.F9)){voice=!voice;if(!voice)StopVoice();Say(speech==null?"Voz indisponível":voice?"Voz ativa":"Fala desativada");}
        else if(k==Keys.F6)Say(last);
        else if(k==Keys.Escape && pending!=null){mutedReply=true;StopVoice();pending.Cancel();status.Text="Cancelando.";}
        else if(pending!=null && k==Keys.F1)Say("Esc cancela a consulta");
        else if(k==Keys.Escape && page>=11)Central();else if(k==Keys.Escape && Environment.GetCommandLineArgs().Contains("--ia"))Close();else if(k==Keys.Escape)Home();
        else if(k==Keys.F1)HelpPage();
        else if(page==2 && k==Keys.F5)ReadEditor();
        else if(page==2 && k==(Keys.Control|Keys.S))Document(true);
        else if(page==2 && k==(Keys.Control|Keys.O))Document(false);
        else if(page==5 && k==(Keys.Control|Keys.Enter))SendQuestion();
        else return base.ProcessCmdKey(ref msg,k);
        return true;
    }
    async void SendQuestion(bool agent=false){
        if(pending!=null||answer!=null)return;
        string q=question.Text.Trim();if(q==""){Say("Digite uma pergunta");return;}
        if(q.StartsWith("//"))q=q.Substring(1);
        else if(q.StartsWith("/")){
            if(agent)Say("Use Control Enter para comandos.");else Dispatch(q);
            return;
        }
        IProvider active;
        try{active=testProvider??Selected();}catch{Say("Não foi possível preparar o fornecedor. Confira a configuração.");return;}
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
                if(!await AskInsideChat("Enviar a instrução e todo o texto de "+path+" para "+active.Label+"? "+
                    (active.External?"Envio pela internet com possível cobrança. ":"")+"Você revisará a proposta antes de salvar."))return;
                request="Edite o texto conforme o pedido. Responda somente com o texto integral revisado, sem cercas Markdown. Pedido: "+q+"\nTexto original:\n"+source;
            }catch(Exception e){Say(e.Message);return;}
        }
        if(!agent && active.External && !current.onlineAllowed){
            if(!await AskInsideChat("Autorizar "+active.Label+" até fechar o VoxIA? Perguntas, instruções e contexto recente serão enviados pela internet. Pode haver cobrança."))return;
            current.onlineAllowed=true;
        }
        request=WithInstructions(request);
        var operation=new CancellationTokenSource(300000);
        pending=operation;var token=operation.Token;question.ReadOnly=true;
        Say("Consultando "+active.Label+". Esc cancela.");
        BeginReply();
        string prefix="Você:\r\n"+q+"\r\n\r\n"+active.Label+":\r\n";
        if(!agent)history.AppendText(prefix);
        var stream=new Progress<string>(fragment=>{
            if(!agent && pending==operation && !token.IsCancellationRequested && !IsDisposed)StreamFragment(fragment);
        });
        try {
            string result=await Task.Run(()=>active.Ask(request,((IProgress<string>)stream).Report,token));
            token.ThrowIfCancellationRequested();
            if(String.IsNullOrWhiteSpace(result))throw new ProviderError("Resposta vazia.");
            if(agent){Review(path,before,result);return;}
            current.Add(prefix+result+"\r\n\r\n");
            current.responses.Add(result);current.position=current.responses.Count-1;
            question.Clear();CompleteReply(result);
        } catch(Exception ex){
            if(!IsDisposed){
                StopVoice();
                bool configure=!token.IsCancellationRequested&&!active.External;
                string notice=token.IsCancellationRequested?"Consulta cancelada ou tempo esgotado.":ex is ProviderError?ex.Message:
                    active.External?"Falha na consulta. Verifique a conexão e o login.":"Motor local indisponível.";
                Say(notice+(configure?" F4 abre as opções de configuração.":""));
            }
        }finally{
            pending=null;operation.Dispose();
            if(!IsDisposed){
                history.Text=current.transcript;history.SelectionStart=history.TextLength;history.ScrollToCaret();
                question.ReadOnly=false;question.Focus();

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
                Task.Run(()=>TestProviders()).GetAwaiter().GetResult();
                if(Parse("{\"choices\":[{\"message\":{\"content\":\"olá\"}}]}")!="olá")return 2;
                using(var app=new VoxIA()){
                    app.voice=false;app.Opacity=0;app.ShowInTaskbar=false;
                    int result=1;
                    Exception failure=null;
                    app.Shown+=(sender,ev)=>app.BeginInvoke(new Action(()=>{
                        try{result=TestScreens(app);}catch(Exception ex){failure=ex;}
                        finally{app.dirty=false;app.Close();}
                    }));
                    Application.Run(app);
                    if(failure!=null)throw failure;
                    return result;
                }
            }catch(Exception e){File.WriteAllText("teste.log",e.GetBaseException().GetType().Name+" "+(e.GetType()==typeof(Exception)?e.Message:"")+Environment.NewLine+e.GetBaseException().StackTrace);return 1;}
        }
        LoadProfiles();var main=new VoxIA();main.LoadLibrary();Application.Run(main);return 0;
    }
    static int TestScreens(VoxIA app){
        using(var bmp=new Bitmap(app.Width,app.Height)){app.DrawToBitmap(bmp,new Rectangle(0,0,app.Width,app.Height));bmp.Save("menu.png");}if(Greeting(4)!="DV_BOANOI"||Greeting(5)!="DV_BOMDIA"||Greeting(11)!="DV_BOMDIA"||Greeting(12)!="DV_BOATAR"||Greeting(17)!="DV_BOATAR"||Greeting(18)!="DV_BOANOI")return 5;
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
        app.TestMail();app.TestOnlineConsent();app.TestConversation();app.TestAccessibility();app.TestTools();app.TestResources();app.Chat();if(app.history.Height<50 || app.question.Top<40)return 4;app.HelpPage();app.Home();
        if(app.page!=0 || app.body.Controls.Count!=1)return 3;
        File.WriteAllText("teste.log","VoxIA 0.5 offline. Correio e agenda fictícios OK. Permissão por conexão, recusa, segundo envio e comando separado OK. Conversa local simulada, falha sem migração, mocks HTTP, SSE, NDJSON, 401, filtros, F8, Esc, navegação e INI restaurado OK. Biblioteca, ativação, isolamento de agentes e comandos. Contexto, isolamento, backup, restauração, conflito, menu simulado, conexão sem chave no disco, campos, validação, catálogo simulado, horários, F9, seta, Esc, N, F4, telas e resposta simulada OK. Voz inicializada: "+(app.speech==null?"não":(string)app.speech.Voice.GetDescription())+" Codex: "+(File.Exists(node)&&File.Exists(script))+" Claude: "+File.Exists(claude));
        return 0;
    }
}
