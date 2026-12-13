using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
namespace Ember {
public class Loot {
    public static string[] Names={"Campaign","Energy Shield","Mana Focus","Archmage"};
    public static int Mode(int stage){return stage<6?0:stage<8?1:stage-6;}
    public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"My Games","Path of Exile 2");
    public static string Base(int mode,bool tight=false){return tight?(mode==0?"Strict":"Very Strict"):mode==0?"Semi-Strict":"Strict";}
    public static string Style(Progress p){return p.TightLoot?"Tight":p.FocusLoot?"Focus":"Standard";}
    public static string Name(int mode,bool audio,bool focused=false,bool tight=false){return "Ember NS - "+Names[mode]+" - "+Base(mode,tight)+(tight?" - Tight":focused?" - Focus":"")+(audio?"":" - No Extra Sound")+".filter";}
    static string Read(string id){
        using(var reader=new StreamReader(typeof(Loot).Assembly.GetManifestResourceStream(id)))return reader.ReadToEnd();
    }
    public static string Original(int mode,bool tight=false){return Read(tight?(mode==0?"ns_strict":"ns_verystrict"):mode==0?"ns_semi":"ns_strict");}
    public const string Start="# BEGIN EMBER GUIDE CUSTOM RULES";
    public const string End="# END EMBER GUIDE CUSTOM RULES\n";
    public static string Make(int mode,bool audio,bool focused=false,bool tight=false){
        var original=Original(mode,tight);
        int anchor=original.LastIndexOf("# [[0900]] Endgame Flasks",StringComparison.Ordinal);
        if(anchor<10000||!original.Substring(0,anchor).Contains("# [[0800]] High Unidentified Mod Tier"))throw new InvalidDataException("NeverSink section missing");
        int insert=original.LastIndexOf("#====",anchor,StringComparison.Ordinal);
        var b=new StringBuilder();
        b.Append(Start+"\n# Ember Guide "+(tight?"6.2.1 Tight":"5.5")+" / Stormweaver / "+Names[mode]+"\n");
        b.Append("# Derived from NeverSink's PoE 2 filter 1.0.0 ("+Base(mode,tight)+"). Independent modification.\n");
        b.Append("# https://github.com/NeverSinkDev/NeverSink-Filter-for-PoE2/releases/tag/1.0.0\n");
        foreach(string row in Read("ns_license").Trim().Split('\n'))b.Append("# "+row.TrimEnd()+"\n");
        Action<string,string,string,bool> rule=(label,criteria,colour,marker)=>{
            string rarity=criteria.Contains("\nRarity Rare")?"Rare":criteria.Contains("\nRarity >= Magic")?"Magic Rare":"Normal Magic Rare";
            b.Append("\n# "+label+"\nShow\n\tRarity "+rarity+"\n\t"+criteria.Replace("\nRarity >= Magic","").Replace("\nRarity Rare","").Replace("\n","\n\t"));
            b.Append("\n\tSetBorderColor "+colour+"\n\tSetBackgroundColor 15 22 32 235\n");
            b.Append("\tSetFontSize "+(marker?43:38)+"\n");
            if(marker){
                b.Append("\tMinimapIcon 1 Orange Diamond\n\tPlayEffect Orange Temp\n");
                if(audio)b.Append("\tPlayAlertSound 1 110\n");
            }
        };
        const string orange="255 154 70",blue="120 193 255";
        int[] plans=mode==0?new[]{0}:mode==1?new[]{6,7}:mode==2?new[]{8}:new[]{9};
        var slots=plans.SelectMany(i=>Plan.All[i].inventory_slots).Where(s=>s.unique_name==null&&Evidence.Part(s)!="Flask"&&Evidence.Part(s)!="Charm").ToArray();
        Func<IEnumerable<Slot>,string> bases=items=>"BaseType == "+string.Join(" ",items.Select(s=>s.Title.Trim().Replace("Runeforged ","")).Distinct().Select(n=>"\""+n+"\""));
        string gate=mode==0?"AreaLevel <= 64\n":"AreaLevel >= 65\n";
        rule("Build weapon and offhand",gate+bases(slots.Where(x=>Evidence.Part(x)=="Weapon"||Evidence.Part(x)=="Offhand")),orange,true);
        rule("Guide examples",gate+bases(slots.Where(x=>Evidence.Part(x)!="Weapon"&&Evidence.Part(x)!="Offhand")),orange,false);
        string weapons=mode==0?"\"Staves\" \"Wands\"":mode==1?"\"Staves\"":mode==2?"\"Wands\" \"Foci\"":"\"Wands\" \"Sceptres\"";
        if(tight){
            // Exact bases above always win. Keep levelling bridges while gear is scarce.
            if(mode==0){
                rule("Levelling casters","AreaLevel <= 35\nClass == "+weapons+"\nRarity >= Magic",orange,false);
                rule("Campaign rare casters",gate+"Class == "+weapons+"\nRarity Rare",orange,false);
                rule("Early boots","Class == \"Boots\"\nAreaLevel <= 20",blue,false);
                rule("Campaign jewellery and boots",gate+"Class == \"Rings\" \"Amulets\" \"Belts\" \"Boots\"\nRarity Rare",blue,false);
                rule("Campaign energy shield",gate+"Class == \"Body Armours\" \"Helmets\" \"Gloves\"\nBaseEnergyShield > 0\nRarity Rare",blue,false);
            }
            TightRules(b,mode);
        }else{
            rule("Caster candidates",gate+"Class == "+weapons+(mode==0?"":"\nRarity >= Magic"),orange,false);
            if(mode==0)rule("Early boots","Class == \"Boots\"\nAreaLevel <= 35",blue,false);
            else rule("Energy shield candidates",gate+"Class == \"Helmets\" \"Body Armours\" \"Gloves\" \"Boots\"\nBaseEnergyShield > 0\nRarity Rare",blue,false);
            rule("Rare jewellery and boots",gate+"Class == \"Rings\" \"Amulets\" \"Belts\" \"Boots\"\nRarity Rare",blue,false);
            if(focused){
                b.Append("\n# Focus / nonsocketed off-build weapons with no quality\n");
                b.Append("Hide\n\tRarity Normal Magic\n\tClass == \"Bows\" \"Crossbows\" \"Quivers\" \"One Hand Maces\" \"Two Hand Maces\" \"Quarterstaves\" \"Spears\"\n\tSockets 0\n\tQuality 0\n\tAreaLevel >= "+(mode==0?"15\n\tAreaLevel <= 64":"65")+"\n");
                if(mode!=0)b.Append("\n# Focus / single low-tier supplies in maps\nHide\n\tClass == \"Stackable Currency\"\n\tBaseType == \"Scroll of Wisdom\" \"Orb of Transmutation\"\n\tAreaLevel >= 65\n\tStackSize 1\n");
            }
        }
        b.Append("\n"+End);
        return original.Insert(insert,b.ToString());
    }
    static void TightRules(StringBuilder b,int mode){
        b.Append("\n# Tight / ordinary drops after NeverSink priority and build exceptions\n");
        Action<string,string,int> hide=(rarity,classes,level)=>{
            b.Append("Hide\n\tRarity "+rarity+"\n\tClass == \""+classes.Replace("|","\" \"")+"\"\n\tSockets 0\n\tQuality 0\n");
            b.Append(mode==0?"\tAreaLevel >= "+level+"\n\tAreaLevel <= 64\n":"\tAreaLevel >= 65\n");
        };
        const string off="Bows|Crossbows|Quivers|One Hand Maces|Two Hand Maces|Quarterstaves|Spears|Daggers|One Hand Swords|Two Hand Swords";
        hide("Normal Magic",off,15);
        hide("Rare",off,36);
        hide("Normal Magic","Body Armours|Helmets|Boots|Gloves|Bucklers|Crest Shields|Targes|Tower Shields",21);
        hide("Normal Magic","Staves|Wands|Sceptres|Foci",36);
        b.Append("Hide\n\tClass == \"Stackable Currency\"\n\tBaseType == \"Scroll of Wisdom\"");
        b.Append(mode==0?"\n\tAreaLevel >= 36\n\tAreaLevel <= 64\n":
            " \"Orb of Transmutation\" \"Orb of Augmentation\"\n\tAreaLevel >= 65\n");
        b.Append("\tStackSize 1\n");
    }
    public static string Install(int mode,bool audio,bool focused=false,bool tight=false){
        Directory.CreateDirectory(Folder);
        string data=Make(mode,audio,focused,tight);
        string file=Path.Combine(Folder,Name(mode,audio,focused,tight));
        if(File.Exists(file))return File.ReadAllText(file)==data?"Already installed. Select it in PoE 2.":"Name in use. Your existing file was kept.";
        using(var writer=new StreamWriter(new FileStream(file,FileMode.CreateNew,FileAccess.Write),new UTF8Encoding(false)))writer.Write(data);
        return "Installed. Select this filter in PoE 2.";
    }
}
}
