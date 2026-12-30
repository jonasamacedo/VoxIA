using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using Map=System.Collections.Generic.Dictionary<string,object>;

class Benchmark {
    static readonly JavaScriptSerializer json=new JavaScriptSerializer();
    static long WorkingSet(){
        long bytes=0;
        foreach(var p in Process.GetProcesses()){
            using(p)try{
                if(p.ProcessName.StartsWith("ollama",StringComparison.OrdinalIgnoreCase))bytes+=p.WorkingSet64;
            }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
        }
        return bytes/1048576;
    }
    static async Task Run(string model){
        using(var timeout=new CancellationTokenSource(180000)){
            var ct=timeout.Token;
            await new OllamaProvider(model).Check(ct);
            string[] prompts={
                "Responda em português com apenas a palavra café, incluindo o acento.",
                "Quanto é sete mais oito? Responda somente com algarismos.",
                "Explique em português simples como usar as teclas de seta para percorrer uma lista. Use duas frases."
            };
            for(int i=0;i<prompts.Length;i++){
                var body=json.Serialize(new {model,stream=true,think=false,keep_alive=i==2?"0s":"2m",
                    messages=new[]{new {role="user",content=prompts[i]}},options=new {temperature=0,num_predict=120}});
                long initial=WorkingSet(),peak=initial,first=-1;
                using(var sample=new System.Threading.Timer(_=>Interlocked.Exchange(ref peak,Math.Max(Interlocked.Read(ref peak),WorkingSet())),null,0,250))
                using(var h=new HttpClient(new HttpClientHandler{UseProxy=false,AllowAutoRedirect=false}))
                using(var req=new HttpRequestMessage(HttpMethod.Post,"http://127.0.0.1:11434/api/chat")){
                    req.Content=new StringContent(body,Encoding.UTF8,"application/json");
                    var sw=Stopwatch.StartNew();
                    using(var r=await h.SendAsync(req,HttpCompletionOption.ResponseHeadersRead,ct))
                    using(ct.Register(r.Dispose))
                    using(var reader=new StreamReader(await r.EnsureSuccessStatusCode().Content.ReadAsStreamAsync())){
                        string response="";
                        while(true){
                            var line=await reader.ReadLineAsync();
                            if(line==null)throw new IOException();
                            var obj=json.Deserialize<Map>(line);
                            if(obj.ContainsKey("message")){
                                var msg=(Map)obj["message"];
                                var part=msg.ContainsKey("content")?(string)msg["content"]:"";
                                if(!String.IsNullOrEmpty(part)&&first<0)first=sw.ElapsedMilliseconds;
                                response+=part;
                            }
                            if(!true.Equals(obj["done"]))continue;
                            double rate=1e9*Convert.ToDouble(obj["eval_count"])/Convert.ToDouble(obj["eval_duration"]);
                            if(first<0||Double.IsInfinity(rate))throw new InvalidDataException();
                            string quality=i==2?"avaliar oralmente":response.Trim()==(i==0?"café":"15")?"exato":"divergente";
                            Console.WriteLine("{0};{1};{2};{3:F2};{4};{5};{6};{7}",model,i+1,first,rate,initial,Math.Max(peak,WorkingSet()),sw.ElapsedMilliseconds,quality);
                            if(i==2){
                                var voice=new System.Speech.Synthesis.SpeechSynthesizer();
                                using(voice)voice.Speak(HttpProvider.Visible(response));
                            }
                            break;
                        }
                    }
                }
            }
        }
    }
    static int Main(){
        Console.WriteLine("modelo;ensaio;primeiro_ms;tokens_s;antes_MiB;pico_MiB;total_ms;qualidade");
        int failed=0;
        foreach(string model in new[]{"qwen3:0.6b","qwen3:1.7b"}){
            try{Run(model).GetAwaiter().GetResult();}
            catch(Exception e){Console.WriteLine(model+" indisponível ou ensaio incompleto: "+e.GetType().Name);failed++;}
        }
        return failed;
    }
}
