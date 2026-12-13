using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using System.Diagnostics;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using D=System.Drawing;

namespace Ember {
public class ReadLine {
    public bool Red;
    public string Text;
    public double X,Y,W,H;
    public double Mid {get{return X+W/2;}}
    public string Clean {get{return Regex.Replace(Text.ToLowerInvariant(),@"[^a-z0-9]+"," ").Trim();}}
}
public partial class Menu {
    public Pick Choice;
    public Offer Top;
    public bool IsTop;
    public string Compare;
    public string Kind;
    public int MatchStage=-1;
    public static int MappingStage(IEnumerable<string> names){
        var known=new HashSet<string>(names);
        if(!known.Contains("ember fusillade")||!known.Contains("explosive transmutation"))return -1;
        if(known.Contains("archmage")&&known.Contains("blink"))return 9;
        if(known.Contains("mana remnants")&&known.Contains("elemental weakness"))return 8;
        if(known.Contains("convalescence")&&known.Contains("orb of storms"))return 7;
        return -1;
    }
    public List<ReadLine> Rows=new List<ReadLine>();
    public List<Gem> Gems=new List<Gem>();
    public List<string> Supports=new List<string>();
    public Verdict Item;
    public string Price,Hint;
    public bool Buying,ShopSearch;
    public List<ReadLine> StatRows=new List<ReadLine>();
    public static bool MatchName(string line,string label){
        string key=Regex.Replace(label.ToLowerInvariant(),@"[^a-z0-9]+"," ").Trim();
        if((" "+line+" ").Contains(" "+key+" "))return true;
        if(Regex.IsMatch(key,@" i{1,3}$"))return false;
        if(key.Length<8)return false;
        return line.Replace(" ","").Replace('1','l').Contains(key.Replace(" ","").Replace('1','l'));
    }
    static bool IsVendor(ReadLine l){
        return l.Y<.32&&l.X<.68&&Regex.IsMatch(l.Clean,@"^(?:buy (?:or |and )?se[l1i]{2}(?: items)?|buyback|buy back|purchase items|vendor|merchant|gamble|shop|buy items|disenchant items)$");
    }
    static bool SkillHeader(ReadLine l){
        return l.Y<.31&&Regex.IsMatch(l.Clean,@"^(?:sk[i1l][l1i]{2}s|skill gems|skill panel|gem ?cu[til1]{3}ng|cut gems|support gems|spirit gems|manage skills|engrave a gem|engrave a skill gem)$");
    }
    public static Menu Classify(List<ReadLine> lines,int stage,int level,bool getSkills,bool getShop){
        var plan=Plan.All[stage];var m=new Menu();
        var vendor=lines.FirstOrDefault(IsVendor);
        var price=lines.FirstOrDefault(l=>Regex.IsMatch(l.Clean,@"^(?:buy price|purchase cost|cost|price|cost to buy)\b.*\d")&&l.Mid<.77);
        bool inventory=lines.Any(l=>l.Y<.30&&l.Clean=="inventory");
        if(getShop&&(vendor!=null||price!=null&&inventory&&lines.Any(l=>l.Clean.Contains("gold")||l.Clean.Contains("buy")))){
            m.Kind="Vendor";
            m.Buying=vendor==null||!Regex.IsMatch(vendor.Clean,"disenchant|gamble|buyback|buy back");
            m.Hint=Verdict.Advice(stage,level);
            m.Wallet=Balance(lines);
            m.ShopSearch=m.Buying&&vendor!=null&&vendor.X<.48&&
                Regex.IsMatch(vendor.Clean,@"^(buy |purchase items|vendor|merchant|shop)")&&
                (inventory||price!=null||m.Wallet.HasValue||lines.Any(l=>l.Clean=="buyback"||l.Clean=="buy back"))&&
                !lines.Any(l=>l.Y<.32&&Regex.IsMatch(l.Clean,@"^(stash|disenchant items|gamble|currency exchange|trade market)$"));
            if(m.Buying)ReadItem(m,lines,price,stage,level);
            else m.Hint="Open the vendor’s purchase tab to check equipment.";
            return m;
        }
        if(getShop&&inventory&&price==null&&lines.Any(Requirement)){
            m.Kind="Inventory";m.Hint="Hover an item to compare its affixes.";
            ReadItem(m,lines,null,stage,level);
            if(m.Item!=null&&!string.IsNullOrEmpty(m.Item.Requirements))return m;
            m=new Menu();
        }
        if(!getSkills)return null;
        var header=lines.FirstOrDefault(SkillHeader);
        var gemcut=header!=null&&Regex.IsMatch(header.Clean,"gem ?cu|cut|engrave|support gems|spirit gems");
        foreach(var g in plan.skills){
            var row=lines.FirstOrDefault(l=>l.Clean.Length<=55&&MatchName(l.Clean,g.Label)&&
                !Regex.IsMatch(l.Clean,@"\b(grants|increased|requires|to level|trigger|damage with)\b"));
            if(row!=null){m.Rows.Add(row);m.Gems.Add(g);}
        }
        foreach(string name in plan.skills.SelectMany(g=>g.support_skills??new Gem[0]).Select(g=>g.Label).Distinct()){
            var row=lines.FirstOrDefault(l=>l.Clean.Length<47&&MatchName(l.Clean,name));
            if(row!=null&&!m.Rows.Contains(row)){m.Supports.Add(name);m.Rows.Add(row);}
        }
        bool indicator=lines.Any(l=>Regex.IsMatch(l.Clean,@"\b(dps|support sockets|weapon set|uncut|skill details|spirit reservation|manage supports|show all gems)\b"));
        if(header==null&&!(m.Gems.Count>=2&&indicator||m.Gems.Count>=3||m.Supports.Count>=3&&indicator))return null;
        if(header!=null&&header.Clean.StartsWith("sk")&&m.Rows.Count==0&&!indicator)return null;
        m.Kind=gemcut||m.Supports.Count>=3&&m.Gems.Count==0?"Gemcutting":"Skills";
        if(m.Kind=="Skills"&&stage>=6&&header!=null&&header.Clean.StartsWith("sk"))
            m.MatchStage=MappingStage(lines.Select(l=>l.Clean));
        var check=plan.skills.Where(g=>!g.Asc&&level>=g.Min&&!m.Gems.Contains(g)).Select(g=>g.Label).ToArray();
        var upcoming=plan.skills.Where(g=>g.Min>level).OrderBy(g=>g.Min).FirstOrDefault();
        m.Hint=check.Length>0?"Check off-screen   •   "+string.Join("  /  ",check.Take(4)):
            upcoming!=null?"Next   •   "+upcoming.Label+" at level "+upcoming.Min:Plan.Notes[stage];
        m.CheckRows(lines,level);
        for(int i=0;i<m.Gems.Count;i++)if(m.Gems[i].Min>level)m.Gates[m.Rows[i]]="Guide level "+m.Gems[i].Min;
        for(int i=0;i<m.Supports.Count;i++){
            string name=m.Supports[i];
            if(!plan.skills.Any(g=>g.Min<=level&&(g.support_skills??new Gem[0]).Any(x=>x.Label==name&&x.Min<=level)))
                m.Gates[m.Rows[m.Gems.Count+i]]="Later link";
        }
        return m;
    }
    static string Fix(string text){
        return Regex.Replace(Regex.Replace(text.Trim(),@"(?<=\d)\s+%","%"),@"^\+\s+(?=\d)","+").Replace("’","'");
    }
    static void ReadItem(Menu m,List<ReadLine> lines,ReadLine price,int stage,int level){
        // Use one tooltip column. Do not mix the purchase and equipped-item comparison.
        var candidates=lines.Where(l=>(m.Inventory?l.Mid>.36:l.Mid<.76)&&l.Y>.05&&l.Clean.Length<62&&
            Regex.IsMatch(l.Clean,@"\b(staff|staves|wand|sceptre|focus|foci|boots|sandals|leggings|greaves|gloves|cuffs|gauntlets|helmet|crown|tiara|helm|hood|body armour|robe|mantle|ring|belt|amulet)s?\b")&&
            !Regex.IsMatch(l.Clean,@"\b(requires|damage|equipped|socketed|skills|level|equips|using|you|with|increased|maximum)\b")).ToArray();
        if(price!=null)candidates=candidates.Where(x=>Math.Abs(x.Mid-price.Mid)<.15).ToArray();
        if(candidates.Length==0)return;
        var title=candidates.OrderBy(x=>price==null?x.Mid:Math.Abs(x.Mid-price.Mid)).First();
        if(candidates.Any(l=>Math.Abs(l.Mid-title.Mid)>.09)&&price==null)return;
        var group=lines.Where(l=>Math.Abs(l.Mid-title.Mid)<.105&&l.Y>=title.Y-.02&&l.Y<title.Y+.58).OrderBy(l=>l.Y).ToList();
        if(group.Any(l=>l.Clean.Contains("currently equipped")||l.Clean.StartsWith("sell price")))return;
        if(group.Any(l=>candidates.Contains(l)&&l.Y>title.Y+.12))return;
        var mods=group.Select(l=>Fix(l.Text)).Where(t=>Regex.IsMatch(t,@"(?i)^(?:\+?[0-9]{1,4}%? (?:to |increased )|gain [0-9]+% of damage|(?:requires )?level[: ]|unidentified)")).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if(!mods.Any(t=>Regex.IsMatch(t,@"(?i)(?:increased |to maximum|resistance|to level|as extra|unidentified|to spirit)")))return;
        var v=Verdict.Check("Rarity: Magic\n"+title.Text+"\n--------\n"+string.Join("\n",mods),stage,level);
        if(!v.Valid||v.Hits.All(x=>x.StartsWith("Target ")))return;
        if(price!=null)m.Price=price.Text;
        var block=group.Where(Requirement).Select(l=>Reason(l,level)).FirstOrDefault(s=>s!=null);
        if(v.Block==null)v.Block=block;
        int cost=Offer.PriceOf(m.Price);
        if(cost!=int.MaxValue&&m.Wallet.HasValue&&cost>m.Wallet.Value)v.Block="Short by "+(cost-m.Wallet.Value)+" gold";
        if(m.Inventory&&v.Text=="Consider buying")v.Text="Strong build fit";
        if(v.Block!=null)v.Text=v.Block;
        m.Item=v;m.Rows.Add(title);
        foreach(var l in group.Where(r=>mods.Contains(Fix(r.Text)))){
            var test=Verdict.Check("Rarity: Magic\n"+title.Text+"\n--------\n"+Fix(l.Text),stage,level);
            if(test.Hits.Any(h=>!h.StartsWith("Target ")))m.StatRows.Add(l);
        }
    }
}
public class LocalReader {
    OcrEngine engine;
    bool initialised;
    public List<ReadLine> Read(D.Bitmap input){
        if(!initialised){
            initialised=true;
            var en=OcrEngine.AvailableRecognizerLanguages.FirstOrDefault(l=>l.LanguageTag.StartsWith("en",StringComparison.OrdinalIgnoreCase));
            if(en!=null)engine=OcrEngine.TryCreateFromLanguage(en);
        }
        if(engine==null)throw new InvalidOperationException("English OCR unavailable");
        double scale=Math.Min(1.38,Math.Min(2160.0/input.Width,1280.0/input.Height));
        int w=(int)(input.Width*scale),h=(int)(input.Height*scale);
        var bytes=new byte[w*h*4];
        using(var b=new D.Bitmap(w,h,D.Imaging.PixelFormat.Format32bppRgb)){
            using(var g=D.Graphics.FromImage(b)){
                g.InterpolationMode=D.Drawing2D.InterpolationMode.Bilinear;
                g.DrawImage(input,new D.Rectangle(0,0,w,h));
            }
            var bits=b.LockBits(new D.Rectangle(0,0,w,h),D.Imaging.ImageLockMode.ReadOnly,D.Imaging.PixelFormat.Format32bppRgb);
            try{Marshal.Copy(bits.Scan0,bytes,0,bytes.Length);}finally{b.UnlockBits(bits);}
        }
        var red=new bool[w*h];
        for(int i=0;i<bytes.Length;i+=4){
            red[i/4]=bytes[i+2]>130&&bytes[i+2]>1.65*bytes[i+1]&&bytes[i+2]>1.65*bytes[i];
            int high=Math.Max((int)bytes[i],Math.Max((int)bytes[i+1],bytes[i+2]));
            int val=(high*2+bytes[i]+bytes[i+1]+bytes[i+2])/5;
            byte tone=(byte)(255-Math.Min(255,Math.Max(0,(val-60)*2)));
            bytes[i]=bytes[i+1]=bytes[i+2]=tone;bytes[i+3]=255;
        }
        using(var img=SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(),BitmapPixelFormat.Bgra8,w,h,BitmapAlphaMode.Ignore)){
            var result=engine.RecognizeAsync(img).AsTask().GetAwaiter().GetResult();
            var lines=new List<ReadLine>();
            foreach(var l in result.Lines){
                ReadLine row=null;
                foreach(var word in l.Words){
                    var r=word.BoundingRect;
                    if(row==null||r.X-(row.X+row.W)*w>Math.Max(24,r.Height*2.35)){
                        row=new ReadLine{X=r.X/w,Y=r.Y/h,Text=word.Text};lines.Add(row);
                    }else row.Text+=" "+word.Text;
                    row.W=r.Right/w-row.X;row.H=Math.Max(r.Height/h,row.H);
                    int count=0;
                    for(int y=Math.Max(0,(int)r.Y);y<Math.Min(h,r.Bottom);y+=2)
                        for(int x=Math.Max(0,(int)r.X);x<Math.Min(w,r.Right);x+=2)if(red[y*w+x])count++;
                    if(count>=Math.Max(4,r.Width*r.Height*.012))row.Red=true;
                }
            }
            return lines;
        }
    }
}
}
