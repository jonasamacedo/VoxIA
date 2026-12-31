using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;

partial class VoxIA {
    readonly List<LocalLetter> lettersRead=new List<LocalLetter>();
    int mailIndex;
    TextBox mailText;
    string appointmentDir {get{return Path.Combine(folder,"Agenda");}}
    string appointmentSource;
    LocalLetter selectedMail {get{return lettersRead[mailIndex];}}
    void MailMenu(){
        List(20,"Correio e agenda",new[]{
            "Abrir cartas do Cartavox ou arquivos EML",
            "Cartas abertas nesta sessão • "+lettersRead.Count,
            "Próximos compromissos",
            "Marcar reunião ou compromisso",
            "Limpar cartas da memória"
        },0,i=>{
            if(i==0)PickLetters();
            if(i==1)MailList();
            if(i==2)Agenda();
            if(i==3)AppointmentForm(false);
            if(i==4){lettersRead.Clear();mailText=null;MailMenu();Say("Lista limpa. Arquivos originais preservados.");}
        });
    }
    async void PickLetters(){
        string[] paths;
        using(var dialog=new OpenFileDialog{Title="Escolha até 30 cartas",Multiselect=true,Filter="Cartas do Cartavox e e-mails|*.car;*.eml"}){
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            paths=dialog.FileNames;
        }
        if(paths.Length>30){Say("Selecione no máximo 30 cartas por vez.");return;}
        Screen(28,"Lendo arquivos locais");Say("Lendo cartas. Esc cancela.");
        pending=new CancellationTokenSource();var ct=pending.Token;
        try{
            var loaded=await Task.Run(()=>{
                var result=new List<LocalLetter>();
                foreach(string path in paths){
                    ct.ThrowIfCancellationRequested();
                    try{result.Add(LocalLetter.Load(path));}catch(NotSupportedException){throw;}catch(Exception){}
                }
                return result;
            },ct);
            ct.ThrowIfCancellationRequested();
            if(loaded.Count==0){MailMenu();Say("Nenhuma carta legível. Confira o formato e o limite de cinco megabytes por arquivo.");return;}
            lettersRead.Clear();lettersRead.AddRange(loaded);mailIndex=0;
            MailList();
            if(loaded.Count!=paths.Length)Say((paths.Length-loaded.Count)+" arquivos ignorados. "+selectedMail.Heading);
        }catch(Exception e){
            if(!IsDisposed){MailMenu();Say(ct.IsCancellationRequested?"Leitura cancelada.":e is NotSupportedException?e.Message:"Não foi possível ler as cartas.");}
        }finally{pending.Dispose();pending=null;}
    }
    void MailList(){
        if(lettersRead.Count==0){Say("Nenhuma carta aberta. Escolha Abrir cartas.");return;}
        List(21,"Cartas • "+lettersRead.Count,lettersRead.Select(m=>m.Heading+" • "+m.Date).ToArray(),mailIndex,i=>{mailIndex=i;MailActions();});
    }
    void MailActions(){
        List(22,"Carta • "+selectedMail.Subject,new[]{"Ler a carta","Ouvir destaques sem IA","Resumir com IA",
            "Preparar rascunho com IA","Marcar reunião a partir desta carta","Voltar às cartas"},0,i=>{
            if(i==0)ShowMail("Carta",selectedMail.FullText,false);
            if(i==1)ShowMail("Destaques locais",selectedMail.Highlights(),false);
            if(i==2||i==3)MailAI(i==3);
            if(i==4)AppointmentForm(true);
            if(i==5)MailList();
        });
    }
    void ShowMail(string title,string text,bool draft){
        Screen(draft?26:23,title+" • F5 lê • F8 para • Esc volta"+(draft?" • Ctrl S salva TXT":" • Ctrl M agenda"));
        mailText=Box(title);mailText.Text=text;mailText.ReadOnly=!draft;
        body.Controls.Add(mailText);mailText.BringToFront();mailText.Focus();mailText.Select(0,0);
        Say(title+". "+(draft?"Revise o rascunho. Control S salva o texto. Nada foi enviado. ":"")+text);
    }
    async void MailAI(bool draft){
        IProvider service;
        try{service=testProvider??Selected();}catch{Say("Confira a conexão em F4 na tela inicial.");return;}
        if(service is CLIProvider){Say("Para proteger suas cartas, use uma IA local ou uma API sem ferramentas. Escolha em F4 na tela inicial e volte com F11.");return;}
        if(selectedMail.Body.Length>16000){Say("Carta maior que 16 mil caracteres. Use os destaques locais.");return;}
        var prior=ActiveControl;
        if(!await AskInsideChat((service.External?"Envio externo com possível cobrança. ":"Processamento local. ")+
            "Usar "+service.Label+" para "+(draft?"escrever um rascunho":"resumir")+" com o assunto e o texto desta carta, sem anexos?")){
            if(prior!=null)prior.Focus();return;
        }
        var request=selectedMail.Prompt(draft);
        Screen(28,"Consultando a IA");Say("Consultando. Esc cancela.");
        pending=new CancellationTokenSource(300000);var ct=pending.Token;
        try{
            string result=await Task.Run(()=>service.Ask(request,part=>{},ct));
            ct.ThrowIfCancellationRequested();
            if(String.IsNullOrWhiteSpace(result))throw new InvalidDataException();
            ShowMail(draft?"Rascunho":"Resumo da IA. Confira na carta original",result,draft);
        }catch(Exception e){
            if(!IsDisposed){MailActions();Say(ct.IsCancellationRequested?"Consulta cancelada.":e is ProviderError?e.Message:"IA indisponível. Use os destaques locais ou configure a IA em F4 na tela inicial.");}
        }finally{pending.Dispose();pending=null;}
    }
    void SaveDraft(){
        using(var dialog=new SaveFileDialog{Filter="Texto UTF-8|*.txt",FileName="Rascunho.txt",OverwritePrompt=true}){
            if(dialog.ShowDialog(this)!=DialogResult.OK)return;
            try{
                if(!Path.GetExtension(dialog.FileName).Equals(".txt",StringComparison.OrdinalIgnoreCase))throw new IOException();
                File.WriteAllText(dialog.FileName,mailText.Text,System.Text.Encoding.UTF8);
                Say("Rascunho salvo. Nada foi enviado.");
            }catch{Say("Não foi possível salvar. Escolha um arquivo TXT.");}
        }
    }
    bool fromLetter;
    void AppointmentForm(bool fromMail){
        fromLetter=fromMail;
        Screen(24,"Reunião • data, hora, minutos e título • Ctrl Enter revisa • Esc volta");
        mailText=Box("Data, hora, duração em minutos e título");
        mailText.Text=LocalAppointment.Suggest(fromMail?selectedMail:null);
        body.Controls.Add(mailText);mailText.BringToFront();mailText.Focus();mailText.Select(0,0);
        Say("Confira ou edite a linha. Dia barra mês barra ano, hora e minutos, duração em minutos e título. Horário local. Control Enter revisa. "+mailText.Text);
    }
    IEnumerable<KeyValuePair<string,LocalAppointment>> Upcoming(){
        if(!Directory.Exists(appointmentDir))yield break;
        foreach(var path in Directory.EnumerateFiles(appointmentDir,"voxia-*.ics")){
            LocalAppointment item;
            try{item=LocalAppointment.Read(path);if(item.Start.AddMinutes(item.Minutes)<=DateTime.Now)continue;}catch{continue;}
            yield return new KeyValuePair<string,LocalAppointment>(path,item);
        }
    }
    async void Schedule(){
        try{
            var item=LocalAppointment.Parse(mailText.Text);
            if(item.Start<=DateTime.Now){Say("Informe um horário futuro.");return;}
            var conflict=Upcoming().FirstOrDefault(p=>item.Overlaps(p.Value)).Value;
            if(conflict!=null){Say("Conflito de horário com "+conflict.Display+". Escolha outro horário.");return;}
            mailText.ReadOnly=true;
            bool ok=await AskInsideChat("Salvar na agenda local? "+item.Display+". Nenhum convite será enviado.");
            mailText.ReadOnly=false;mailText.Focus();
            if(!ok)return;
            item.Save(appointmentDir);
            Agenda();Say("Compromisso salvo localmente. "+item.Display+". Enter oferece exportação do calendário.");
        }catch(FormatException e){Say(e.Message);}catch{Say("Não foi possível salvar o compromisso.");}
    }
    string ArchiveAppointment(string path){
        string archive=Path.Combine(appointmentDir,"Cancelados");
        Directory.CreateDirectory(archive);
        string dest=Path.Combine(archive,Path.GetFileName(path));
        File.Move(path,dest);
        return dest;
    }
    async void CancelAppointment(string path,string label){
        var prior=ActiveControl;
        if(!await AskInsideChat("Cancelar somente na agenda local? "+label+". O arquivo será guardado em Cancelados. Nenhum aviso será enviado.")){
            if(prior!=null)prior.Focus();return;
        }
        try{ArchiveAppointment(path);Agenda();Say("Compromisso cancelado apenas no VoxIA.");}
        catch{Say("Não foi possível cancelar o compromisso.");}
    }
    void Agenda(){
        try{
            var entries=Upcoming().OrderBy(x=>x.Value.Start).ToList();
            if(entries.Count==0){MailMenu();Say("Sem compromissos futuros. Use as setas para marcar uma reunião.");return;}
            List(25,"Agenda local • Enter abre opções",entries.Select(x=>x.Value.Display).ToArray(),0,i=>{
                appointmentSource=entries[i].Key;
                List(27,entries[i].Value.Display,new[]{"Exportar arquivo de calendário ICS","Cancelar compromisso local","Voltar à agenda"},0,n=>{
                    if(n==2){Agenda();return;}
                    if(n==1){CancelAppointment(appointmentSource,entries[i].Value.Display);return;}
                    using(var d=new SaveFileDialog{Filter="Calendário|*.ics",FileName="Reuniao.ics"}){
                        if(d.ShowDialog(this)!=DialogResult.OK)return;
                        try{
                            if(!Path.GetExtension(d.FileName).Equals(".ics",StringComparison.OrdinalIgnoreCase))throw new IOException();
                            File.Copy(appointmentSource,d.FileName,false);
                            Say("Calendário exportado. Nenhum convite enviado.");
                        }catch{Say("Escolha outro nome de arquivo ICS.");}
                    }
                });
            });
        }catch{Say("Não foi possível consultar a agenda.");}
    }
    bool MailKey(Keys k){
        if(page<20||page>28||pending!=null)return false;
        if(k==Keys.Escape){
            if(page==20){mailText=null;Home();}
            else if(page==21||page==25||page==24&&!fromLetter)MailMenu();
            else if(page==22)MailList();
            else if(page==27)Agenda();
            else MailActions();
            mailText=null;
            return true;
        }
        if((page==23||page==24||page==26)&&k==Keys.F5){Say(mailText.SelectionLength>0?mailText.SelectedText:mailText.Text);return true;}
        if(page==26&&k==(Keys.Control|Keys.S)){SaveDraft();return true;}
        if(page==24&&k==(Keys.Control|Keys.Enter)){Schedule();return true;}
        if(page==23&&k==(Keys.Control|Keys.M)){AppointmentForm(true);return true;}
        if(k==Keys.F1){Say("Setas e Enter escolhem. F5 lê o texto. F8 interrompe. Esc volta. Na carta, Control M agenda. Na reunião, Control Enter revisa. No rascunho, Control S salva.");return true;}
        return false;
    }
}
