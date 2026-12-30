using System;
using System.IO;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

partial class VoxIA {
    abstract class CLIProvider : IProvider {
        protected abstract int Index {get;}
        public bool External {get{return true;}}
        public string Label {get{return names[Index]+" • modelo definido pela CLI";}}
        public Task Check(CancellationToken ct){
            ct.ThrowIfCancellationRequested();
            CommandInfo(Index==1,"--version",Path.GetTempPath());
            return Task.FromResult(true);
        }
        public async Task<string> Ask(string q,Action<string> progress,CancellationToken ct){
            await Check(ct);
            int p=Index;
            string args=p==0?"exec --ephemeral --skip-git-repo-check --sandbox read-only -":"-p --tools \"\" --no-session-persistence";
            string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"VoxIA-"+Guid.NewGuid())).FullName;
            try {
                var info=CommandInfo(p==1,args,dir);
                using(var proc=Process.Start(info))
                using(ct.Register(()=>{try{proc.Kill();}catch{}})){
                    var output=proc.StandardOutput.ReadToEndAsync();var errors=proc.StandardError.ReadToEndAsync();
                    byte[] data=Encoding.UTF8.GetBytes(q+"\n");
                    proc.StandardInput.BaseStream.Write(data,0,data.Length);proc.StandardInput.Close();
                    proc.WaitForExit();ct.ThrowIfCancellationRequested();
                    await errors;
                    if(proc.ExitCode!=0)throw new ProviderError("Confira o login e a versão do "+names[p]+".");
                    return HttpProvider.Visible(await output);
                }
            } finally {try{Directory.Delete(dir);}catch{}}
        }
    }
    sealed class ClaudeCLIProvider : CLIProvider {protected override int Index {get{return 1;}}}
    sealed class CodexCLIProvider : CLIProvider {protected override int Index {get{return 0;}}}
}
