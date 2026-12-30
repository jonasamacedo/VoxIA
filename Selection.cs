using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class VoxIA {
    const int SavedStart=5;
    string gguf=LocalPaths.Models().FirstOrDefault()??"";
    static string DefaultModel {get{return Env("VOXIA_OLLAMA").Trim()==""?"qwen3:0.6b":Env("VOXIA_OLLAMA");}}
    static string Address(string url){
        return url=="openai"?"https://api.openai.com/v1/responses":
               url=="anthropic"?"https://api.anthropic.com/v1/messages":url;
    }
    static bool Allowed(string url){return url=="openai"||url=="anthropic"||ValidUrl(url);}
    IProvider Selected(){
        switch(provider){
            case 0:return new CodexCLIProvider();
            case 1:return new ClaudeCLIProvider();
            case 2:return new OllamaProvider(DefaultModel);
            case 3:return new GenericAPIProvider(Env("VOXIA_MODEL"),Env("VOXIA_URL"),Env("VOXIA_KEY"));
            case 4:return new LlamaCppProvider(LocalPaths.Server(),gguf,LlamaCppProvider.Port());
        }
        var p=profiles[provider-SavedStart];
        if(p.Url=="local")return new OllamaProvider(p.Model);
        if(p.Url=="openai")return new OpenAIProvider(p.Model,p.SessionKey);
        if(p.Url=="anthropic")return new ClaudeProvider(p.Model,p.SessionKey);
        return new GenericAPIProvider(p.Model,p.Url,p.SessionKey);
    }
    void ChooseGGUF(){
        var paths=LocalPaths.Models();
        List(16,"Modelo llama.cpp",paths.Select(Path.GetFileName).Concat(new[]{"Localizar arquivo GGUF"}).ToArray(),0,i=>{
            if(i==paths.Length){
                using(var dialog=new OpenFileDialog{Filter="Modelo GGUF|*.gguf"}){
                    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                    gguf=dialog.FileName;
                }
            }else gguf=paths[i];
            provider=4;Chat();
        });
    }
    void ReadTurn(int direction){
        if(current.responses.Count==0){Say("Ainda não há respostas.");return;}
        current.position=Math.Max(0,Math.Min(current.responses.Count-1,current.position+direction));
        Say(current.responses[current.position]);
    }
    void ConfigureLocal(){
        Central();Say("Motor local indisponível. Confira o Ollama e o modelo instalado ou escolha llama.cpp. Use setas e Enter. Esc volta.");
    }
}
