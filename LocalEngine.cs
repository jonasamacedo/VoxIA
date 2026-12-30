using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;

static class LocalPaths {
    internal static string Find(string variable,string name,params string[] candidates){
        string configured=Environment.GetEnvironmentVariable(variable);
        if(!String.IsNullOrWhiteSpace(configured))return configured;
        var dirs=(Environment.GetEnvironmentVariable("PATH")??"").Split(';');
        foreach(var path in candidates.Concat(dirs.Where(x=>x.Length>2&&x[1]==':').Select(x=>Path.Combine(x,name)))){
            if(!String.IsNullOrEmpty(path)&&File.Exists(path))return path;
        }
        return "";
    }
    internal static string Ollama(){
        return Find("VOXIA_OLLAMA_EXE","ollama.exe",Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\Ollama\ollama.exe"));
    }
    internal static string Server(){
        return Find("VOXIA_LLAMA_SERVER","llama-server.exe",Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"llama\llama-server.exe"));
    }
    internal static string[] Models(){
        string dir=Environment.GetEnvironmentVariable("VOXIA_MODELS")??Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"modelos");
        string path=Environment.GetEnvironmentVariable("VOXIA_GGUF");
        try{
            var paths=Directory.Exists(dir)?Directory.GetFiles(dir,"*.gguf"):new string[0];
            return (String.IsNullOrEmpty(path)?paths:new[]{path}.Concat(paths)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }catch{return new string[0];}
    }
    internal static void Verify(string path,string pin,bool server,CancellationToken ct){
        if(!File.Exists(path))throw new ProviderError(server?"llama-server.exe ausente. Confira a instalação.":"Modelo GGUF ausente. Use F5 para localizar modelos.");
        if(String.IsNullOrEmpty(pin)){
            string side=path+".sha256";
            if(File.Exists(side))pin=File.ReadAllText(side).Trim().Split(' ')[0];
        }
        if(pin==null||pin.Length!=64)throw new ProviderError("Falta a soma SHA-256 verificada para "+Path.GetFileName(path)+". Consulte o manual.");
        using(var file=File.OpenRead(path))
        using(var hash=SHA256.Create()){
            var input=new BinaryReader(file);
            if(server){
                if(!Environment.Is64BitOperatingSystem||input.ReadUInt16()!=0x5a4d)throw new ProviderError("É necessário um executável Windows x64.");
                file.Position=60;file.Position=input.ReadInt32();
                if(input.ReadUInt32()!=0x4550||input.ReadUInt16()!=0x8664)throw new ProviderError("Arquitetura incompatível. Use x64.");
            }else if(input.ReadUInt32()!=0x46554747)throw new ProviderError("Cabeçalho GGUF inválido.");
            file.Position=0;
            byte[] buf=new byte[1048576];
            int n;
            while((n=file.Read(buf,0,buf.Length))>0){ct.ThrowIfCancellationRequested();hash.TransformBlock(buf,0,n,buf,0);}
            hash.TransformFinalBlock(buf,0,0);
            if(!String.Equals(BitConverter.ToString(hash.Hash).Replace("-",""),pin,StringComparison.OrdinalIgnoreCase))
                throw new ProviderError("Integridade não confirmada. O arquivo não será usado.");
        }
    }
}

sealed class LlamaCppProvider : HttpProvider {
    readonly string executable,path;
    readonly int port;
    public override bool External {get{return false;}}
    public override string Label {get{return "llama.cpp "+Path.GetFileName(path);}}
    internal static int Port(){
        int value;
        if(int.TryParse(Environment.GetEnvironmentVariable("VOXIA_LLAMA_PORT"),out value)&&value>=1024&&value<=65535)return value;
        var socket=new TcpListener(IPAddress.Loopback,0);
        try{socket.Start();return ((IPEndPoint)socket.LocalEndpoint).Port;}finally{socket.Stop();}
    }
    internal LlamaCppProvider(string exe,string file,int port):base("voxia","http://127.0.0.1:"+port+"/v1/chat/completions",Guid.NewGuid().ToString("N")){
        executable=exe;path=file??"";this.port=port;
    }
    internal string Arguments(){
        return "--host 127.0.0.1 --port "+port+" --model \""+path+"\" --alias voxia --ctx-size 4096 --no-webui --api-key "+key;
    }
    public override async Task Check(CancellationToken ct){
        await base.Check(ct);
        LocalPaths.Verify(executable,Environment.GetEnvironmentVariable("VOXIA_LLAMA_SHA256"),true,ct);
        LocalPaths.Verify(path,Environment.GetEnvironmentVariable("VOXIA_GGUF_SHA256"),false,ct);
        var probe=new TcpListener(IPAddress.Loopback,port);
        try{probe.ExclusiveAddressUse=true;probe.Start();}
        catch(SocketException){throw new ProviderError("Porta ocupada. Escolha outra porta para o llama.cpp.");}
        finally{probe.Stop();}
    }
    static void Stop(Process child){
        try{if(!child.HasExited)child.Kill();}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
    }
    public override async Task<string> Ask(string q,Action<string> progress,CancellationToken ct){
        await Check(ct);
        var start=new ProcessStartInfo(executable,Arguments()){
            WorkingDirectory=Path.GetDirectoryName(Path.GetFullPath(executable)),UseShellExecute=false,
            CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true
        };
        foreach(string name in start.EnvironmentVariables.Keys.Cast<string>().ToArray())
            if(name.StartsWith("LLAMA_ARG_")||name.EndsWith("_KEY")||name.EndsWith("_TOKEN"))start.EnvironmentVariables.Remove(name);
        ct.ThrowIfCancellationRequested();
        using(var child=Process.Start(start))
        using(ct.Register(()=>Stop(child))){
            try{
                child.BeginErrorReadLine();child.BeginOutputReadLine();
                using(var h=Client()){
                    h.Timeout=TimeSpan.FromSeconds(2);
                    for(int i=0;i<240;i++){
                        ct.ThrowIfCancellationRequested();
                        if(child.HasExited)throw new ProviderError("O llama.cpp encerrou. Confira a versão e o modelo.");
                        bool ready=false;
                        try{
                            using(var r=await h.GetAsync("http://127.0.0.1:"+port+"/health",ct)){
                                ready=r.IsSuccessStatusCode;
                            }
                        }catch(HttpRequestException){if(child.HasExited)throw;}
                        catch(TaskCanceledException){ct.ThrowIfCancellationRequested();}
                        if(ready&&!child.HasExited)return await Send(q,progress,ct);
                        await Task.Delay(250,ct);
                    }
                }
                throw new ProviderError("O llama.cpp não ficou pronto.");
            }finally{Stop(child);child.WaitForExit(3000);}
        }
    }
}
