using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ember {
public static class Coach {
    public static string[] Names={"Spark opener","Ember switch","Firestorm","Elemental scaling","Ailment setup","Fire damage","Early maps","Energy shield","Mana focus","Archmage"};
    public static string[] Goals={"Use Spark through Flame Wall. Pick up Frost Bomb for cold damage.",
        "Move Controlled Destruction to Ember Fusillade. Use Orb of Storms and Frost Bomb to keep different elements in rotation.",
        "Add Compressed Duration I to Ember Fusillade. Put Elemental Weakness in Blasphemy when your Spirit allows it.",
        "Keep your main links. Prioritise the elemental passives shown in teal and review life and resistances.",
        "Switch Orb of Storms to Overabundance I. Bring back Raging Spirits if you have the Spirit.",
        "Switch Orb of Storms back to Lightning Attunement. Finish the fire branch before maps.",
        "Check energy shield gear first. Replace Raging Spirits with Convalescence and review the orb branch before refunding.",
        "Add Explosive Transmutation and Remnants of Kalguur. Review both weapon sets before changing your tree.",
        "Check maximum mana and defences before the large respec. Use the wand and focus setup without Archmage.",
        "Swap the focus to a sceptre. Add Archmage and Blink once your Spirit and mana sustain allow it."};
    public static IEnumerable<Gem> Available(int stage,int level){
        return Plan.All[stage].skills.Where(g=>!g.Asc&&level>=g.Min);
    }
    public static Gem Primary(int stage,int level){
        if(stage==0||stage==1&&level<14)return Plan.All[0].skills[0];
        return Plan.All[stage].skills.First(g=>g.Label=="Ember Fusillade");
    }
    public static string Next(int s,int level){
        var upcoming=Plan.All[s].skills.Where(g=>!g.Asc&&g.Min>level).OrderBy(g=>g.Min).FirstOrDefault();
        if(upcoming!=null)return "Lv "+upcoming.Min+"   /   "+string.Join(" + ",Plan.All[s].skills.Where(g=>g.Min==upcoming.Min).Select(g=>g.Label));
        if(s==0)return "Act 2   /   Ember Fusillade from Lv 14";
        if(s==1)return "Act 3   /   Blasphemy, then Firestorm at 41";
        if(s==9)return "Check Spirit, mana sustain and resistances";
        return Plan.Stages[s+1]+"   /   "+Names[s+1];
    }
    public static string Now(int s,int lv){
        var at=Available(s,lv).Where(g=>g.Min==lv&&lv>1).ToArray();
        if(at.Length>0)return "Lv "+lv+"   •   "+string.Join(" + ",at.Select(g=>g.Label));
        if(s==0)return lv<6?"Spark through Flame Wall":lv<10?"Use Living Bomb alongside Spark":"Add Raging Spirits if Spirit allows";
        if(s==1)return lv<14?"Keep Spark until level 14":lv<22?"Switch to Ember + Orb of Storms":"Add Mana Tempest and Elemental Weakness";
        if(s==2)return lv<26?"Add Compressed Duration I":lv<41?"Link Blasphemy with Elemental Weakness":"Add Firestorm + Unleash + Rising Tempest";
        return Names[s]+"   •   "+(s<6?"Check Orb of Storms links":"Check gear before swapping");
    }
    public static IEnumerable<Site> NewNodes(int s){
        return Plan.All[s].Ids.Except(s==0?new string[0]:Plan.All[s-1].Ids).Select(id=>Vision.ById[id]);
    }
    public static string Diff(int s,Gem g){
        if(s==0)return "Starter";
        var old=Plan.All[s-1].skills.FirstOrDefault(x=>x.id==g.id);
        if(old==null)return "New";
        return g.Links(100)==old.Links(100)?"Keep":"Relink";
    }
}
public partial class GuideLayer {
    void DrawMenu(Frame f,int stage,double dpi){
        var m=f.Panel;double w=f.Width/dpi,h=f.Height/dpi;
        var block=new StackPanel();
        Action<string,double,Brush,bool> line=(label,size,brush,bold)=>{
            if(string.IsNullOrEmpty(label))return;
            block.Children.Add(new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap,FontSize=size,Foreground=brush,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,Margin=new Thickness(0,0,0,5)});
        };
        Action<string,string> featured=(key,label)=>{
            if(IconLibrary.Find(key)==null){line(label,16,Amber,true);return;}
            var row=new DockPanel{Margin=new Thickness(0,0,0,5)};var icon=Overlay.Icon(key,31);
            DockPanel.SetDock(icon,Dock.Left);row.Children.Add(icon);
            row.Children.Add(new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap,FontSize=16,Foreground=Amber,FontWeight=FontWeights.SemiBold,Margin=new Thickness(8,0,0,0),VerticalAlignment=VerticalAlignment.Center});
            block.Children.Add(row);
        };
        bool shop=m.Kind=="Vendor"||m.Inventory;
        line("EMBER    /    "+m.Kind.ToUpperInvariant()+"    •    "+Plan.Stages[stage]+"    /    Lv "+f.Level+"   ·   5s snapshot",11,Cyan,true);
        if(shop){
            if(m.Top!=null){
                var top=m.Top;
                line((m.Inventory?"★  BUILD FIT":"★  BEST CHECKED")+"    /    "+top.V.Score+" pts",12,Amber,true);
                featured("Item-"+top.V.Item,top.V.Item);
                line(string.Join("  •  ",top.V.Hits.Where(hit=>!hit.StartsWith("Target ")).Take(3)),13,Brushes.White,false);
                line(top.Price,12,Muted,true);
                if(top.Pinned)line("+"+top.Delta+" vs pinned gear",13,Cyan,true);
                if(f.TrackSeen&&top.X>0&&top.Y>0){
                    double cx=top.X/dpi,cy=top.Y/dpi;
                    double r=Math.Max(16,h*.023);
                    Ring(cx,cy,r,Shadow,6);Ring(cx,cy,r,Amber,3);
                    Put(new Border{Background=Shadow,CornerRadius=new CornerRadius(4),Padding=new Thickness(5,1,5,1),Child=new TextBlock{Text="★",Foreground=Amber,FontSize=17}},cx-r-10,cy-r-12);
                }
            }
            if(m.Item==null){
                if(m.Top==null){
                    line(m.Inventory?"Inventory check":m.Buying?"Hover a vendor item":"Vendor guide",18,Brushes.White,true);
                    line(m.Hint,13,Muted,false);
                }else line("Inspect another item with Ctrl + Alt + I.",12,Muted,false);
            }else{
                var v=m.Item;
                if(!m.IsTop){
                    line("Hover   /   "+v.Item+"   •   "+v.Score+" pts",14,Brushes.White,true);
                    line(string.Join("   /   ",v.Hits.Take(3)),12,Muted,false);
                    line(m.Price,12,Muted,false);
                }
                if(m.Compare!=null)line(m.Compare,13,Cyan,true);
                line(Evidence.Compare(stage,v),12,Cyan,true);
                if(v.Block!=null)line(v.Block,14,ColorOf("#FF9D95"),true);
                else if(m.IsTop||m.Top==null&&m.Compare==null)line(m.IsTop?v.Text:"Skip for now",14,m.IsTop?Amber:Brushes.White,true);
                if(m.Wallet.HasValue)line("Balance    /    "+m.Wallet.Value+" gold",12,Muted,false);
                line("Snapshot only. Verify rolls and requirements.",12,Muted,false);
            }
        }else{
            if(m.Choice!=null){
                featured(m.Choice.Name,"★  FIRST PICK    /    "+m.Choice.Name);
                line(m.Choice.Why,13,Brushes.White,true);
            }else line("No clear upgrade in view",15,Brushes.White,true);
            foreach(var gate in m.Gates.Take(2))line(gate.Key.Text+"   /   "+gate.Value,12,ColorOf("#FF9D95"),true);
            if(m.Gems.Count>0)line("Visible    "+string.Join("  /  ",m.Gems.Select(g=>g.Label)),12,Cyan,true);
            var main=Coach.Primary(stage,f.Level);
            var linked=new[]{main}.Concat(m.Gems).GroupBy(g=>g.id).Select(g=>g.First()).Where(g=>!string.IsNullOrEmpty(g.Links(f.Level))).Take(3);
            foreach(var g in linked){
                line(g.Label+"   /   target links",13,Brushes.White,true);
                line(g.Links(f.Level),12.5,Muted,false);
            }
            if(m.Supports.Count>0)line("In view    "+string.Join("  /  ",m.Supports.Take(4)),12,Cyan,true);
            line(m.Hint,12.5,Muted,false);
        }
        foreach(var stat in m.StatRows.Take(5)){
            var accent=stat.Red?ColorOf("#E97962"):Amber;
            Put(new Border{Width=stat.W*w+11,Height=stat.H*h+6,BorderThickness=new Thickness(2,0,0,1),BorderBrush=accent,Background=ColorOf("#1AFFB340")},stat.X*w-6,stat.Y*h-3);
        }
        foreach(var r in m.Rows.OrderByDescending(row=>m.Choice!=null&&row==m.Choice.Row).Take(14)){
            bool primary=shop?m.IsTop:m.Choice!=null&&r==m.Choice.Row;
            Put(new Border{Width=r.W*w+16,Height=r.H*h+10,BorderThickness=new Thickness(primary?3:1.2),CornerRadius=new CornerRadius(5),BorderBrush=primary?Amber:m.Gates.ContainsKey(r)||shop&&m.Item!=null&&m.Item.Block!=null?ColorOf("#FF9D95"):Cyan,Opacity=primary?1:.7},r.X*w-8,r.Y*h-5);
            if(primary)Put(new Border{Background=Shadow,CornerRadius=new CornerRadius(4),Padding=new Thickness(4,0,4,0),Child=new TextBlock{Text="★",Foreground=Amber,FontSize=19}},r.X*w>=40?r.X*w-37:r.X*w+r.W*w+11,r.Y*h+r.H*h/2-13);
        }
        double width=Math.Min(330,Math.Max(236,w*.29));
        var box=new Border{Child=block,Width=width,Background=ColorOf("#F3191613"),Padding=new Thickness(16,14,16,10),CornerRadius=new CornerRadius(2),BorderBrush=ColorOf("#AF8951"),BorderThickness=new Thickness(1)};
        box.Measure(new Size(width,1000));
        bool onLeft=m.Rows.Count==0||m.Rows.Average(r=>r.Mid)<.5;
        double x=shop?(w-width)/2:onLeft?w-width-24:24;
        double y=shop?Math.Max(20,h-box.DesiredSize.Height-96):Math.Max(18,(h-box.DesiredSize.Height)*.48);
        if(shop&&m.StatRows.Concat(m.Rows).Any(r=>r.X*w<x+width&&r.X*w+r.W*w>x&&r.Y*h>y-45))x=onLeft?w-width-40:Math.Min(80,w-width);
        if(m.ShopSearch&&x<(w+360)/2&&x+width>(w-360)/2&&y<h*.125+110)x=onLeft?w-width-40:Math.Min(80,w-width);
        Put(box,x,y);
    }
}
}
