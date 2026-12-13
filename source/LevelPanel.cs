using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;

namespace Ember {
public partial class GuideLayer {
    void DrawLevelCard(Frame f,LevelRoute route,double dpi){
        var box=new StackPanel();
        Action<string,Brush,double> line=(label,brush,size)=>box.Children.Add(new TextBlock{
            Text=label,TextWrapping=TextWrapping.Wrap,FontSize=size,Foreground=brush,
            FontFamily=new FontFamily(size>16?"Georgia":"Segoe UI"),FontWeight=FontWeights.SemiBold,
            Margin=new Thickness(0,0,0,4)});
        line("EMBER    ◆    "+Plan.Stages[route.Stage].ToUpperInvariant()+"    /    LV "+route.Level+"  ·  "+route.Source.ToUpperInvariant(),Cyan,12);
        line(route.Steps.Count>0?"Next    "+route.Describe(route.Steps[0]):
            route.Unspent==0?"No points available":route.Budget==0?"First point at level 2":
            route.VisibleTaken>=route.Budget?"Level target covered":"Check the route",Amber,18);
        line(route.Hint,Brushes.White,12.5);
        if(route.Steps.Count>1)line(string.Join("     ›     ",route.Steps.Skip(1).Select((id,i)=>(i+2)+"   "+route.Describe(id))),Amber,13);
        int target=route.Due.Count;
        if(route.Order.Count>0){
            var rail=new Grid{Height=4,Background=ColorOf("#4C4033"),Margin=new Thickness(0,4,0,7)};
            rail.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(target,GridUnitType.Star)});
            rail.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(route.Order.Count-target,GridUnitType.Star)});
            rail.Children.Add(new Border{Background=Cyan});box.Children.Add(rail);
        }
        line("Target "+target+" / "+route.Order.Count+"   ·   "+(route.Level-1)+" level + "+route.Bonus+" bonus"+(route.Unspent.HasValue?"   ·   "+route.Unspent+" free":""),Cyan,12);
        if(route.Later!=null)line("Later    "+route.Describe(route.Later),Muted,12);
        line("10s snapshot    /    Ctrl + Alt + I to refresh",Muted,11);
        double width=Math.Min(f.Width/dpi-20,364);
        var panel=new Border{Width=width,Child=box,BorderBrush=ColorOf("#AC844B"),BorderThickness=new Thickness(1),Background=Shadow,Padding=new Thickness(14,11,14,7)};
        panel.Measure(new Size(width,600));
        double w=f.Width/dpi,h=f.Height/dpi,height=panel.DesiredSize.Height;
        var positions=new[]{new Point(Math.Min(76,w-width-10),h-height-38),new Point(w-width-25,h-height-38),new Point(Math.Min(76,w-width-10),52),new Point(w-width-25,52)};
        var place=positions.OrderBy(a=>f.Nodes.Sum(k=>{
            var s=k.Value;double unit=1/(dpi*f.Ratio);
            var rect=new Rect(a.X-28,a.Y-28,width+56,height+56);
            return rect.Contains(new Point(s.X*unit,s.Y*unit))?(route.Steps.Contains(k.Key)?200:1):0;
        })).First();
        Put(panel,Math.Max(5,place.X),Math.Max(5,place.Y));
    }
}
public partial class Overlay {
    static TextBox SmallNumber(int value,int digits){
        return new TextBox{Text=value.ToString(),Width=54,Height=29,FontSize=14,Background=B(Card),Foreground=B(White),BorderBrush=B(Line),CaretBrush=B(Gold),VerticalContentAlignment=VerticalAlignment.Center,HorizontalContentAlignment=HorizontalAlignment.Center,MaxLength=digits};
    }
    void LevelSettings(){
        Section("EMBER GUIDE   /   "+ReleaseInfo.Label+"    ◆    PASSIVE ROUTE");
        var level=SmallNumber(p.Level,3);var bonus=SmallNumber(p.Bonus(),2);
        var row=Row();row.Margin=new Thickness(0,8,0,4);
        Add(row,Txt("Level",13,White,true));Add(row,level,7);Add(row,Txt("Bonus",13,White,true),14);Add(row,bonus,6);
        Action save=()=>{
            int lv,extra;
            if(!int.TryParse(level.Text,out lv)||lv<1||lv>100||!int.TryParse(bonus.Text,out extra)||extra<0||extra>40){
                status="Enter level 1–100 and bonus 0–40.";Render(true);return;
            }
            if(extra!=p.Bonus())p.BonusOverride=extra;
            p.Level=lv;if(follow!=null)follow.Reset();Save();status="Level "+lv+"   ·   "+(lv-1+p.Bonus())+" target points.";Render(true);
        };
        level.KeyDown+=(o,e)=>{if(e.Key==Key.Enter)save();};bonus.KeyDown+=(o,e)=>{if(e.Key==Key.Enter)save();};
        Add(row,Btn("Apply",save,84,Gold,Ink),9);Add(content,row);
        Add(content,Txt(p.BonusOverride>=0?"Manual bonus. Include only points used on the main tree.":"Bonus follows checked two-point rewards. Adjust for other rewards and weapon sets.",12,Dim,false,3));
        if(p.BonusOverride>=0)ActionRow(content,"Use checked quest rewards",()=>{p.BonusOverride=-1;Save();Render(true);});
        ActionRow(content,p.TreeOnP?"P   ·   Tree guide on    /    Disable":"P   ·   Enable automatic tree guidance",ToggleTree);
        Add(content,Txt("P reads one game image per press. Gold numbers mark the next steps. Teal shows your level target. Press Ctrl + Alt + I after panning.",12,Dim,false,6));
        ActionRow(content,p.Auto&&!logError?"Following Client.txt   /   Turn off":"Follow level and act from Client.txt",()=>{if(p.Auto&&!logError){p.Auto=p.LogConsent=false;reader=new LogReader();Save();Render(true);}else EnableLog();});
        if(logError)Add(content,Txt("Log missing. Use Locate Client.txt below or enter your level.",12,Gold,false,5));
        var controls=Row();controls.Margin=new Thickness(0,8,0,0);
        Add(controls,Btn("Choose act",()=>Go(4),100));Add(controls,Btn("View route",()=>ShowPage(3),102,Soft,Mint),5);
        Add(controls,Btn("Play   →",BarOnly,100,Gold,Ink),5);Add(content,controls);
        UpdateControls(content);
    }
    void LevelChecklist(StackPanel col,LevelRoute route){
        string key=route.Stage.ToString();
        List<string> history;
        bool active=p.RoutesChecked.TryGetValue(key,out history);
        if(!active)history=new List<string>();
        var taken=new HashSet<string>(history);
        if(active&&route.Stage>0)taken.UnionWith(LevelRoute.For(p,route.Stage-1,100,false).Order);
        var next=route.Order.FirstOrDefault(id=>route.Due.Contains(id)&&!taken.Contains(id));
        Label(col,"LEVEL "+route.Level+"    /    "+route.Due.Count+" OF "+route.Order.Count+" MAIN POINTS",0);
        Add(col,Txt((route.Level-1)+" from levels   +   "+route.Bonus+" bonus  ·  Teal is your target.",12,Dim,false,5));
        if(route.Stage!=preview)Add(col,Txt("Your point budget reaches "+Plan.Stages[route.Stage]+". The active act stays unchanged.",12,Gold,true,5));
        if(route.Stage>0&&!active&&route.Stage<6&&route.Stage==preview){
            Add(col,Txt("The route starts at the Sorceress origin. Confirm earlier points only if you took them.",12,Dim,false,6));
            ActionRow(col,"I completed the previous act's route",()=>{p.RoutesChecked[key]=new List<string>();Save();RenderPlanner();});
        }
        var target=route.Order.Take(route.Due.Count).LastOrDefault();
        if(target!=null){
            var goal=Vision.ById[target];map.Goal=goal;
            CardLink(col,"★   Level target   ·   "+route.Describe(target),"Point "+route.Due.Count+"   ·   "+goal.Stats,"Passive-"+target,Gold,()=>map.FocusOn(goal));
        }
        if(next!=null&&route.Stage<6&&(active||preview==0)){
            var site=Vision.ById[next];map.Step=site;
            var hint=route.Bridges.Contains(next)?"Inferred attribute connection. Verify in game.":site.Stats;
            CardLink(col,"Point "+(route.Order.IndexOf(next)+1)+"   ·   "+route.Describe(next),hint,"Passive-"+next,Gold,()=>map.FocusOn(site));
            if(route.Stage==preview&&(active||preview==0))ActionRow(col,"Allocated in game   /   Mark one",()=>{
                if(!followPreview||preview!=stage)return;
                history.Add(site.Id);p.RoutesChecked[key]=history;Save();RenderPlanner();UpdateLayout();if(map.Step!=null)map.FocusOn(map.Step);
            },Mint,Ink);
        }else if(next==null||route.Stage>=6)Add(col,Txt(route.Stage>=6?"Check respecs, keystones and both weapon sets separately.":"No more points in the current level target.",13,Gold,true,6));
        if(active&&route.Stage==preview)ActionRow(col,history.Count>0?"Undo last point":"Reset starting assumption",()=>{
            if(history.Count>0)history.RemoveAt(history.Count-1);else p.RoutesChecked.Remove(key);
            Save();RenderPlanner();
        });
        if(route.Later!=null)Add(col,Txt("Next target   ·   "+route.Describe(route.Later),13,Mint,true,8));
        if(route.Bridges.Count>0)Add(col,Txt("Attribute joins are inferred. Isolated sockets are excluded.",12,Dim,false,6));
        Add(col,Txt("The checklist is manual. Press P in game to read visible allocations.",12,Dim,false,6));
        ActionRow(col,"Level, bonus points & updates",()=>{returnToBar=false;TogglePlanner();Go(3);});
    }
}
}
