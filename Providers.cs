using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string,object>;

interface IProvider {
    string Label {get;}
    bool External {get;}
    Task Check(CancellationToken ct);
    Task<string> Ask(string question,Action<string> progress,CancellationToken ct);
}

class ProviderError : Exception {
    public ProviderError(string message):base(message){}
}

class MockProvider : IProvider {
    public string Label {get{return "Simulação local";}}
    public bool External {get{return false;}}
    public Task Check(CancellationToken ct){ct.ThrowIfCancellationRequested();return Task.FromResult(true);}
    public async Task<string> Ask(string question,Action<string> progress,CancellationToken ct){
        await Task.Delay(20,ct);
        progress("Olá. ");ct.ThrowIfCancellationRequested();
        progress("Ação concluída.");
        return "Olá. Ação concluída.";
    }
}

abstract class HttpProvider : IProvider {
    protected readonly string model, endpoint, key;
    protected readonly JavaScriptSerializer codec=new JavaScriptSerializer();
    public abstract string Label {get;}
    public virtual bool External {get{return true;}}
    internal Func<HttpMessageHandler> TestHandler {get;set;}
    protected HttpProvider(string model,string endpoint,string key){
        this.model=model;this.endpoint=endpoint;this.key=key;
    }
    protected HttpClient Client(){
        return new HttpClient(TestHandler!=null?TestHandler():new HttpClientHandler{
            AllowAutoRedirect=false,UseProxy=External,UseCookies=false
        }){Timeout=TimeSpan.FromMinutes(5)};
    }
    public virtual Task Check(CancellationToken ct){
        ct.ThrowIfCancellationRequested();
        Uri uri;
        if(String.IsNullOrWhiteSpace(model)||!Uri.TryCreate(endpoint,UriKind.Absolute,out uri)||
           uri.UserInfo!=""||uri.Query!=""||uri.Fragment!=""||
           (External?(uri.Scheme!="https"||String.IsNullOrWhiteSpace(key)):
                     (uri.Scheme!="http"||uri.Host!="127.0.0.1")))
            throw new ProviderError("Confira o modelo, endereço e credenciais em Conexões.");
        return Task.FromResult(true);
    }
    protected static string Str(Map m,string k){return m!=null&&m.ContainsKey(k)?m[k] as string:null;}
    protected static Map Obj(Map m,string k){return m!=null&&m.ContainsKey(k)?m[k] as Map:null;}
    protected static Map First(Map m){
        var items=m.ContainsKey("choices")?m["choices"] as System.Collections.IList:null;
        return items!=null&&items.Count>0?items[0] as Map:null;
    }
    protected static object[] Messages(string q){return new object[]{new {role="user",content=q}};}
    protected virtual object Payload(string q){return new {model,messages=Messages(q),stream=true};}
    protected virtual void Headers(HttpRequestMessage req){
        if(!String.IsNullOrEmpty(key))req.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",key);
    }
    protected virtual string Delta(Map m){return Str(Obj(First(m),"delta"),"content");}
    protected virtual bool Finished(Map m){return false;}
    protected virtual bool Buffered {get{return false;}}
    protected virtual bool Lines {get{return false;}}
    public virtual async Task<string> Ask(string q,Action<string> progress,CancellationToken ct){
        await Check(ct);
        return await Send(q,progress,ct);
    }
    protected async Task<string> Send(string q,Action<string> progress,CancellationToken ct){
        using(var client=Client())
        using(var req=new HttpRequestMessage(HttpMethod.Post,endpoint)){
            Headers(req);
            req.Content=new StringContent(codec.Serialize(Payload(q)),Encoding.UTF8,"application/json");
            using(var response=await client.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,ct))
            using(ct.Register(response.Dispose)){
                if((int)response.StatusCode==401||(int)response.StatusCode==403)
                    throw new ProviderError("Credencial recusada. Verifique a chave e as permissões.");
                if(!response.IsSuccessStatusCode)throw new ProviderError("Falha HTTP "+(int)response.StatusCode+". Confira o modelo e o serviço.");
                if(Buffered){
                    var value=codec.Deserialize<Map>(await response.Content.ReadAsStringAsync());
                    return Visible(Str(Obj(First(value),"message"),"content"));
                }
                using(var reader=new StreamReader(await response.Content.ReadAsStreamAsync(),Encoding.UTF8)){
                    return await Read(reader,progress,ct);
                }
            }
        }
    }
    internal static string Visible(string raw){
        return System.Text.RegularExpressions.Regex.Replace(raw??"", @"(?is)<think>.*?(?:</think>|\z)","").Trim();
    }
    internal async Task<string> Read(TextReader reader,Action<string> progress,CancellationToken ct){
        var text=new StringBuilder();
        bool complete=false,hold=false;
        while(true){
            ct.ThrowIfCancellationRequested();
            string line=await reader.ReadLineAsync();
            ct.ThrowIfCancellationRequested();
            if(line==null)break;
            if(line.Length==0)continue;
            if(!Lines){
                if(!line.StartsWith("data:",StringComparison.Ordinal))continue;
                line=line.Substring(5).Trim();
                if(line=="[DONE]" && this is LlamaCppProvider){complete=true;break;}
            }
            var item=codec.Deserialize<Map>(line);
            string type=Str(item,"type");
            if(item.ContainsKey("error")||type=="error"||type=="response.failed"||type=="response.incomplete")
                throw new ProviderError("O serviço não concluiu a resposta.");
            string part=Delta(item);
            if(!String.IsNullOrEmpty(part)){
                if(text.Length+part.Length>1000000)throw new ProviderError("Resposta longa demais.");
                text.Append(part);
                // Um marcador de raciocínio pode chegar dividido entre dois eventos.
                if(part.Contains("<"))hold=true;
                if(!hold)progress(part);
            }
            if(Finished(item)){complete=true;break;}
        }
        if(!complete)throw new ProviderError("Conexão interrompida antes do fim da resposta.");
        return Visible(text.ToString());
    }
}

