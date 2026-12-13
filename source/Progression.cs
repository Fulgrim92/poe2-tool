using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Win32;

namespace Ember {
public partial class Progress {
    public Dictionary<string,List<string>> RoutesChecked=new Dictionary<string,List<string>>();
    public List<string> SupportsChecked=new List<string>();
    public Dictionary<string,string> Helpers=new Dictionary<string,string>();
    public string PairKey(Gem g,Gem a){return g.id+"|"+a.id;}
}
public static class Steps {
    public static IEnumerable<string> MainRoute(int stage){
        return Plan.All[stage].passives.Where(n=>n.weapon_set==0&&!n.id.StartsWith("Ascendancy")&&Vision.ById[n.id].Rank!=3).Select(n=>n.id).Distinct();
    }
    public static Pick Next(int stage,List<string> done){
        if(stage>=6)return null;
        var f=new Frame();
        var taken=new HashSet<string>(done);
        if(stage>0)taken.UnionWith(MainRoute(stage-1));
        foreach(string id in MainRoute(stage))f.Nodes.Add(id,new Spot{Gold=taken.Contains(id)});
        return Priority.Passive(f,stage);
    }
    public static string Kind(Gem g){
        if(g.Asc||g.Label=="Lightning Bolt"||g.Label=="Remnants of Kalguur")return "Other";
        if(new[]{"Raging Spirits","Blasphemy","Convalescence","Archmage","Mana Remnants","Blink"}.Contains(g.Label))return "Spirit";
        return "Skill";
    }
    public static bool Checked(Progress progress,Gem parent,Gem support){
        return progress.Done.Contains(progress.Key(parent))||progress.SupportsChecked.Contains(progress.PairKey(parent,support));
    }
}
public partial class Overlay {
    string cutType="Skill";
    void RouteChecklist(StackPanel col){
        if(ascView||preview>=6||p.Imports.ContainsKey(preview.ToString())||p.Imports.ContainsKey((preview-1).ToString())){
            Add(col,Txt("Review the plan in game. Ascendancy, weapon sets, respecs and custom trees need separate checks.",12,Dim,false,7));return;
        }
        string key=preview.ToString();
        List<string> history;
        bool active=p.RoutesChecked.TryGetValue(key,out history);
        if(!active)history=new List<string>();
        var next=Steps.Next(preview,history);
        Label(col,followPreview?"NEXT CONNECTED POINT":"ROUTE EXAMPLE",0);
        if(!active&&preview>0){
            Add(col,Txt("This route assumes the prior act’s main passives are complete. Leave it off if your tree differs.",12.5,Dim,false,6));
            if(followPreview)ActionRow(col,"I have the prior act’s main route",()=>{p.RoutesChecked[key]=new List<string>();Save();RenderPlanner();},Gold,Ink);
            if(followPreview)return;
        }
        if(next!=null){
            var site=Vision.ById[next.Id];
            map.Step=site;
            var describe=next.Why+(site.Id.StartsWith("attributes")?"  ·  Check required attributes.":"");
            CardLink(col,next.Name+"   ↗",describe,"Passive-"+site.Id,Gold,()=>map.FocusOn(site));
            if(followPreview)ActionRow(col,"Allocated in game   /   Mark one",()=>{
                if(!followPreview||preview!=stage)return;
                history.Add(site.Id);p.RoutesChecked[key]=history;Save();RenderPlanner();UpdateLayout();if(map.Step!=null)map.FocusOn(map.Step);
            },Mint,Ink);
        }else Add(col,Txt("No further verified connection. Review remaining nodes, jewels and ascendancy in game.",13,Gold,true,6));
        Add(col,Txt(history.Count+" marked here. Check points in game. Gold dot marks the suggested step. Star marks the stage target.",12,Dim,false,6));
        if(followPreview&&active)ActionRow(col,history.Count>0?"Undo last point":"Reset starting assumption",()=>{
            if(history.Count>0)history.RemoveAt(history.Count-1);else p.RoutesChecked.Remove(key);
            Save();RenderPlanner();
        });
    }
    void Cutting(StackPanel col){
        Label(col,"WHICH UNCUT GEM DO YOU HAVE?",9);
        var bar=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
        foreach(string type in new[]{"Skill","Support","Spirit"}){
            var b=Btn(type,()=>{cutType=type;RefreshBook();},0,type==cutType?Mint:Soft,type==cutType?Ink:White);
            b.Margin=new Thickness(0,6,5,0);Add(bar,b);
        }
        Add(col,bar);
        var state=followPreview?p:new Progress();
        var parents=guidePlan.skills.Where(g=>!g.Asc&&g.Min<=guideLevel&&!state.Done.Contains(state.Key(g))).OrderByDescending(g=>g==Coach.Primary(preview,guideLevel)).ThenByDescending(g=>g.Min==guideLevel||g.Label=="Firestorm").ToArray();
        if(cutType=="Support"){
            var links=parents.SelectMany(g=>(g.support_skills??new Gem[0]).Where(a=>a.id.Contains("SupportGem")&&a.Min<=guideLevel&&!Steps.Checked(state,g,a)).Select(a=>new{parent=g,child=a})).ToArray();
            foreach(var pair in links.Take(3)){
                var g=pair.parent;var a=pair.child;
                string hint=Priority.SupportHint(preview,g,a);
                bool move=hint.StartsWith("Move");
                var block=new DockPanel();
                if(followPreview)Docked(block,Btn("Linked",()=>{p.SupportsChecked.Add(p.PairKey(g,a));Save();RefreshBook();},64,Soft,Mint),Dock.Right);
                Add(block,Leader(Icon(a.Label,29,null,a.id.Split('/').Last()),a.Label,move?hint:"Check "+g.Label+" first. Cut only if missing.",pair==links[0]?Gold:White,13));
                Add(col,Tile(block,null,8,5));
            }
            if(links.Length==0)Add(col,Txt("Save this gem. No unchecked eligible support in the plan.",13,Mint,true,7));
            if(followPreview&&p.SupportsChecked.Count>0)ActionRow(col,"Undo last support check",()=>{p.SupportsChecked.RemoveAt(p.SupportsChecked.Count-1);Save();RefreshBook();});
            Add(col,Txt("Check the parent, support tier, available socket and duplicate limits before cutting.",12,Dim,false,5));
        }else{
            Gem g=parents.FirstOrDefault(x=>Steps.Kind(x)==cutType);
            string hint=preview==1&&guideLevel<14&&cutType=="Skill"?"Keep Spark. Save for Ember Fusillade at 14.":g==null?"Save this gem. No unchecked choice at this level.":g.Label=="Blasphemy"?"Check Blasphemy. Place Elemental Weakness inside if Spirit allows. Otherwise keep casting the curse.":"Check "+g.Label+" first. "+(cutType=="Spirit"?"Verify free Spirit. ":"")+"Cut if missing and available. Otherwise keep the gem.";
            Add(col,Tile(Txt(hint,13,Gold,true)));
        }
    }
    void OpenHelper(string title){
        string path;
        if(!p.Helpers.TryGetValue(title,out path)||!File.Exists(path)){
            var pick=new OpenFileDialog{Title="Choose installed "+title+" application",Filter="Installed application|*.exe"};
            if(pick.ShowDialog()!=true)return;
            path=pick.FileName;
        }
        try{
            if(!Path.IsPathRooted(path)||Path.GetExtension(path).ToLowerInvariant()!=".exe"||path.StartsWith(@"\\")||!File.Exists(path))throw new InvalidDataException();
            if(MessageBox.Show("Open "+title+"?\n"+path,"External application",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK)return;
            Process.Start(new ProcessStartInfo(path){WorkingDirectory=Path.GetDirectoryName(path),UseShellExecute=false});
            p.Helpers[title]=path;Save();report=title+" opened.";
        }catch{p.Helpers.Remove(title);report="Could not open "+title+". Select the installed application.";}
        RefreshBook();
    }
    void Helpers(StackPanel col){
        Label(col,"INSTALLED TOOLS");
        foreach(string title in new[]{"Path of Building 2","Exiled Exchange 2","X-Mouse Button Control"}){
            ActionRow(col,(p.Helpers.ContainsKey(title)?"Open ":"Choose ")+title,()=>OpenHelper(title));
        }
        ActionRow(col,"MultiTool   /   Passive plans",()=>{restoreLock=false;returnToBar=false;TogglePlanner();Go(6);});
        if(p.Helpers.Count>0)ActionRow(col,"Forget external tool paths",()=>{p.Helpers.Clear();Save();RefreshBook();});
        Add(col,Txt("Select trusted installed applications. Each runs separately with its own settings. The guide sends no keystrokes or item data.",12,Dim,false,8));
    }
}
}
