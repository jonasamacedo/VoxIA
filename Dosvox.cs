using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;

partial class VoxIA {
    static string cachedRoot;
    static string root {get{return cachedRoot??(cachedRoot=DiscoverRoot());}set{cachedRoot=value;}}
    static string RootFile {get{return Path.Combine(folder,"dosvox.txt");}}
    static string DiscoverRoot(){
        string configured=Env("VOXIA_DOSVOX");
        if(configured!="")return configured;
        try{if(File.Exists(RootFile))return File.ReadAllText(RootFile).Trim();}catch(IOException){}
        string exe=LocalPaths.Find("DOSVOX_EXE","dosvox.exe",Path.Combine(Path.GetPathRoot(Environment.SystemDirectory),@"Winvox\dosvox.exe"));
        return exe==""?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"dosvox"):Path.GetDirectoryName(exe);
    }
    void ConfigureDosvox(){
        using(var d=new FolderBrowserDialog{Description="Pasta com dosvox.exe",SelectedPath=root}){
            Say("Escolha a pasta que contém dosvox.exe.");
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            try{
                if(!File.Exists(Path.Combine(d.SelectedPath,"dosvox.exe"))){Say("DOSVOX não encontrado nessa pasta.");return;}
                Directory.CreateDirectory(folder);
                File.WriteAllText(RootFile,d.SelectedPath);
                root=d.SelectedPath;Say("Pasta selecionada. "+root);
            }catch{Say("Não foi possível salvar a pasta.");}
        }
    }
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]
    static extern uint GetShortPathName(string path,StringBuilder output,uint size);
    static string MenuPath(string exe){
        if(exe.IndexOfAny(new[]{' ',','})<0)return exe;
        var name=new StringBuilder(1024);
        uint size=GetShortPathName(exe,name,1024);
        if(size==0||size>=1024||name.ToString().IndexOfAny(new[]{' ',','})>=0)
            throw new IOException("O DOSVOX precisa de um caminho curto. Mova o VoxIA para uma pasta sem espaços nem vírgulas.");
        return name.ToString();
    }
    static void CheckIni(string ini){
        if(!Path.GetFileName(ini).Equals("Dosvox.ini",StringComparison.OrdinalIgnoreCase)||
           Path.GetFullPath(ini).IndexOf(@"\iniOriginal\",StringComparison.OrdinalIgnoreCase)>=0 ||
           (File.GetAttributes(ini)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Use um Dosvox.ini ativo fora de iniOriginal.");
    }
    static string BackupIni(string ini){
        string copy=ini+"."+Guid.NewGuid()+".bak";
        File.Copy(ini,copy);return copy;
    }
    static string RemoveMenu(string ini,string exe){
        CheckIni(ini);
        string expected="x,"+MenuPath(exe)+",-voxia, VoxIA";
        var value=new StringBuilder(2048);
        for(int i=16;i<20;i++){
            string key="Rede"+i;
            GetPrivateProfileString("PROGREDE",key,"",value,2048,ini);
            if(!value.ToString().Equals(expected,StringComparison.OrdinalIgnoreCase))continue;
            string copy=BackupIni(ini);
            if(!WritePrivateProfileString("PROGREDE",key,null,ini))throw new IOException("Não foi possível remover.");
            return copy;
        }
        throw new IOException("Nenhuma entrada desta instalação encontrada.");
    }
    static string RestoreIni(string ini,string copy){
        CheckIni(ini);
        Guid id;
        if(!copy.StartsWith(ini+".",StringComparison.OrdinalIgnoreCase)||!copy.EndsWith(".bak",StringComparison.OrdinalIgnoreCase)||
            !Guid.TryParse(Path.GetFileNameWithoutExtension(copy).Substring(Path.GetFileName(ini).Length+1),out id)||
            (File.GetAttributes(copy)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Escolha a cópia correspondente ao INI.");
        var value=new StringBuilder(2048);
        if(GetPrivateProfileString("PROGREDE",null,"",value,2048,copy)==0)throw new IOException("Backup sem menu de rede.");
        string tmp=ini+"."+Guid.NewGuid()+".tmp";
        string before=ini+"."+Guid.NewGuid()+".bak";
        File.Copy(copy,tmp);
        try{File.Replace(tmp,ini,before);}finally{if(File.Exists(tmp))File.Delete(tmp);}
        return before;
    }
    void ManageIni(bool restore){
        try{
            using(var ini=new OpenFileDialog{InitialDirectory=root,Filter="Configuração|Dosvox.ini"})
            using(var copy=new OpenFileDialog{Filter="Backup do VoxIA|Dosvox.ini.*.bak"}){
                Say("Selecione o Dosvox.ini ativo.");
                if(ini.ShowDialog(this)!=DialogResult.OK)return;
                CheckIni(ini.FileName);
                copy.InitialDirectory=Path.GetDirectoryName(ini.FileName);
                if(restore&&copy.ShowDialog(this)!=DialogResult.OK)return;
                if(!Confirm((restore?"Restaurar todo o INI, substituindo alterações posteriores? ":"Remover o atalho desta instalação? ")+ini.FileName+" Será criada uma cópia."))return;
                string result=restore?RestoreIni(ini.FileName,copy.FileName):RemoveMenu(ini.FileName,Application.ExecutablePath);
                Say("Concluído. Cópia anterior em "+result);
            }
        }catch(Exception e){Say("Operação não concluída. "+e.Message);}
    }
}
