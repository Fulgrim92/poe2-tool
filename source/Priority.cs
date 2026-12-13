using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using D=System.Drawing;

namespace Ember {
public class Pick {
    public string Name,Why,Id;
    public ReadLine Row;
    public int Weight;
}
public static class Priority {
    // These are build-specific preferences, not a respec or an inferred point budget.
    static readonly string[][] priorities={
        new[]{"Raw Power","Elemental Force","Practiced Signs","Open Mind"},
        new[]{"Potent Incantation","Stripped Defences","Secrets of the Orb"},
        new[]{"Efficient Casting","Overexposure","Stormbreaker","Efficient Killing","Empowering Infusions"},
        new[]{"All Natural","Echoing Flames","Echoing Thunder","Echoing Frost","Breaking Point"},
        new[]{"Exploit the Elements"},new[]{"Intense Flames"},
        new[]{"Pure Energy","Insightfulness","Dependable Ward","Dampening Shield","Rapid Recharge"},
        new[]{"Arcane Remnants","Vigorous Remnants","Storm's Recollection","Preservation"},
        new[]{"Arcane Intensity","Raw Mana","Cremation","Volcanic Skin","Turn the Clock Forward"},
        new[]{"Arcane Intensity","Raw Mana","Cremation","Volcanic Skin","Overzealous"}
    };
    public static int NodeScore(Site n,int stage){
        int i=Array.IndexOf(priorities[stage],n.Name);
        if(i>=0)return 135-i*8;
        if(n.Rank==3)return -1;
        string stats=n.Stats.ToLowerInvariant();
        int weight=n.Rank==2?88:12;
        if(stats.Contains("spell damage")||stats.Contains("elemental damage")||
            (stats.Contains("cast speed")&&!stats.Contains("reduced cast speed")))weight+=11;
        if(stage>=6&&stage<8&&stats.Contains("energy shield")||stage>=8&&stats.Contains("maximum mana"))weight+=12;
        return weight;
    }
    public static Site Goal(int stage,bool asc){
        var targets=Plan.All[stage].Ids.Select(i=>Vision.ById[i]).Where(s=>s.Rank==2&&s.Id.StartsWith("Ascendancy")==asc);
        var fresh=Coach.NewNodes(stage).Select(n=>n.Id).ToArray();
        return targets.OrderByDescending(t=>(fresh.Contains(t.Id)?1000:0)+NodeScore(t,stage)).FirstOrDefault();
    }
    public static Pick Passive(Frame f,int stage,Frame previous=null,List<string> ordered=null){
        var route=new HashSet<string>(ordered??Plan.All[stage].passives.Where(t=>t.weapon_set==0).Select(t=>t.id).ToList());
        var lit=new HashSet<string>(f.Nodes.Where(k=>k.Value.Gold&&route.Contains(k.Key)).Select(k=>k.Key));
        Pick best=null;
        foreach(string id in ordered??Plan.All[stage].Ids.ToList()){
            if(!route.Contains(id)||!f.Nodes.ContainsKey(id)||lit.Contains(id))continue;
            var n=Vision.ById[id];
            if(n.Rank==3)continue;
            bool starter=lit.Count==0&&id=="spells18"&&stage==0&&previous==null;
            if(!starter&&!n.Links.Any(lit.Contains))continue;
            if(previous!=null){
                Spot s;if(!previous.Nodes.TryGetValue(id,out s)||s.Gold)continue;
                if(!starter&&!n.Links.Any(x=>lit.Contains(x)&&previous.Nodes.ContainsKey(x)&&previous.Nodes[x].Gold))continue;
            }
            var queue=new Queue<Tuple<Site,int>>();
            var visited=new HashSet<string>(lit){id};
            queue.Enqueue(Tuple.Create(n,0));
            while(queue.Count>0){
                var step=queue.Dequeue();var t=step.Item1;int d=step.Item2;
                int value=NodeScore(t,stage)-16*d+NodeScore(n,stage)/6;
                if(best==null||value>best.Weight){
                    string info=t.Stats.Split(new[]{"  •  "},StringSplitOptions.None)[0];
                    best=new Pick{Id=id,Name=n.Name,Weight=value,Why=d>0?"Toward "+t.Name+"  •  "+(d+1)+" nodes":info};
                }
                if(d>=7||t.Rank>1)continue;
                foreach(string edge in t.Links){
                    if(!route.Contains(edge)||!visited.Add(edge))continue;
                    var other=Vision.ById[edge];if(other.Rank==3)continue;
                    queue.Enqueue(Tuple.Create(other,d+1));
                }
            }
        }
        return best;
    }
    static int GemScore(Gem g,int stage,int level){
        if(g.Asc||g.Min>level)return -1;
        if(g.Label==Coach.Primary(stage,level).Label)return 130;
        if(g.Min==level&&level>1)return 122;
        if(g.Label=="Firestorm")return 112;
        if(g.Label=="Flame Wall"||g.Label=="Orb of Storms")return 105;
        if(Coach.Diff(stage,g)=="New"||Coach.Diff(stage,g)=="Relink")return 92;
        if(g.Min>1)return 86;
        return 78;
    }
    public static Gem NextGem(int stage,int level,Progress state){
        return Plan.All[stage].skills.Where(g=>GemScore(g,stage,level)>=0&&!state.Done.Contains(state.Key(g)))
          .OrderByDescending(g=>GemScore(g,stage,level)).FirstOrDefault();
    }
    public static string SupportHint(int stage,Gem parent,Gem support){
        if(stage>0){
            var donor=Plan.All[stage-1].skills.FirstOrDefault(x=>x.id!=parent.id&&(x.support_skills??new Gem[0]).Any(b=>b.id==support.id)&&!Plan.All[stage].skills.Any(a=>a.id==x.id&&(a.support_skills??new Gem[0]).Any(b=>b.id==support.id)));
            if(donor!=null)return "Move from "+donor.Label+" to "+parent.Label+" if owned.";
        }
        return "Link to "+parent.Label;
    }
    public static Pick Skill(Menu m,int stage,int level,Progress state,ISet<string> equipped=null){
        Pick best=null;
        foreach(var g in Plan.All[stage].skills){
            int score=GemScore(g,stage,level);
            if(score<0||state.Done.Contains(state.Key(g)))continue;
            bool cutting=m.Kind=="Gemcutting";
            bool seen=equipped!=null&&equipped.Contains(g.Label);
            int i=m.Gems.IndexOf(g);
            if(i>=0&&m.Gates.ContainsKey(m.Rows[i]))continue;
            if(i>=0&&(!cutting||!seen)){
                string why=score==130?"Main damage skill":g.Min==level?"Available at this level":Coach.Diff(stage,g)=="Relink"?"Update this gem’s supports":"Part of this stage’s setup";
                int weight=score+(cutting?30:0);
                if(best==null||weight>best.Weight)best=new Pick{Name=g.Label,Row=m.Rows[i],Why=why,Weight=weight};
            }
            int pos=0;
            foreach(var support in g.support_skills??new Gem[0]){
                int j=m.Supports.IndexOf(support.Label);
                int weight=score+(seen?10:0)-pos++*3-(cutting?0:18);
                if(j<0||Steps.Checked(state,g,support)||support.Min>level||best!=null&&weight<=best.Weight||m.Gates.ContainsKey(m.Rows[m.Gems.Count+j]))continue;
                string why=SupportHint(stage,g,support);
                best=new Pick{Name=support.Label,Row=m.Rows[m.Gems.Count+j],Why=why,Weight=weight};
            }
        }
        return best;
    }
}
public class Offer {
    public Verdict V;
    public string Price,Key;
    public int Cost,Delta;
    public bool Pinned;
    public int X,Y;
    public byte[] Patch;
    public static int PriceOf(string s){
        int cost;
        var match=Regex.Match(s??"", @"(?i)^\s*(?:purchase cost|buy price|cost(?: to buy)?|price)\s*:?\s*([\d,\. ]+)\s*gold\s*$");
        return match.Success&&int.TryParse(Regex.Replace(match.Groups[1].Value,@"\D",""),out cost)?cost:int.MaxValue;
    }
    public static string Signature(Verdict v,string price){
        return v.Item+"|"+v.Slot+"|"+v.Required+"|"+v.Block+"|"+string.Join(",",v.Hits)+"|"+(price??"");
    }
    public static byte[] Sample(D.Bitmap b,int x,int y){
        if(b==null||x<15||y<15||x>=b.Width-15||y>=b.Height-15)return null;
        byte[] sig=new byte[75];int k=0;
        for(int i=-12;i<=12;i+=6)for(int j=-12;j<=12;j+=6){
            var c=b.GetPixel(x+j,y+i);sig[k++]=c.R;sig[k++]=c.G;sig[k++]=c.B;
        }
        return sig;
    }
    public static bool Same(byte[] a,byte[] b){
        if(a==null||b==null||a.Length!=b.Length)return false;
        int changed=0,lo=255,hi=0;
        for(int k=0;k<a.Length;k++){if(Math.Abs(a[k]-b[k])>36)changed++;lo=Math.Min(lo,a[k]);hi=Math.Max(hi,a[k]);}
        return hi-lo>=30&&changed<16;
    }
}
public class ShopVisit {
    public Offer Best;
    public int Reserve;
    public void Observe(Frame f,Dictionary<string,string> pins,int stage){
        var m=f.Panel;var v=m.Item;
        if(!m.Buying&&!m.Inventory){Best=null;return;}
        if(m.Inventory||!m.Wallet.HasValue||Best!=null&&Best.Cost>m.Wallet.Value-Reserve)Best=null;
        if(v!=null){
            string pin;bool pinned=pins.TryGetValue(v.Slot,out pin);
            int baseScore=pinned?Verdict.Check(pin,stage,f.Level).Score:0;
            int delta=v.Score-baseScore;
            string key=Offer.Signature(v,m.Price);
            bool eligible=v.Required<=f.Level&&v.Block==null&&v.Text!="Identify first"&&v.Text!="Low priority"&&delta>0;
            int cost=Offer.PriceOf(m.Price);
            if(m.Buying&&v.Block==null){
                if(cost==int.MaxValue||!m.Wallet.HasValue)v.Block="Check price and gold balance";
                else if(cost>m.Wallet.Value-Reserve)v.Block="Keep "+Reserve+" gold in reserve";
                if(v.Block!=null){eligible=false;v.Text=v.Block;}
            }
            if(!eligible&&Best!=null&&Best.V.Item==v.Item&&Best.V.Slot==v.Slot&&
              Math.Abs(f.CursorX-Best.X)<13&&Math.Abs(f.CursorY-Best.Y)<13&&v.Hits.SequenceEqual(Best.V.Hits))Best=null;
            if(eligible&&(Best==null||pinned&&!Best.Pinned||pinned==Best.Pinned&&(delta>Best.Delta||delta==Best.Delta&&cost<Best.Cost)||Best.Key==key)){
                Best=new Offer{V=v,Key=key,Cost=cost,Price=m.Price,Pinned=pinned,Delta=delta,
                    X=f.CursorX,Y=f.CursorY};
                f.TrackSeen=f.CursorPatch!=null;
            }
            m.IsTop=Best!=null&&Best.Key==key;
            if(!m.IsTop)f.TrackSeen=false;
            if(pinned)m.Compare=delta>0?"+"+delta+" vs pinned "+v.Slot:"Keep your pinned "+v.Slot+"  ("+delta+" pts)";
        }
        m.Top=Best;if(m.Inventory)Best=null;
    }
}
}
