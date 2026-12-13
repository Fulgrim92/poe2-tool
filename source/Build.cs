using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Ember {
public class Gem {
    public string id;
    public int[] level_interval;
    public Gem[] support_skills;
    public int Min {get{return level_interval==null?1:level_interval[0];}}
    public bool Asc {get{return id.Contains("GemAscendancy");}}
    string cachedId,cachedLabel;
    public string Label {
        get {
            if(cachedLabel!=null&&cachedId==id)return cachedLabel;
            cachedId=id;
            string key=Regex.Replace(id,@"^.*/(?:Skill|Support)Gem(?:Ascendancy)?","");
            string label;
            if(Names.TryGetValue(key,out label))return cachedLabel=label;
            return cachedLabel=Regex.Replace(key.Replace("Two"," II"),"(?<=[a-z])(?=[A-Z])"," ").Replace(" Of "," of ");
        }
    }
    static readonly Dictionary<string,string> Names=new Dictionary<string,string>{
        {"LivingBombPlayer","Living Bomb"},{"FastForward","Compressed Duration I"},{"FastForwardTwo","Compressed Duration II"},
        {"Inspiration","Efficiency I"},{"InspirationTwo","Efficiency II"},{"LightningInfusion","Lightning Attunement"},
        {"StripAway","Potent Exposure"},{"Overabundance","Overabundance I"},{"LivingLightning","Living Lightning I"},
        {"PersistenceTwo","Prolonged Duration II"},{"Ingenuity","Cooldown Recovery I"},{"IngenuityTwo","Cooldown Recovery II"},
        {"Expedite","Short Fuse I"},{"ExpediteTwo","Short Fuse II"},{"MagnifiedEffectTwo","Magnified Area II"},
        {"DissipateTwo","Harmonic Remnants II"},{"Interlude","Remnant Potency"},{"ArcaneTempoTwo","Rapid Casting II"},
        {"AtaluiBloodletting","Atalui’s Bloodletting"},{"ArbitersIgnition","Arbiter’s Ignition"},
        {"Clarity","Clarity I"},{"Cannibalism","Cannibalism I"}
    };
    public string Links(int level) {
        return string.Join("  ·  ",(support_skills??new Gem[0]).Select(s=>s.Label+(s.Min>level?" (Lv "+s.Min+")":"")));
    }
}
public class Node {public string id; public int weapon_set;}
public class Slot {
    public string inventory_id, additional_text, unique_name;
    public int[] level_interval;
    public string Title {get{return unique_name??additional_text.Split('\n')[0];}}
    public string Detail {get{return unique_name!=null?"Unique target":string.Join("  ·  ",additional_text.Split('\n').Skip(1).Select(s=>Regex.Replace(s,@"^\d+\. ","")));}}
}
public class Plan {
    public Gem[] skills;
    public Node[] passives;
    public Slot[] inventory_slots;
    public string link,author,name,ascendancy;
    public IEnumerable<string> Ids {get{return passives.Select(n=>n.id).Distinct();}}
    public static string[] Stages={"Act 1","Act 2","Act 3","Act 4","Act 5","Act 6","Early maps","ES maps","Mana • no Archmage","Mana • Archmage"};
    public static string[] Titles={"Act 1","Act 2","Act 3","Act 4","Act 5","Act 6","Early maps","ES maps","Mana no Archmage","Mana Archmage"};
    public static string[] Notes={
        "Open with Spark and Flame Wall. Add Living Bomb at 6 and Raging Spirits at 10.",
        "Switch from Spark to Ember Fusillade at 14. Alternate cold, lightning and fire skills for Rising Tempest.",
        "Link Elemental Weakness to Blasphemy. Add Firestorm at 41 when you have the gem.",
        "Keep the Act 3 links. The new targets this act are on the passive tree.",
        "Bring Raging Spirits back. Orb of Storms swaps Lightning Attunement for Overabundance I.",
        "Put Lightning Attunement back on Orb of Storms. Check the three new fire nodes.",
        "Swap Raging Spirits for Convalescence and add Controlled Destruction to Elemental Storm.",
        "Prepare energy shield gear before switching. Check both weapon sets in the planner.",
        "Use the focus setup here. Check your mana and resists before leaving the energy shield tree.",
        "Switch to the sceptre setup with Archmage and Blink. Check Spirit and sustain before committing."
    };
    public static Plan[] All=new Plan[10];
    public static string[] Data=new string[10];
    public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"My Games","Path of Exile 2","BuildPlanner");
    public static string Title(int i){return "Ember "+(i+1).ToString("00")+" - "+Titles[i];}
    public static string FileAt(int i){return Path.Combine(Folder,Title(i)+".build");}
    public static void Load(){
        var js=new JavaScriptSerializer();
        for(int i=0;i<10;i++){
            using(var sr=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("p"+(i+1)))){
                string raw=sr.ReadToEnd();
                var plan=All[i]=js.Deserialize<Plan>(raw);
                Data[i]=raw.Replace(js.Serialize(plan.name),js.Serialize(Title(i)));
                if(!Data[i].Contains(js.Serialize(Title(i))))throw new InvalidDataException("Invalid plan name");
            }
        }
    }
    public static bool Installed(int i){try{var f=FileAt(i);return File.Exists(f)&&new FileInfo(f).Length<100000&&File.ReadAllText(f)==Data[i];}catch{return false;}}
    public static int Install(){
        Directory.CreateDirectory(Folder);
        for(int i=0;i<10;i++){
            if(File.Exists(FileAt(i)))continue;
            using(var w=new StreamWriter(new FileStream(FileAt(i),FileMode.CreateNew,FileAccess.Write),new UTF8Encoding(false)))w.Write(Data[i]);
        }
        return Enumerable.Range(0,10).Count(Installed);
    }
    public static string Family(string id){
        if(id.StartsWith("Ascendancy"))return "Stormweaver";
        if(id.StartsWith("witch_sorceress"))return "Class notable";
        if(id.StartsWith("sorcerer_start"))return "Sorceress start";
        if(id.StartsWith("attributes")||id.StartsWith("intelligence"))return "Attribute path";
        string a=Regex.Replace(id.Replace("passive_keystone_","").Replace("exploiting_elemental_ailments","ailment effects"),@"[\d_]+$","").Replace("_"," ");
        return char.ToUpper(a[0])+a.Substring(1);
    }
}
public partial class Progress {
    public int Stage=0, Level=1;
    public bool Auto=true;
    public string MultiTool="";
    public Dictionary<string,Route> Imports=new Dictionary<string,Route>();
    public string Log="";
    public long LogPosition=-1;
    public double X=-99999,Y=50;
    public List<string> Done=new List<string>();
    public string Key(Gem g){return g.id+"|"+g.Links(100);}
    public bool Consume(string line){
        int l=Level,s=Stage;
        Match m=Regex.Match(line,@"\[(?:INFO|DEBUG) Client \d+\] [^()\r\n]{1,80} \((?:Sorceress|Stormweaver)\) is now level (\d{1,3})\s*$");
        int v;
        if(m.Success&&int.TryParse(m.Groups[1].Value,out v)&&v>0&&v<=100){
            if(v==2&&Level>3&&NewStart){Stage=0;Done.Clear();RestartRun();}
            NewStart=false;Level=v;
        }
        if(line.Contains("] Generating level 1 area \"G1_1\""))NewStart=true;
        var zone=Regex.Match(line,@"\[DEBUG Client \d+\] Generating level \d+ area ""G([1-6])_");
        if(zone.Success&&Stage<6)Stage=Math.Max(Stage,int.Parse(zone.Groups[1].Value)-1);
        if(Stage<6&&Regex.IsMatch(line,@"\[DEBUG Client \d+\] Generating level (?:6[5-9]|[7-9]\d) area ""(?:Map[A-Za-z0-9_]+|G_Endgame_Town)"""))Stage=6;
        return Track(line)||l!=Level||s!=Stage;
    }
    bool NewStart;
}
public class LogReader {
    public long Position=-1;
    string pending="";
    public static string Locate(){
        foreach(var drive in DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed))
            foreach(string prefix in new[]{"SteamLibrary\\steamapps\\common","Steam\\steamapps\\common","Program Files (x86)\\Steam\\steamapps\\common","Program Files (x86)\\Grinding Gear Games","Program Files\\Grinding Gear Games","Games"}){
                string p=Path.Combine(drive.Name,prefix,"Path of Exile 2","logs","Client.txt");
                if(File.Exists(p))return p;
            }
        return "";
    }
    public bool Read(Progress p,bool seed){
        if(!p.Auto||!File.Exists(p.Log))return false;
        using(var f=new FileStream(p.Log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
            long end=f.Length;
            if(Position<0&&!seed){Position=end;return false;}
            if(Position>end||Position<0){Position=0;pending="";}
            if(Position==end)return false;
            if(end-Position>1048576){Position=end-1048576;pending="";}
            f.Position=Position;
            using(var r=new StreamReader(f)){
                string[] lines=(pending+r.ReadToEnd()).Split('\n');
                Position=f.Position;
                pending=lines.Last().Length>4096?"":lines.Last();
                int start=0;
                if(seed){
                    start=Array.FindLastIndex(lines,x=>x.Contains("Generating level 1 area \"G1_1\""));
                    if(start<0){
                        int zone=Array.FindLastIndex(lines,x=>x.Contains("] Generating level ")&&Regex.IsMatch(x,"area \"(?:G[1-6]_|Map[A-Z]|G_Endgame_Town)"));
                        int lev=Array.FindLastIndex(lines,x=>x.Contains(") is now level ")&&(x.Contains("(Sorceress)")||x.Contains("(Stormweaver)")));
                        if(lev>=0)p.Consume(lines[lev]);
                        start=zone>=0?zone:lines.Length;
                    }
                }
                bool changed=false;
                for(int i=start;i<lines.Length-1;i++){
                    if(lines[i].Contains("] Generating level ")||lines[i].Contains(") is now level ")||lines[i].Contains("] : You have received "))changed|=p.Consume(lines[i]);
                }
                return changed;
            }
        }
    }
}
}
