using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Forms;

partial class VoxIA {
    sealed class FakeHttp : HttpMessageHandler {
        readonly Func<HttpRequestMessage,string,HttpResponseMessage> respond;
        public FakeHttp(Func<HttpRequestMessage,string,HttpResponseMessage> respond){this.respond=respond;}
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct){
            ct.ThrowIfCancellationRequested();
            return respond(req,await req.Content.ReadAsStringAsync());
        }
    }
    static void AssertQA(bool ok,string id){if(!ok)throw new Exception("Falha no cenário "+id);}
    static HttpResponseMessage Reply(string text){return new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(text,Encoding.UTF8)};}
    static async Task ExpectFailure(Func<Task> work,string id){
        try{await work();}catch(ProviderError){return;}
        throw new Exception("Falha esperada em "+id);
    }
    static async Task TestProviders(){
        var ct=CancellationToken.None;
        Action<string> ignore=part=>{};
        var mock=new MockProvider();
        string received="";
        AssertQA(await mock.Ask("ação",x=>received+=x,ct)=="Olá. Ação concluída." && received=="Olá. Ação concluída.","mock");
        using(var cancel=new CancellationTokenSource()){
            var watch=Stopwatch.StartNew();
            var task=mock.Ask("teste",ignore,cancel.Token);
            cancel.Cancel();
            try{await task;throw new Exception("Cancelamento ignorado");}catch(OperationCanceledException){}
            AssertQA(watch.ElapsedMilliseconds<1000,"cancelamento");
            File.WriteAllText("qa-tempo.txt","Cancelamento do mock em ms: "+watch.ElapsedMilliseconds);
        }
        var ollama=new OllamaProvider("qwen3:0.6b");
        int calls=0;
        ollama.TestHandler=()=>new FakeHttp((req,body)=>{
            calls++;
            AssertQA(req.RequestUri.Host=="127.0.0.1"&&req.Headers.Authorization==null,"somente loopback");
            if(req.RequestUri.AbsolutePath=="/api/show"){
                AssertQA(!body.Contains("fictícia"),"pré-verificação sem pergunta");
                return Reply("{\"details\":{\"format\":\"gguf\"}}");
            }
            AssertQA(req.RequestUri.AbsolutePath=="/api/chat"&&body.Contains("fictícia"),"rota local");
            return Reply("{\"message\":{\"thinking\":\"oculto\",\"content\":\"Ação. \"},\"done\":false}\n"+
                "{\"message\":{\"content\":\"Olá!\"},\"done\":true}\n");
        });
        received="";
        AssertQA(await ollama.Ask("fictícia",x=>received+=x,ct)=="Ação. Olá!" && received=="Ação. Olá!"&&calls==2,"fluxo pt-BR");
        ollama.TestHandler=()=>new FakeHttp((r,b)=>new HttpResponseMessage(HttpStatusCode.NotFound));
        await ExpectFailure(()=>ollama.Ask("teste",ignore,ct),"modelo inexistente");
        ollama.TestHandler=()=>new FakeHttp((r,b)=>{throw new HttpRequestException();});
        try{await ollama.Ask("teste",ignore,ct);throw new Exception("Rede indisponível");}catch(HttpRequestException){}
        ollama.TestHandler=()=>new FakeHttp((r,b)=>Reply("{\"remote_host\":\"exemplo\",\"details\":{\"format\":\"gguf\"}}"));
        await ExpectFailure(()=>ollama.Ask("teste",ignore,ct),"modelo remoto");
        await ExpectFailure(()=>new OllamaProvider("demo:cloud").Check(ct),"tag remota");
        await ExpectFailure(()=>ollama.Read(new StringReader("{\"done\":false}"),ignore,ct),"stream truncado");
        const string dummy="chave-ficticia";
        var open=new OpenAIProvider("demo",dummy);
        open.TestHandler=()=>new FakeHttp((req,body)=>{
            AssertQA(req.RequestUri.AbsoluteUri=="https://api.openai.com/v1/responses"&&req.Headers.Authorization.Parameter==dummy&&
                body.Contains("\"store\":false")&&!body.Contains(dummy),"Responses");
            return Reply("data: {\"type\":\"response.reasoning_text.delta\",\"delta\":\"interno\"}\n"+
                "data: {\"type\":\"response.output_text.delta\",\"delta\":\"Olá\"}\n"+
                "data: {\"type\":\"response.completed\"}\n");
        });
        AssertQA(await open.Ask("teste",ignore,ct)=="Olá","Responses texto");
        var anthropic=new ClaudeProvider("demo",dummy);
        anthropic.TestHandler=()=>new FakeHttp((req,body)=>{
            AssertQA(req.RequestUri.AbsoluteUri=="https://api.anthropic.com/v1/messages"&&req.Headers.Contains("x-api-key")&&
                req.Headers.Contains("anthropic-version")&&!body.Contains(dummy),"Messages");
            return Reply("data: {\"type\":\"content_block_delta\",\"delta\":{\"type\":\"thinking_delta\",\"thinking\":\"interno\"}}\n"+
                "data: {\"type\":\"content_block_delta\",\"delta\":{\"type\":\"text_delta\",\"text\":\"Olá\"}}\n"+
                "data: {\"type\":\"message_stop\"}\n");
        });
        AssertQA(await anthropic.Ask("teste",ignore,ct)=="Olá","Messages texto");
        var generic=new GenericAPIProvider("demo","https://example.org/v1/chat/completions",dummy);
        generic.TestHandler=()=>new FakeHttp((req,body)=>Reply("{\"choices\":[{\"message\":{\"content\":\"<think>interno</think>Olá\"}}]}"));
        AssertQA(await generic.Ask("teste",ignore,ct)=="Olá","Chat Completions");
        foreach(var api in new HttpProvider[]{open,anthropic,generic}){
            api.TestHandler=()=>new FakeHttp((req,body)=>new HttpResponseMessage(HttpStatusCode.Unauthorized));
            await ExpectFailure(()=>api.Ask("teste",ignore,ct),"401");
        }
        await ExpectFailure(()=>new GenericAPIProvider("demo","http://example.org",dummy).Check(ct),"HTTPS obrigatório");
        var local=new LlamaCppProvider("","modelo fictício.gguf",18999);
        AssertQA(local.Arguments().Contains("--host 127.0.0.1")&&!local.External,"host");
        await ExpectFailure(()=>local.Check(ct),"binário ausente");
        received="";
        string events="data: {\"choices\":[{\"delta\":{\"content\":\"<thi\"}}]}\n"+
            "data: {\"choices\":[{\"delta\":{\"content\":\"nk>oculto</think>Olá\"}}]}\ndata: [DONE]\n";
        AssertQA(await local.Read(new StringReader(events),x=>received+=x,ct)=="Olá"&&!received.Contains("oculto"),"llama SSE");
    }
    IProvider testProvider;
    void FinishTestOperation(){
        var watch=Stopwatch.StartNew();
        while((pending!=null||question.ReadOnly)&&watch.ElapsedMilliseconds<5000){
            Application.DoEvents();Thread.Sleep(5);
        }
        AssertQA(pending==null,"término");AssertQA(!question.ReadOnly,"campo editável, aguardando "+(answer!=null));AssertQA(question.CanFocus,"foco "+page);
    }
    void TestOnlineConsent(){
        int previous=provider;
        int sent=0;
        var remote=new OpenAIProvider("simulado","ficticia");
        remote.TestHandler=()=>new FakeHttp((req,body)=>{
            Interlocked.Increment(ref sent);
            return Reply("data: {\"type\":\"response.output_text.delta\",\"delta\":\"Olá\"}\n"+
                "data: {\"type\":\"response.completed\"}\n");
        });
        var key=new Message();
        try{
            provider=0;testProvider=remote;Chat();
            question.Text="Primeira";
            ProcessCmdKey(ref key,Keys.Control|Keys.Enter);
            AssertQA(answer!=null&&sent==0&&question.ReadOnly,"aguarda permissão");
            using(var snap=new System.Drawing.Bitmap(Width,Height)){
                DrawToBitmap(snap,new System.Drawing.Rectangle(0,0,Width,Height));snap.Save("permissao.png");
            }
            var no=Message.Create(noticeBox.Handle,0x100,(IntPtr)Keys.N,IntPtr.Zero);
            AssertQA(noticeBox.PreProcessMessage(ref no),"tecla N no aviso");
            AssertQA(sent==0&&question.Text=="Primeira"&&!question.ReadOnly,"recusa preserva rascunho");
            ProcessCmdKey(ref key,Keys.Control|Keys.Enter);
            var yes=Message.Create(noticeBox.Handle,0x100,(IntPtr)Keys.S,IntPtr.Zero);
            AssertQA(noticeBox.PreProcessMessage(ref yes),"tecla S no aviso");
            Application.DoEvents();FinishTestOperation();
            AssertQA(sent==1&&current.onlineAllowed,"primeiro envio autorizado");
            question.Text="Segunda";
            ProcessCmdKey(ref key,Keys.Control|Keys.Enter);
            FinishTestOperation();
            AssertQA(sent==2&&answer==null,"sem confirmação repetida");
            question.Text="/codex --version";
            ProcessCmdKey(ref key,Keys.Control|Keys.Enter);
            AssertQA(answer!=null,"comando exige autorização própria");
            ProcessCmdKey(ref key,Keys.Escape);question.Clear();
            provider=1;Chat();question.Text="Outra conexão";
            ProcessCmdKey(ref key,Keys.Control|Keys.Enter);
            AssertQA(answer!=null&&sent==2,"autorização isolada");
            ProcessCmdKey(ref key,Keys.Escape);
            provider=0;Chat();
            AssertQA(current.onlineAllowed,"retorno à conexão");
        }finally{
            provider=previous;testProvider=null;current=null;sessions.Clear();question.Clear();history.Clear();Home();
        }
    }
    void TestConversation(){
        var key=new Message();
        testProvider=new MockProvider();
        Chat();
        try{
            question.Text="Pergunta fictícia";
            ProcessCmdKey(ref key,Keys.Control|Keys.Enter);
            FinishTestOperation();
            AssertQA(question.Text=="" && history.Text.Contains("Olá. Ação concluída."),"conversa local");
            ProcessCmdKey(ref key,Keys.F6);
            AssertQA(last=="Olá. Ação concluída.","F6");
            using(var snap=new System.Drawing.Bitmap(Width,Height)){
                DrawToBitmap(snap,new System.Drawing.Rectangle(0,0,Width,Height));snap.Save("conversa.png");
            }
            question.Text="Cancelar";
            ProcessCmdKey(ref key,Keys.Control|Keys.Enter);
            ProcessCmdKey(ref key,Keys.Escape);
            FinishTestOperation();
            AssertQA(question.Text=="Cancelar"&&current.responses.Count==1&&!history.Text.Contains("Cancelar"),"cancelamento sem histórico parcial");
            var unavailable=new OllamaProvider("teste");
            unavailable.TestHandler=()=>new FakeHttp((r,b)=>{throw new HttpRequestException();});
            testProvider=unavailable;
            ProcessCmdKey(ref key,Keys.Control|Keys.Enter);
            FinishTestOperation();
            AssertQA(provider==2&&last.Contains("F4")&&question.Text=="Cancelar","falha sem fallback");
            ProcessCmdKey(ref key,Keys.F4);
            AssertQA(page==10,"configuração após falha");
        }finally{
            testProvider=null;current=null;sessions.Clear();question.Clear();history.Clear();Home();
        }
    }
    void TestAccessibility(){
        AssertQA(provider==2&&!Selected().External,"padrão local");
        Chat();
        var key=new Message();
        BeginReply();ProcessCmdKey(ref key,Keys.F8);
        AssertQA(mutedReply,"F8");
        StreamFragment("Primeira frase. ");
        CompleteReply("Primeira frase. Segunda.");
        AssertQA(last=="Primeira frase. Segunda.","F6 texto completo");
        current.responses.Add("Um");current.responses.Add("Dois");current.position=1;
        ProcessCmdKey(ref key,Keys.Control|Keys.Up);AssertQA(last=="Um","anterior");
        ProcessCmdKey(ref key,Keys.Control|Keys.Down);AssertQA(last=="Dois","seguinte");
        pending=new CancellationTokenSource();
        ProcessCmdKey(ref key,Keys.Escape);
        AssertQA(pending.IsCancellationRequested,"Esc");
        pending.Dispose();pending=null;history.Clear();sessions.Clear();current=null;
        Home();
    }
}
