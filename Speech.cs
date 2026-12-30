using System;
using System.Text;
using System.Threading;

partial class VoxIA {
    bool mutedReply;
    string partialSpeech="";
    int spokenChars;
    void BeginReply(){
        mutedReply=false;partialSpeech="";spokenChars=0;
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
        spokenChars+=sentence.Length;
        SpeakFragment(sentence);
    }
    void CompleteReply(string answer){
        last=answer;status.Text="Resposta concluída. F6 repete. Control e setas para cima ou baixo percorrem respostas.";
        if(spokenChars<answer.Length)SpeakFragment(answer.Substring(spokenChars));
    }
}
