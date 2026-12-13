using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Ember {
public partial class Progress {
    public int BonusOverride=-1;
    public bool TreeOnP=true;
    public bool Setup61;
    public int Bonus(){
        if(BonusOverride>=0)return Math.Min(40,BonusOverride);
        return 2*Stop.Route.SelectMany(a=>a).Count(s=>s.Task.Contains("2 passive points")&&Cleared.Contains(s.Code));
    }
}
public sealed class LevelRoute {
    public int Level,Bonus,Budget,Stage;
    public readonly List<string> Order=new List<string>();
    public readonly HashSet<string> Due=new HashSet<string>();
    public readonly HashSet<string> Bridges=new HashSet<string>();
    public readonly List<string> Steps=new List<string>();
    public string Later {get{return Order.Skip(Due.Count).FirstOrDefault();}}
    public string Source="saved";
    public int? Unspent;
    public int VisibleTaken;
    public bool CompleteView;
    public string Hint;
    // The exported jewel socket is isolated in the current GGG graph. Only infer
    // individual travel nodes with multiple neighbours in distinct planned branches.
    public static IEnumerable<string> Nodes(int stage,bool custom){
        var main=Ember.Steps.MainRoute(stage).ToList();
        if(!custom){
            foreach(string id in new[]{"attributes57","attributes83","attributes86"}){
                Site n;
                if(!main.Contains(id)&&Vision.ById.TryGetValue(id,out n)&&n.Links.Count(main.Contains)>=2)main.Add(id);
            }
        }
        return main;
    }
    static readonly Dictionary<int,List<string>> cache=new Dictionary<int,List<string>>();
    static Node[][] references;
    static List<string> Sequence(int stage,bool custom){
        if(references==null||Plan.All.Where((v,i)=>!object.ReferenceEquals(references[i],v.passives)).Any()){
            references=Plan.All.Select(p=>p.passives).ToArray();cache.Clear();
        }
        int key=stage+(custom?10:0);
        List<string> result;
        if(cache.TryGetValue(key,out result))return result;
        var ids=Nodes(stage,custom).ToList();
        var pending=new HashSet<string>(ids);
        var taken=new HashSet<string>();
        result=new List<string>();
        if(!pending.Contains("spells18"))return cache[key]=result;
        // A stage should keep the prior campaign order when those points remain connected.
        if(stage>0&&stage<=5&&!custom){
            foreach(var id in Sequence(stage-1,false)){
                if(!pending.Contains(id)||id!="spells18"&&!Vision.ById[id].Links.Any(taken.Contains))continue;
                result.Add(id);taken.Add(id);pending.Remove(id);
            }
        }
        var frame=new Frame();
        foreach(var id in ids)frame.Nodes[id]=new Spot{Gold=taken.Contains(id)};
        while(pending.Count>0){
            string id;
            if(taken.Count==0)id="spells18";
            else {
                var pick=Priority.Passive(frame,stage,null,ids);
                if(pick==null)break;
                id=pick.Id;
            }
            if(!pending.Remove(id))break;
            taken.Add(id);result.Add(id);frame.Nodes[id].Gold=true;
        }
        return cache[key]=result;
    }
    public static LevelRoute For(Progress p,int stage,int level,bool extend){
        var r=new LevelRoute{Level=Math.Max(1,Math.Min(100,level)),Stage=stage,Bonus=p.Bonus()};
        r.Budget=r.Level-1+r.Bonus;
        bool custom=p.Imports.ContainsKey(stage.ToString());
        var seq=Sequence(stage,custom);
        while(extend&&!custom&&r.Stage<5&&r.Budget>seq.Count&&!p.Imports.ContainsKey((r.Stage+1).ToString())){
            seq=Sequence(++r.Stage,false);
        }
        r.Order.AddRange(seq);
        r.Bridges.UnionWith(seq.Except(Plan.All[r.Stage].Ids));
        r.Due.UnionWith(seq.Take(r.Budget));
        return r;
    }
    public string Describe(string id){
        if(id==null)return "";
        return Bridges.Contains(id)?"Attribute · verify connection":Vision.ById[id].Name;
    }
    public static void ReadHeader(Frame f,IEnumerable<ReadLine> lines){
        var levels=new HashSet<int>();var points=new HashSet<int>();
        foreach(var row in lines.Where(l=>l.Y<.26)){
            var line=row.Clean;
            if(Regex.IsMatch(line,@"^(passive skills?|passive skill tree|passives)$"))f.TreeTitle=true;
            var lv=Regex.Match(line,@"^(?:(?:character|sorceress|stormweaver) level (\d{1,3})|level (\d{1,3}) (?:sorceress|stormweaver))$");
            if(lv.Success){
                int n=int.Parse(lv.Groups[1].Value+lv.Groups[2].Value);
                if(n>=1&&n<=100)levels.Add(n);
            }
            var unspent=Regex.Match(line,@"^(?:(\d{1,2}) (?:unspent |available )?passive skill points?(?: available| remaining| unspent)?|(?:unspent |available )?passive skill points?(?: available| remaining| unspent)? (\d{1,2}))$");
            if(unspent.Success)points.Add(int.Parse(unspent.Groups[1].Value+unspent.Groups[2].Value));
        }
        if(levels.Count==1)f.HeaderLevel=levels.Single();
        if(points.Count==1)f.FreePoints=points.Single();
    }
    public Pick PickVisible(Frame f){
        Steps.Clear();Unspent=f.FreePoints;
        var lit=new HashSet<string>(Order.Where(id=>f.Nodes.ContainsKey(id)&&f.Nodes[id].Gold));
        VisibleTaken=lit.Count;CompleteView=Due.All(f.Nodes.ContainsKey);
        int limit=Math.Min(3,Math.Min(Unspent??3,Math.Max(0,Budget-VisibleTaken)));
        string start=null;
        if(limit>0)start=Order.FirstOrDefault(id=>Due.Contains(id)&&f.Nodes.ContainsKey(id)&&!lit.Contains(id)&&
          (id=="spells18"&&lit.Count==0||Vision.ById[id].Links.Any(lit.Contains)));
        if(start==null){
            Hint=Order.Count==0?"No connected Sorceress start. Check the imported tree.":
                Unspent==0?"No unspent points shown.":Budget==0?"First point at level 2. Check your level in the guide.":
                VisibleTaken>=Budget||CompleteView&&Due.All(lit.Contains)?"Level target covered. Check quest points if needed.":
                "Pan to your last allocated point and inspect again.";
            return null;
        }
        Steps.Add(start);
        while(Steps.Count<limit){
            var adjacent=Vision.ById[Steps.Last()].Links;
            string id=Order.FirstOrDefault(x=>Due.Contains(x)&&adjacent.Contains(x)&&f.Nodes.ContainsKey(x)&&!lit.Contains(x)&&!Steps.Contains(x));
            if(id==null)break;Steps.Add(id);
        }
        var site=Vision.ById[start];
        Hint="Route point "+(Order.IndexOf(start)+1)+"   ·   "+(Bridges.Contains(start)?"Inferred link. Verify the attribute.":site.Stats.Split(new[]{"  •  "},StringSplitOptions.None)[0]);
        return new Pick{Id=start,Name=Describe(start),Why=Hint};
    }
}
}