sealed class GenericAPIProvider : HttpProvider {
    public GenericAPIProvider(string model,string url,string key):base(model,url,key){}
    public override string Label {get{return "API "+model+" em "+(Uri.IsWellFormedUriString(endpoint,UriKind.Absolute)?new Uri(endpoint).IdnHost:"endereço inválido");}}
    protected override bool Buffered {get{return true;}}
    protected override object Payload(string q){return new {model,messages=Messages(q),stream=false};}
}
sealed class OpenAIProvider : HttpProvider {
    public OpenAIProvider(string model,string key):base(model,"https://api.openai.com/v1/responses",key){}
    public override string Label {get{return "OpenAI Responses "+model;}}
    protected override object Payload(string q){return new {model,input=q,store=false,stream=true};}
    protected override string Delta(Map m){return Str(m,"type")=="response.output_text.delta"?Str(m,"delta"):null;}
    protected override bool Finished(Map m){return Str(m,"type")=="response.completed";}
}
sealed class ClaudeProvider : HttpProvider {
    public ClaudeProvider(string model,string key):base(model,"https://api.anthropic.com/v1/messages",key){}
    public override string Label {get{return "Anthropic Messages "+model;}}
    protected override void Headers(HttpRequestMessage req){
        req.Headers.Add("x-api-key",key);req.Headers.Add("anthropic-version","2023-06-01");
    }
    protected override object Payload(string q){return new {model,messages=Messages(q),max_tokens=2048,stream=true};}
    protected override string Delta(Map m){
        var d=Obj(m,"delta");
        return Str(m,"type")=="content_block_delta"&&Str(d,"type")=="text_delta"?Str(d,"text"):null;
    }
    protected override bool Finished(Map m){return Str(m,"type")=="message_stop";}
}
sealed class OllamaProvider : HttpProvider {
    public OllamaProvider(string model):base(model,"http://127.0.0.1:11434/api/chat",null){}
    public override string Label {get{return "Ollama "+model;}}
    public override bool External {get{return false;}}
    protected override bool Lines {get{return true;}}
    protected override object Payload(string q){return new {model,messages=Messages(q),think=false,stream=true};}
    protected override string Delta(Map m){return Str(Obj(m,"message"),"content");}
    protected override bool Finished(Map m){return m.ContainsKey("done")&&true.Equals(m["done"]);}
    public override async Task Check(CancellationToken ct){
        await base.Check(ct);
        if(model.IndexOf("cloud",StringComparison.OrdinalIgnoreCase)>=0)
            throw new ProviderError("Escolha um modelo local, sem nuvem.");
        using(var h=Client())
        using(var body=new StringContent(codec.Serialize(new {model}),Encoding.UTF8,"application/json"))
        using(var response=await h.PostAsync("http://127.0.0.1:11434/api/show",body,ct)){
            if(!response.IsSuccessStatusCode)throw new ProviderError("Modelo ausente. F5 no início abre a instalação do Ollama.");
            var info=codec.Deserialize<Map>(await response.Content.ReadAsStringAsync());
            if(info.ContainsKey("remote_model")||info.ContainsKey("remote_host")||Str(Obj(info,"details"),"format")!="gguf")
                throw new ProviderError("Modelo local GGUF não confirmado. Escolha outro modelo.");
        }
    }
}
