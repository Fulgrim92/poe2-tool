using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
namespace Ember {
public class Stop {
    public static string Match(int stage,IEnumerable<ReadLine> lines){
        if(stage<0||stage>=Route.Length)return null;
        var names=new HashSet<string>(lines.Where(l=>l.Mid>.64&&l.Y<.29).Select(l=>l.Clean));
        var found=Route[stage].Where(x=>names.Contains(new ReadLine{Text=x.Area}.Clean)).ToArray();
        return found.Length==1?found[0].Code:null;
    }
    public string Code,Area,Task;
    public Stop(string code,string area,string task){Code=code;Area=area;Task=task;}
    public static readonly Stop[][] Route={
        new[]{
            new Stop("G1_2","Clearfell","Beira • use the cold resistance reward"),
            new Stop("G1_11","Hunting Grounds","Crowbell • 2 passive points"),
            new Stop("G1_12","Freythorn","King in the Mists • use the skull for 30 Spirit"),
            new Stop("G1_13_1","Ogham Farmlands","Return Una's lute • 2 passive points"),
            new Stop("G1_13_2","Ogham Village","Find Renly's tools for the Salvage Bench"),
            new Stop("G1_15","Ogham Manor","Candlemass • consume the life reward")},
        new[]{
            new Stop("G2_2","Traitor's Passage","Balbala • take the trial token to Sekhemas"),
            new Stop("G2_4_1","Keth","Kabala • 2 passive points"),
            new Stop("G2_6","Valley of the Titans","Place both relics at the altar"),
            new Stop("G2_8","Deshar","Return the letter to Shambrin • 2 passive points"),
            new Stop("G2_9_2","Spires of Deshar","Find the shrine for lightning resistance")},
        new[]{
            new Stop("G3_3","Jungle Ruins","Silverfist • 2 passive points"),
            new Stop("G3_4","The Venom Crypts","Servi's choice • consider mana regeneration"),
            new Stop("G3_7","The Azak Bog","Ignagduk • use the skull for 30 Spirit"),
            new Stop("G3_5","Chimeral Wetlands","Find the Trial of Chaos token"),
            new Stop("G3_6_1","Jiquani's Machinarium","Blackjaw • use the fire resistance reward"),
            new Stop("G3_9","The Molten Vault","Defeat Mektul for reforging"),
            new Stop("G3_16","Aggorat","Sacrifice the heart • 2 passive points")},
        new[]{
            new Stop("G4_1_1","Isle of Kin","Blind Beast • 2 passive points"),
            new Stop("G4_4_1","Eye of Hinekora","Find the mana shrine and review Tribal Medicine"),
            new Stop("G4_4_2","Halls of the Dead","Check all three shrines for missing stats"),
            new Stop("G4_4_3","Trial of the Ancestors","Hinekora's blessing • 2 passive points"),
            new Stop("G4_5_1","Abandoned Prison","Choose flask recovery at the shrine")},
        new[]{
            new Stop("A5a","The Cisterns","Repair the water supply and check the vial"),
            new Stop("A5b","The Grand Arena","Check Thrax's quest for a passive book"),
            new Stop("A5c","Blighted Crypt","Check the blight encounter for a Spirit reward")},
        new[]{
            new Stop("A6a","Oriana's Dream","Check Oriana's quest for a passive book"),
            new Stop("A6b","Nexus of Nightmare","Defeat the Beast and check for the final book")}
    };
    public static readonly Dictionary<string,string> Other=new Dictionary<string,string>{
        {"G1_1","The Riverbank"},{"G1_3","Mud Burrow"},{"G1_4","The Grelwood"},{"G1_5","The Red Vale"},
        {"G1_6","The Grim Tangle"},{"G1_7","Cemetery of the Eternals"},{"G1_8","Mausoleum of the Praetor"},
        {"G1_9","Tomb of the Consort"},{"G1_14","The Manor Ramparts"}
    };
}
public partial class Progress {
    public string Zone="",LastField="";
    public int AreaLevel;
    public List<string> Cleared=new List<string>(),Visited=new List<string>();
    public string[] Notes=new string[10];
    public long[] Started=new long[7];
    public Dictionary<string,string> KnownAreas=new Dictionary<string,string>();
    public bool Track(string line){
        var m=Regex.Match(line,@"\[DEBUG Client \d+\] Generating level (\d{1,3}) area ""([a-zA-Z0-9_]+)""");
        if(m.Success){
            AreaLevel=int.Parse(m.Groups[1].Value);Zone=m.Groups[2].Value;
            if(Regex.IsMatch(Zone,@"^G[1-6]_")&&!Town){
                LastField=Zone;
                if(!Visited.Contains(Zone))Visited.Add(Zone);
            }
            int act=Zone.Length>2&&Regex.IsMatch(Zone,@"^G[1-6]_")?Zone[1]-'1':Zone.StartsWith("Map")&&AreaLevel>=65?6:-1;
            DateTime stamp;
            if(act>=0&&Started[act]==0&&DateTime.TryParseExact(line.Substring(0,19),"yyyy/MM/dd HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out stamp))
                Started[act]=stamp.Ticks;
            return true;
        }
        if(Regex.IsMatch(line,@"\[INFO Client \d+\] : You have received 2 Passive Skill Points\.\s*$")){
            var checkpoint=Stop.Route.SelectMany(a=>a).FirstOrDefault(x=>x.Code==Zone&&x.Task.Contains("2 passive points"));
            if(checkpoint!=null&&!Cleared.Contains(Zone)){Cleared.Add(Zone);return true;}
        }
        return false;
    }
    void RestartRun(){BonusOverride=-1;RoutesChecked.Clear();SupportsChecked.Clear();AuraEnabled=false;Cleared.Clear();Visited.Clear();long first=Started[0];Started=new long[7];Started[0]=first;LastField="";}
    public bool Town {get{return Zone.ToLowerInvariant().Contains("town")||Zone.StartsWith("Hideout");}}
    public string ZoneId {get{return KnownAreas.ContainsKey(Zone)?KnownAreas[Zone]:Zone;}}
    public string AreaName(){
        if(Town)return "Town / hideout";
        var route=Stop.Route.SelectMany(a=>a).FirstOrDefault(x=>x.Code==ZoneId);
        return route!=null?route.Area:Stop.Other.ContainsKey(Zone)?Stop.Other[Zone]:Zone==""?"Waiting for zone":Zone;
    }
    public string Tip(){
        if(Stage>=6)return Coach.Names[Stage]+"   /   "+Coach.Primary(Stage,Level).Label;
        var list=Stop.Route[Stage];
        var current=list.FirstOrDefault(x=>x.Code==ZoneId&&!Cleared.Contains(x.Code));
        if(current!=null)return current.Area+"   /   "+current.Task;
        var next=list.FirstOrDefault(x=>!Visited.Contains(x.Code)&&!Cleared.Contains(x.Code))??list.FirstOrDefault(x=>!Cleared.Contains(x.Code));
        return next==null?"Checkpoints complete   •   "+Coach.Next(Stage,Level):"Check "+next.Area+"   /   "+next.Task;
    }
    public string Split(int i){
        if(i>=6||Started[i]==0||Started[i+1]<=Started[i])return "—";
        var elapsed=new TimeSpan(Started[i+1]-Started[i]);
        return ((int)elapsed.TotalHours).ToString("00")+elapsed.ToString(@"\:mm\:ss");
    }
}
}
