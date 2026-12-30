using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
partial class VoxIA {
    public class Profile {
        public string Name,Url,Model; [System.Web.Script.Serialization.ScriptIgnore] public string SessionKey;
    }
    static string folder=Environment.GetCommandLineArgs().Contains("--teste")?Path.Combine(Path.GetTempPath(),"VoxTeste-"+Guid.NewGuid()):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VoxIA");
    static string database=Path.Combine(folder,"conexoes.json");
    static List<Profile> profiles=new List<Profile>();
    static bool locked;
    static string[] names {get{return new[]{"Codex CLI • online","Claude CLI • online","Ollama local • "+DefaultModel,"API por ambiente • online","llama.cpp • local"}.Concat(profiles.Select(x=>x.Name+" / "+x.Model+(x.Url=="local"?" • local":" • online"))).ToArray();}}
    static void LoadProfiles(){
        if(!File.Exists(database))return;
        try{
            var saved=json.Deserialize<List<Profile>>(File.ReadAllText(database));
            if(saved==null||saved.Any(x=>x==null||String.IsNullOrEmpty(x.Model)||String.IsNullOrEmpty(x.Name)||String.IsNullOrEmpty(x.Url)))throw new InvalidDataException();
            profiles=saved;
        }catch{locked=true;}
    }
    static void Commit(List<Profile> next){
        if(locked)throw new IOException();
        Directory.CreateDirectory(folder);
        string temp=Path.Combine(folder,Guid.NewGuid()+".tmp");
        File.WriteAllText(temp,json.Serialize(next.Select(x=>new {x.Name,x.Url,x.Model}).ToArray()));
        if(File.Exists(database))File.Replace(temp,database,null);else File.Move(temp,database);
        profiles=next;
    }
    static bool ValidUrl(string url){
        Uri uri;
        return Uri.TryCreate(url,UriKind.Absolute,out uri)&&uri.Scheme=="https"&&uri.UserInfo==""&&uri.Query==""&&uri.Fragment==""&&uri.AbsolutePath.EndsWith("/chat/completions",StringComparison.OrdinalIgnoreCase);
    }
    static bool ValidModel(string model){
        return System.Text.RegularExpressions.Regex.IsMatch(model,@"\A[a-zA-Z0-9][a-zA-Z0-9_-]*(?:/[a-zA-Z0-9_-]+)?(?::[a-zA-Z0-9._-]+)?\z")&&model.Length<=120;
    }
}
