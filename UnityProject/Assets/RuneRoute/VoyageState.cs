using System;
using System.Collections.Generic;
using System.Linq;

namespace RuneRoute
{
    // Preview balances live only for the current Play session.
    [Serializable] public sealed class VoyageState
    {
        public const int First = 9; // W30 in the model catalogue, not the old g4 index
        public int baseModel = First, armor = -1, bank = 600, gems = 4200;
        public bool[] owned = new bool[5];
        public int[] levels = new int[4], uses = new int[36], tickets = new int[36];
        public static readonly int[] Costs = {300,900,900,2400,2400};
        public static readonly int[] Defense = {5,10,10,15,15};
        public static readonly string[] ArmorNames = {"훈련복","경장갑","탄띠 조끼","중장갑","보급 장갑"};
        public static readonly string[] Perks = {"공격력","체력","탄창","방어력"};
        public static readonly string[] Ranks = {"일반","희귀","레어","유니크","레전드"};
        public static readonly string[] Elements = {"풍","수","지","화","뇌"};
        public static readonly int[,] Counter = {{3,4},{0,4},{0,1},{1,2},{2,3}};
        public static readonly int[] Price = {100,300,800};
        public Run current = new Run();
        public Run save;
        public VoyageState()
        {
            // One sample departure per model, to allow a full first-pass art review.
            for (int i=0;i<36;i++) uses[i]=10+i%3*5;
        }
        [Serializable] public sealed class Run
        {
            public int floor=1, section=1, last=-1, hp=100, maxHp=100, charge=30, capacity=30, coins=50;
            public int target, element, difficulty, armor=-1, fight, matched;
            public bool plate;
            public int[] potions={1,1,1};
            public int[] slots={First,-1,-1,-1,-1,-1,-1,-1,-1};
            public int[] rank=new int[9], affinity=new int[9];
            public bool[] used=new bool[36];
            public int Active => Array.Find(slots,x=>x>=0);
            public int FirstSlot => Array.FindIndex(slots,0,6,x=>x>=0);
            public Run Copy()
            {
                var r=(Run)MemberwiseClone();
                r.slots=(int[])slots.Clone(); r.potions=(int[])potions.Clone();
                r.rank=(int[])rank.Clone(); r.affinity=(int[])affinity.Clone();
                r.used=(bool[])used.Clone();
                return r;
            }
            public void Swap(int a,int b)
            {
                (slots[a],slots[b])=(slots[b],slots[a]);
                (rank[a],rank[b])=(rank[b],rank[a]);
                (affinity[a],affinity[b])=(affinity[b],affinity[a]);
            }
        }
        public bool CanUse(int id) => id==First || tickets[id]>0 || uses[id]>=10+5*(id%3);
        public bool Depart(int id,int target,int element,int difficulty)
        {
            if(!CanUse(id) || save!=null) return false;
            if(id!=First)
            {
                if(tickets[id]>0) tickets[id]--;
                else uses[id]-=10+5*(id%3);
            }
            int hp=(armor==3?120:armor==1?110:100)+levels[1]*5;
            int cap=30+levels[2]+(armor==2?5:armor==4?10:0);
            current=new Run{maxHp=hp,hp=hp,capacity=cap,charge=cap,armor=armor,target=target,element=element,difficulty=difficulty};
            current.slots[0]=id;
            current.affinity[0]=element;
            return true;
        }
        public void Checkpoint() => save=current.Copy();
        public void Resume() { if(save!=null) current=save.Copy(); }
        public void Settle(Run run)
        {
            if(run==null) return;
            bank+=run.coins;
            for(int i=0;i<uses.Length;i++) if(run.used[i]) uses[i]++;
            current=new Run(); save=null;
        }
        public bool BuyArmor(int id)
        {
            if(owned[id] || gems<Costs[id])return false;
            gems-=Costs[id]; owned[id]=true; return true;
        }
        public bool BuyTicket(int id)
        {
            int amount=Price[id%3];
            if(id==First || gems<amount)return false;
            gems-=amount; tickets[id]++;return true;
        }
        public int Train()
        {
            var available=Enumerable.Range(0,4).Where(i=>levels[i]<10).ToArray();
            if(bank<100 || available.Length==0)return -1;
            int choice=available[UnityEngine.Random.Range(0,available.Length)];
            levels[choice]++; bank-=100;
            return choice;
        }
    }
}
