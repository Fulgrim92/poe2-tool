using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace Ember {
public class Verdict {
    public string Item,Slot,Text;
    public string Block,Requirements;
    public string[] Mods=new string[0];
    public int Score,Required;
    public List<string> Hits=new List<string>();
    public bool Valid {get{return Slot!=null;}}
    public void Add(string what,int pts){if(pts>0){Hits.Add(what);Score+=pts;}}
    public static string Search(int stage,int level,int kind){
        return Overlay.VendorPatterns(stage,level)[kind];
    }
    public static string Advice(int s,int level){
        if(s==0||level<14)return "Prioritise all-spell levels and spell damage for Spark. Fire-only mods can wait. Look for 10% movement speed on boots.";
        if(s<6)return "Look for +spell or +fire spell levels, then spell damage and cast speed. On armour, fill missing resists and life. Keep fast boots.";
        if(s<8)return "Check staff spell levels and cast speed. Build energy shield and keep resistances covered before changing trees.";
        return "Look for a fire spell wand plus "+(s==8?"a spell focus":"a Spirit sceptre")+". Prioritise maximum mana, cast speed and resists.";
    }
    public static Verdict Check(string raw,int stage,int level){
        var v=new Verdict{Text="Copy an English item in PoE 2 with Ctrl+C, then check it here."};
        if(string.IsNullOrWhiteSpace(raw)||raw.Length>24000)return v;
        string text=raw.Replace("\r","").Trim();
        var header=Regex.Match(text,@"(?im)^(?:Item Class: ([^\n]+)\n)?Rarity: (Normal|Magic|Rare|Unique)\n([^\n]{1,120})");
        if(!header.Success||!text.Contains("--------"))return v;
        string cls=header.Groups[1].Value.Trim().ToLowerInvariant();
        string title=header.Groups[3].Value.Trim();
        if(cls=="")cls=string.Join(" ",text.Split(new[]{"--------"},StringSplitOptions.None)[0].Split('\n').Skip(1)).ToLowerInvariant();
        string slot=null;
        foreach(var pair in new[]{"Staff:staves|staff|staffs","Wand:wands?","Focus:foci|focus|focuses","Sceptre:sceptres?","Boots:boots?|sandals|leggings|greaves","Gloves:gloves?|cuffs|gauntlets","Helm:helmets?|crowns?|tiaras?|helms?|hoods?","Body:body armou?rs?|robes?|mantles?","Ring:rings?","Belt:belts?","Amulet:amulets?"}){
            string[] a=pair.Split(':');
            if(Regex.IsMatch(cls,@"\b("+a[1]+@")\b")){slot=a[0];break;}
        }
        if(slot==null){v.Text="Outside this gear check. Use a caster weapon, focus, armour or jewellery.";return v;}
        v.Item=title;v.Slot=slot;
        string t=text.ToLowerInvariant();
        v.Mods=text.Split('\n').Select(x=>x.Trim()).Where(x=>Regex.IsMatch(x,@"(?i)^(?:gain )?\+?\d")).ToArray();
        v.Requirements=string.Join("  /  ",text.Split('\n').Where(x=>Regex.IsMatch(x,@"(?i)^(requires?\s+|level[: ]+\d|(?:str|dex|int):\s*\d)")).Take(4));
        Match req=Regex.Match(t,@"(?m)^\s*(?:requires )?level[: ]+\s*(\d{1,3})\b");
        if(req.Success)v.Required=int.Parse(req.Groups[1].Value);
        bool fire=stage>=1&&level>=14;
        bool caster=slot=="Staff"||slot=="Wand"||slot=="Focus"||slot=="Sceptre";
        bool mana=stage>=8;
        string want=stage<8?"Staff":"Wand";
        if(slot==want)v.Add("Target weapon",5);
        if(stage==8&&slot=="Focus"||stage==9&&slot=="Sceptre")v.Add("Target off-hand",5);
        foreach(var line in t.Split('\n')){
            if(line.Contains("minion")||line.Contains("attack damage")||line.Contains("allies")||line.Contains("while ")||line.Contains("if you")||line.Contains("socketed")||line.Contains("reduced")||line.Contains("per ")||line.Contains("to attacks"))continue;
            var m=Regex.Match(line,@"^\s*\+?(\d{1,5})(%?) ");
            if(!m.Success)continue;
            int n=int.Parse(m.Groups[1].Value);string amount=n+m.Groups[2].Value;
            if(Regex.IsMatch(line,@"to levels? of (?:all )?spell skills"))v.Add("+"+n+" all spells",Math.Min(n,5)*24);
            else if(!fire&&Regex.IsMatch(line,@"to levels? of (?:all )?lightning (?:spell )?skills"))v.Add("+"+n+" lightning skills",Math.Min(n,5)*18);
            else if(fire&&Regex.IsMatch(line,@"to levels? of (?:all )?fire (?:spell )?skills"))v.Add("+"+n+" fire skills",Math.Min(n,5)*22);
            else if(line.Contains("increased spell damage"))v.Add(amount+" spell damage",Math.Min(45,n*3/5));
            else if(line.Contains("increased cast speed"))v.Add(amount+" cast speed",Math.Min(35,n*2));
            else if(fire&&line.Contains("increased fire damage"))v.Add(amount+" fire damage",Math.Min(25,n/2));
            else if(!fire&&line.Contains("increased lightning damage"))v.Add(amount+" lightning damage",Math.Min(25,n/2));
            else if(line.Contains("increased elemental damage")&&!line.Contains("attack"))v.Add(amount+" elemental damage",Math.Min(25,n/2));
            else if(slot=="Boots"&&line.Contains("increased movement speed"))v.Add(amount+" movement",Math.Min(65,n*4));
            else if(line.Contains("to maximum life"))v.Add("+"+amount+" life",Math.Min(35,n/2));
            else if(Regex.IsMatch(line,@"to (?:all )?(?:fire|cold|lightning|chaos|elemental)(?: and (?:fire|cold|lightning|chaos))? resistances?")){
                int mult=line.Contains("all elemental")?3:line.Contains(" and ")?2:1;
                v.Add("+"+amount+" "+line.Split(new[]{" to "},StringSplitOptions.None).Last().Split('(')[0].Trim(),Math.Min(50,n*mult));
            }else if(line.Contains("maximum mana"))v.Add("+"+amount+" mana",Math.Min(44,n*(amount.Contains("%")?5:1)/(mana?2:6)));
            else if(line.Contains("mana regeneration rate"))v.Add(amount+" mana regen",Math.Min(24,n/(mana?2:5)));
            else if(line.Contains("energy shield")&&stage>=6)v.Add(amount+" energy shield",Math.Min(25,n/3));
            else if(line.Contains("spirit")&&stage==9)v.Add(amount+" Spirit",Math.Min(35,n));
        }
        foreach(Match m in Regex.Matches(t,@"(?m)^gain (\d{1,3})% of damage as extra (fire|cold|lightning) damage\b"))
            v.Add(m.Groups[1].Value+"% extra "+m.Groups[2].Value,Math.Min(32,int.Parse(m.Groups[1].Value)));
        if(stage>=8&&Plan.All[stage].inventory_slots.Any(a=>a.unique_name==title))v.Add("Named build target",70);
        v.Text=v.Required>level?"Wait for level "+v.Required:t.Contains("\nunidentified")?"Identify first":v.Score>=(caster?48:32)?"Consider buying":v.Score>=(caster?22:14)?"Compare rolls":"Low priority";
        if(v.Required>level||t.Contains("\nunidentified"))v.Block=v.Text;
        return v;
    }
}
}
