using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

partial class VoxIA {
    void TestMail(){
        string original=folder;
        folder=Path.Combine(Path.GetTempPath(),"VoxMail-"+Guid.NewGuid());
        Directory.CreateDirectory(folder);
        string file=Path.Combine(folder,"carta.car");
        string raw="From: Ana <ana@example.invalid>\r\nSubject: =?utf-8?B?UmV1bmnDo28=?=\r\nDate: Tue, 22 Dec 2026 10:00:00 -0300\r\nMIME-Version: 1.0\r\n"+
            "Content-Type: multipart/mixed; boundary=TESTE\r\n\r\n--TESTE\r\nContent-Type: text/plain; charset=UTF-8\r\nContent-Transfer-Encoding: quoted-printable\r\n\r\n"+
            "Ol=C3=A1. Reuni=C3=A3o em 19/02/2099 =C3=A0s 14h30.\r\n--TESTE\r\nContent-Type: application/octet-stream; name=teste.bin\r\nContent-Disposition: attachment; filename=teste.bin\r\nContent-Transfer-Encoding: base64\r\n\r\nQU5FWE8=\r\n--TESTE--\r\n";
        File.WriteAllText(file,raw,Encoding.ASCII);
        try{
            var letter=LocalLetter.Load(file);
            AssertQA(letter.Subject=="Reunião"&&letter.Body.Contains("Olá")&&letter.Attachments==1,"MIME");
            AssertQA(!letter.Prompt(true).Contains("ANEXO")&&!letter.Prompt(false).Contains("example.invalid"),"anexos e endereço");
            AssertQA(letter.Highlights().Contains("14h30")&&File.ReadAllText(file)==raw,"original preservado");
            var item=LocalAppointment.Parse(LocalAppointment.Suggest(letter));
            AssertQA(item.Start==new DateTime(2099,2,19,14,30,0),"horário sugerido");
            AssertQA(item.Overlaps(LocalAppointment.Parse("19/02/2099 15:00 30 Outra"))&&!item.Overlaps(LocalAppointment.Parse("19/02/2099 15:30 30 Outra")),"conflitos");
            try{LocalAppointment.Parse("31/02/2099 14:30 30 Erro");throw new Exception("data inválida aceita");}catch(FormatException){}
            var key=new Message();
            ClassicKey(Keys.F11);AssertQA(page==20,"F11");
            lettersRead.Add(letter);mailIndex=0;
            MailList();MailActions();ShowMail("Carta",letter.FullText,false);
            ProcessCmdKey(ref key,Keys.F5);AssertQA(last.Contains("Olá"),"F5 na carta");
            using(var snap=new System.Drawing.Bitmap(Width,Height)){
                DrawToBitmap(snap,new System.Drawing.Rectangle(0,0,Width,Height));snap.Save("carta.png");
            }
            ProcessCmdKey(ref key,Keys.Control|Keys.M);
            AssertQA(page==24,"agendar");
            ProcessCmdKey(ref key,Keys.Control|Keys.Enter);
            AssertQA(answer!=null&&!Directory.Exists(appointmentDir),"agenda aguarda");
            ProcessCmdKey(ref key,Keys.N);Application.DoEvents();
            AssertQA(!Directory.Exists(appointmentDir),"recusa agenda");
            mailText.Text+="; ação, café "+new string('á',60);
            ProcessCmdKey(ref key,Keys.Control|Keys.Enter);
            ProcessCmdKey(ref key,Keys.S);Application.DoEvents();
            var saved=Upcoming().Single();
            AssertQA(page==25&&saved.Value.Title.Contains("; ação, café")&&saved.Value.Start==item.Start,"ICS UTF-8");
            AssertQA(File.ReadAllLines(saved.Key).All(x=>Encoding.UTF8.GetByteCount(x)<=75)&&!File.ReadAllText(saved.Key).Contains("ATTENDEE"),"ICS sem envio");
            string archived=ArchiveAppointment(saved.Key);
            AssertQA(!Upcoming().Any()&&File.Exists(archived),"cancelamento local");
            File.Delete(archived);Directory.Delete(Path.GetDirectoryName(archived));Directory.Delete(appointmentDir);
            testProvider=new MockProvider();MailActions();MailAI(false);
            AssertQA(answer!=null&&pending==null,"consentimento independente");
            ProcessCmdKey(ref key,Keys.S);Application.DoEvents();FinishTestMail();
            AssertQA(page==23&&mailText.Text.Contains("Ação concluída"),"resumo simulado");
            MailActions();MailAI(true);ProcessCmdKey(ref key,Keys.S);Application.DoEvents();FinishTestMail();
            AssertQA(page==26&&!mailText.ReadOnly&&mailText.Text.Contains("Ação concluída"),"rascunho editável");
            MailActions();MailAI(true);ProcessCmdKey(ref key,Keys.N);Application.DoEvents();
            AssertQA(page==22&&pending==null&&answer==null,"recusa de envio para IA");
        }finally{
            File.Delete(file);if(!Directory.EnumerateFileSystemEntries(folder).Any())Directory.Delete(folder);
            folder=original;testProvider=null;lettersRead.Clear();mailText=null;Home();
        }
    }
    void FinishTestMail(){
        var sw=System.Diagnostics.Stopwatch.StartNew();
        while((pending!=null||page==22||page==28)&&sw.ElapsedMilliseconds<5000){
            Application.DoEvents();System.Threading.Thread.Sleep(5);
        }
    }
}
