using System;


partial class VoxIA {
    bool mutedReply;
    string partialSpeech="";
    string spokenText="";
    void BeginReply(){
        mutedReply=false;partialSpeech="";spokenText="";
    }
    void SpeakFragment(string part){
        if(mutedReply||!voice||speech==null||part.Length==0)return;
        try{speech.Speak(part,17);}catch{status.Text="Falha ao falar. F5 lê novamente.";}
    }
    void StreamFragment(string part){
        history.AppendText(part);
        partialSpeech+=part;
        int split=partialSpeech.LastIndexOfAny(new[]{'.','?','!','\n'});
        if(split<0)return;
        string sentence=partialSpeech.Substring(0,split+1);
        partialSpeech=partialSpeech.Substring(split+1);
        spokenText+=sentence;
        SpeakFragment(sentence);
    }
    void CompleteReply(string answer){
        last=answer;status.Text="Resposta concluída. F6 repete. Control e setas para cima ou baixo percorrem respostas.";
        string prefix=spokenText.TrimStart();
        if(answer.StartsWith(prefix,StringComparison.Ordinal))SpeakFragment(answer.Substring(prefix.Length));
        else if(answer!=prefix.TrimEnd())SpeakFragment(answer);
    }
    void StopVoice(){Interrupt();try{if(speech!=null)speech.Speak("",3);}catch{status.Text="Voz indisponível.";}} 
    void Say(string s) {
        Interrupt();last=s;
        status.Text=s;
        if(speech==null){status.Text="Voz indisponível. "+status.Text;return;}
        try {if(voice && s.Trim().Length>0)speech.Speak(s, 19);} catch {status.Text="Falha ao falar. Confira a voz no Windows.";}
    }
}
