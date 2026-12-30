using System;
using System.Linq;
using System.Collections.Generic;
partial class VoxIA {
    class Conversation {
        public List<Instruction> enabled=new List<Instruction>();
        public bool onlineAllowed;
        public string transcript="", draft="";
        public List<string> responses=new List<string>();
        public int position;
        public Queue<string> turns=new Queue<string>();
        public string Prompt(string q){
            return turns.Count==0?q:"Histórico anterior:\n"+String.Concat(turns)+"\nPergunta atual:\n"+q;
        }
        public void Add(string turn){
            transcript+=turn;
            turns.Enqueue(turn);
            while(turns.Count>6 || turns.Sum(t=>t.Length)>16000)turns.Dequeue();
        }
    }
    readonly Dictionary<object,Conversation> sessions=new Dictionary<object,Conversation>();
    Conversation current;
    void SwitchChat(){
        if(current!=null)current.draft=question.Text;
        object key=provider==4?(object)("gguf:"+gguf):provider<SavedStart?(object)provider:profiles[provider-SavedStart];
        if(!sessions.TryGetValue(key,out current))sessions[key]=current=new Conversation();
        question.Text=current.draft;
        history.Text=current.transcript;
    }

}
