// Compilar apenas no diretório de QA. Atua como servidor falso quando recebe --host.
using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;

class Loopback {
    static int Serve(string[] args){
        if(args[1]!="127.0.0.1")return 5;
        int port=int.Parse(args[Array.IndexOf(args,"--port")+1]);
        string model=args[Array.IndexOf(args,"--model")+1];
        string key=args[Array.IndexOf(args,"--api-key")+1];
        var listener=new TcpListener(IPAddress.Loopback,port);
        listener.Start();
        while(true){
            using(var client=listener.AcceptTcpClient())
            using(var stream=client.GetStream()){
                var reader=new StreamReader(stream);
                string request=reader.ReadLine(),line;
                bool auth=false;
                while(!String.IsNullOrEmpty(line=reader.ReadLine())){
                    if(line=="Authorization: Bearer "+key)auth=true;
                    if(line.ToLowerInvariant().Contains("100-continue")){
                        var interim=Encoding.ASCII.GetBytes("HTTP/1.1 100 Continue\r\n\r\n");
                        stream.Write(interim,0,interim.Length);
                    }
                }
                bool health=request.StartsWith("GET /health ");
                if(!health&&(!auth||!request.StartsWith("POST /v1/chat/completions ")))return 9;
                if(!health){
                    File.WriteAllText(model+".ready",Process.GetCurrentProcess().Id.ToString());
                    if(File.Exists(model+".slow"))Thread.Sleep(30000);
                }
                string body=health?"{\"status\":\"ok\"}":"data: {\"choices\":[{\"delta\":{\"content\":\"Olá, ação!\"}}]}\n\ndata: [DONE]\n\n";
                var data=Encoding.UTF8.GetBytes("HTTP/1.1 200 OK\r\nConnection: close\r\nContent-Length: "+Encoding.UTF8.GetByteCount(body)+"\r\n\r\n"+body);
                stream.Write(data,0,data.Length);
            }
        }
    }
    static string Hash(string path){
        using(var f=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");
    }
    static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("OK "+name);}
    static async Task Test(){
        string exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
        string model=Path.Combine(Path.GetDirectoryName(exe),"ação local "+Guid.NewGuid()+".gguf");
        File.WriteAllBytes(model,Encoding.ASCII.GetBytes("GGUFfixture"));
        Environment.SetEnvironmentVariable("VOXIA_LLAMA_SHA256",Hash(exe));
        Environment.SetEnvironmentVariable("VOXIA_GGUF_SHA256",Hash(model));
        Environment.SetEnvironmentVariable("VOXIA_LLAMA_PORT",null);
        try{
            int port=LlamaCppProvider.Port();
            var provider=new LlamaCppProvider(exe,model,port);
            var other=new TcpListener(IPAddress.Loopback,port);other.Start();
            try{
                try{await provider.Check(CancellationToken.None);throw new Exception("porta");}
                catch(ProviderError){Check(other.Server.IsBound,"porta ocupada preservada");}
            }finally{other.Stop();}
            using(var cts=new CancellationTokenSource(15000)){
                var answer=await provider.Ask("teste",s=>{},cts.Token);
                Check(answer=="Olá, ação!","health + HTTP + SSE + UTF-8");
                Check(Stopped(model),"processo encerrado no sucesso");
            }
            File.Delete(model+".ready");File.WriteAllText(model+".slow","");
            provider=new LlamaCppProvider(exe,model,LlamaCppProvider.Port());
            using(var cts=new CancellationTokenSource(15000)){
                var job=provider.Ask("teste",s=>{},cts.Token);
                while(!File.Exists(model+".ready")&&!job.IsCompleted)await Task.Delay(20);
                Check(!job.IsCompleted,"consulta em curso");
                var watch=Stopwatch.StartNew();
                cts.Cancel();
                try{await job;throw new Exception("cancelamento");}
                catch(OperationCanceledException){}
                catch(System.Net.Http.HttpRequestException){if(!cts.IsCancellationRequested)throw;}
                Check(Stopped(model),"processo encerrado ao cancelar");
                Console.WriteLine("Cancelamento ms: "+watch.ElapsedMilliseconds);
            }
            File.AppendAllText(model,"X");
            try{await provider.Check(CancellationToken.None);throw new Exception("hash");}
            catch(ProviderError e){Check(e.Message.Contains("Integridade"),"hash divergente");}
        }finally{foreach(string suffix in new[]{"",".ready",".slow"})File.Delete(model+suffix);}
    }
    static bool Stopped(string model){
        try{using(var child=Process.GetProcessById(int.Parse(File.ReadAllText(model+".ready"))))return child.HasExited;}
        catch(ArgumentException){return true;}
    }
    static int Main(string[] args){
        if(args.Length>0&&args[0]=="--host")return Serve(args);
        try{Test().GetAwaiter().GetResult();return 0;}
        catch(Exception e){Console.WriteLine(e.GetType().Name+" "+e.Message);return 1;}
    }
}
