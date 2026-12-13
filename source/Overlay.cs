using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Win32;

namespace Ember {
public partial class Overlay:Window {
    const string Gold="#EAC187",Mint="#89D5C2",White="#F7ECD9",Dim="#C0B4A3",Card="#211D1A",Ink="#131211",Line="#554533",Soft="#3B3025";
    static readonly Dictionary<string,SolidColorBrush> palette=new Dictionary<string,SolidColorBrush>();
    static SolidColorBrush B(string s){
        SolidColorBrush brush;
        if(!palette.TryGetValue(s,out brush)){brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));brush.Freeze();palette[s]=brush;}
        return brush;
    }
    static readonly Dictionary<string,Geometry> shapes=new Dictionary<string,Geometry>();
    static Geometry ShapeData(string path){
        Geometry g;if(!shapes.TryGetValue(path,out g)){g=Geometry.Parse(path);g.Freeze();shapes[path]=g;}return g;
    }
    static string Prefs=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EmberGuide","settings.json");
    Progress p=new Progress();
    LogReader reader=new LogReader();
    internal static bool Silent;
    bool testing,locked,mini,logError;
    string status="",warning="",sample="";
    int tab=0;
    Dictionary<string,string> pins=new Dictionary<string,string>();
    public Dictionary<string,string> Pins {get{return pins;}}
    IntPtr hwnd;
    ScrollViewer view;
    StackPanel content;
    DispatcherTimer poll=new DispatcherTimer();
    int stage {get{return p.Stage;}}
    Plan plan {get{return Plan.All[stage];}}
    [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetLong(IntPtr h,int index);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetLong(IntPtr h,int index,int val);
    static Key[] hot={Key.S,Key.T,Key.V,Key.H,Key.L,Key.Left,Key.Right,Key.M,Key.B,Key.A,Key.I,Key.F,Key.X,Key.K,Key.G,Key.U,Key.D};
    bool[] registered=new bool[hot.Length];
    public Overlay(bool test){
        testing=test;
        Title="Ember Guide "+ReleaseInfo.Label+" • Stormweaver";
        WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
        AllowsTransparency=true; Topmost=true; Background=Brushes.Transparent; Width=390;
        ShowActivated=false; UseLayoutRounding=true;
        FontFamily=new FontFamily("Segoe UI");
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        bool first=true;
        p.Auto=false;if(!test)ChooseSaved();
        if(!test && File.Exists(Prefs))try{
            var saved=new JavaScriptSerializer().Deserialize<Progress>(File.ReadAllText(Prefs));
            if(Usable(saved)){p=saved;first=false;}
        }catch{}
        if(!test){
            p.Auto=p.LogConsent&&p.Auto;
            Combat.Restore(p,false);Combat.StartDefaults(p);Route.Restore(p);

            if(p.Auto&&!File.Exists(p.Log)){p.Log=LogReader.Locate();p.LogPosition=-1;}
            if(p.Auto)reader.Position=p.LogPosition;
            if(player==DefaultName&&p.Auto&&p.Zone==""&&File.Exists(p.Log))try{
                var past=new Progress{Log=p.Log};new LogReader().Read(past,true);
                if(past.Stage==stage){p.Zone=past.Zone;p.LastField=past.LastField;p.AreaLevel=past.AreaLevel;
                    p.Visited=past.Visited;p.Cleared=past.Cleared;p.Started=past.Started;}
            }catch{}
            if(!p.Setup61){tab=3;mini=false;}
            Tick(first);
            LiveServices();
        }
        var a=SystemParameters.WorkArea;
        Left=a.Right-Width-24;Top=a.Top+45;
        var bounds=new Rect(SystemParameters.VirtualScreenLeft,SystemParameters.VirtualScreenTop,SystemParameters.VirtualScreenWidth,SystemParameters.VirtualScreenHeight);
        if(bounds.Contains(new Point(p.X+160,p.Y+18))){Left=p.X;Top=p.Y;}
        if(!System.Windows.Forms.Screen.AllScreens.Any(sc=>{
            var b=sc.WorkingArea;double scale=1;
            using(var g=System.Drawing.Graphics.FromHwnd(IntPtr.Zero)){scale=g.DpiX/96.0;}
            return b.Contains((int)((Left+150)*scale),(int)((Top+20)*scale));
        })){Left=a.Right-Width-24;Top=a.Top+36;}
        SourceInitialized+=delegate{
            if(Silent)return;
            hwnd=new WindowInteropHelper(this).Handle;
            if(!test)Scanner.SetWindowDisplayAffinity(hwnd,0x11);
            HwndSource.FromHwnd(hwnd).AddHook(Hotkey);
            for(int i=0;i<hot.Length;i++){
                registered[i]=RegisterHotKey(hwnd,50+i,0x4003,(uint)KeyInterop.VirtualKeyFromKey(hot[i]));
                if(test&&!registered[i])Console.WriteLine("Registration error "+Marshal.GetLastWin32Error()+" for "+hot[i]+" on "+hwnd);
                if(!registered[i])warning+=" "+hot[i];
            }
            if(warning!="")warning="Global shortcuts unavailable •"+warning;
            if(WindowState!=WindowState.Minimized)Render(false);
        };
        PreviewKeyDown+=(o,e)=>{
            if(PlannerOpen&&e.Key==Key.Escape){e.Handled=true;TogglePlanner();return;}
            if(Keyboard.Modifiers!=(ModifierKeys.Control|ModifierKeys.Alt))return;
            int idx=Array.IndexOf(hot,e.Key==Key.System?e.SystemKey:e.Key);
            if(idx<0||registered[idx]||e.IsRepeat)return;
            e.Handled=true;
            if(idx==3){AllVisibility();return;}
            RunKey(idx);
        };
        SourceInitialized+=delegate{Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{if((!test||testBar)&&bar==null)StartBar();}));};
        StateChanged+=delegate{if(WindowState==WindowState.Normal){barHidden=false;if(bar!=null)bar.UpdateBar();if(Content==null)Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{if(Content==null&&PanelShown)Render(false);}));}};
        Closing+=delegate{EndPriceRequest();watchMenu.Stop();if(bar!=null){bar.Stop();bar=null;}inspectKey.Stop();StopDemo();if(combat!=null)combat.Close();if(follow!=null)follow.Stop();Save();poll.Stop();for(int i=0;i<hot.Length;i++)if(registered[i])UnregisterHotKey(hwnd,50+i);};
        poll.Interval=TimeSpan.FromSeconds(2); poll.Tick+=delegate{Tick(false);};
        if(!test){poll.Start();InitFallback();}
        Height= Math.Min(736,SystemParameters.WorkArea.Height-42);
    }
    void Tick(bool first){
        bool old=logError;
        try{
            logError=p.Auto&&!File.Exists(p.Log);
            int prior=stage,lv=p.Level;
            if(reader.Read(p,first)){
                if(prior!=stage&&followPreview)preview=stage;
                status="Updated from Client.txt";
                if(!first){Save();Render(prior==stage&&lv==p.Level&&PlannerOpen&&page==8);if(prior!=stage||lv!=p.Level)Transition(prior,lv);}
            }
        }catch{logError=true;}
        if(!first&&old!=logError)Render(true);
    }
    void Save(){
        if(testing)return;
        p.LogPosition=p.Auto?reader.Position:-1;
        try{p.X=PlannerOpen?smallX:Left;p.Y=PlannerOpen?smallY:Top;Directory.CreateDirectory(Path.GetDirectoryName(Prefs));WriteProgress(Prefs,p);}
        catch{warning="Settings could not be saved.";}
    }
    IntPtr Hotkey(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
        if(msg==0x21&&!PlannerOpen&&inspectButton!=null&&inspectButton.IsMouseOver){handled=true;return new IntPtr(3);}
        if(msg==0x31D&&pricePending){PriceCopied();return IntPtr.Zero;}
        if(msg!=0x312)return IntPtr.Zero;
        int k=wp.ToInt32()-50;
        if(k<0||k>=hot.Length)return IntPtr.Zero;
        handled=true;
        RunKey(k);
        return IntPtr.Zero;
    }
    Border inspectButton;
    Border InspectButton(double width){return inspectButton=Btn("Inspect",()=>RunKey(10),width,Soft,Mint,"Read one PoE 2 snapshot · Ctrl + Alt + I");}
    void RunKey(int k){
        if(editor!=null)return;
        if(k==1&&Scanner.IsGame(Scanner.GetForegroundWindow())){InspectTree();return;}
        if(k==PriceKey){PriceHovered();return;}
        if(k==15){OpenFromBar(9);return;}
        if(k==14){if(combat!=null)combat.Snapshot();return;}
        if(k==13){barHidden=false;Fold();return;}
        if(k==10){pendingMenu=null;if(follow!=null){if(PlannerOpen){BarOnly();return;}follow.Inspect();}return;}
        if(k==12){pendingMenu=null;Data.Best=null;reviewItems.Clear();if(follow!=null)follow.Reset();status="Snapshot, vendor comparison and sell review cleared.";Render(true);return;}
        if(k==3){AllVisibility();return;}
        bool hadPanel=PanelShown;
        if(!PlannerOpen&&(k==8||k==9||k==11))returnToBar=!hadPanel;
        if(PlannerOpen&&k!=8&&k!=9&&k!=11&&k!=5&&k!=6)returnToBar=false;
        WakePanel();
        if(k==9||k==11){int pageNo=k==9?8:7;if(PlannerOpen&&page==pageNo)TogglePlanner();else ShowPage(pageNo);return;}
        if(k==8){TogglePlanner();return;}
        if(PlannerOpen&&(k==5||k==6)){PreviewStage(Math.Max(0,Math.Min(9,preview+(k==5?-1:1))));return;}
        if(PlannerOpen)TogglePlanner();
        if(k==4)Lock();
        else if(k==5||k==6)Step(k==5?-1:1);
        else if(k==7){mini=!mini;Render(false);}
        else if(k==2)Check();
        else Go(k);
    }
    void Lock(){
        if(!registered[4]){status="Ctrl+Alt+L unavailable. Lock disabled.";Render(true);return;}
        locked=!locked;
        int flags=GetLong(hwnd,-20);
        SetLong(hwnd,-20,locked?(flags|0x20|0x80000):(flags&~0x20));
        Render(true);
    }
    void Go(int t){mini=false;tab=t;status="";Render(false);}
    void Step(int n){p.Stage=Math.Max(0,Math.Min(9,stage+n));status="";Save();Render(false);}
    void Change(int n){p.Level=Math.Max(1,Math.Min(100,p.Level+n));Save();Render(true);}
    void Check(){
        SyncLive();tab=2;mini=false;sample="";status="";
        try{
            string s=Clipboard.GetText();
            var v=Verdict.Check(s,stage,p.Level);
            if(v.Valid){sample=s;RememberItem(s);if(v.Text=="Consider buying")v.Text="Check price and requirements";Data.Sync(stage,p.Level);Data.Record(new Menu{Kind="Copied",Item=v},null);}else if(Market.Currency(s)!=null)sample=s;else status=v.Text;
        }catch{status="Clipboard busy. Copy the item and retry.";}
        Render(false);
    }
    void Copy(string s){try{Clipboard.SetText(s);status="Copied  •  "+s;}catch{status="Clipboard busy. Try again.";}Render(true);}
    static StackPanel Row(){return new StackPanel{Orientation=Orientation.Horizontal};}
    static readonly FontFamily BodyFont=new FontFamily("Segoe UI");
    static TextBlock Txt(string s,double size=13,string color=White,bool bold=false,int top=0){
        return new TextBlock{Text=s,Foreground=B(color),FontSize=size,FontFamily=bold&&size>=16?Inscription:BodyFont,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
            TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,top,0,0),VerticalAlignment=VerticalAlignment.Center};
    }
    static Border Box(UIElement child,string color=Card,int pad=11,int top=6){
        return new InlaidBorder{Child=child,Padding=new Thickness(pad),CornerRadius=new CornerRadius(2),Background=B(color),Margin=new Thickness(0,top,0,0)};
    }
    static Border Btn(string title,Action action,double w=0,string bg=Soft,string fg=White,string tip="",int height=29){
        var label=Txt(title,12,fg,true);label.HorizontalAlignment=HorizontalAlignment.Center;label.TextWrapping=TextWrapping.NoWrap;
        var b=Box(label,bg,0,0);b.Height=height;b.CornerRadius=new CornerRadius(2);
        if(bg==Soft||bg==Card||bg==Gold){
            b.BorderThickness=new Thickness(1);b.BorderBrush=B(bg==Gold?"#EFCD8E":"#67503A");
            b.Background=bg==Gold?Antique:Recess;
        }
        var normal=b.Background;
        if(w>0)b.Width=w;
        if(tip!="")b.ToolTip=tip;
        b.Cursor=Cursors.Hand;
        b.MouseEnter+=delegate{b.Background=B(bg==Gold?"#F9DFA8":"#57432E");if(bg==Mint)label.Foreground=B(White);};
        b.MouseLeave+=delegate{b.Background=normal;label.Foreground=B(fg);};
        b.MouseLeftButtonUp+=(o,e)=>{e.Handled=true;action();};
        b.MouseLeftButtonDown+=(o,e)=>{e.Handled=true;};
        return b;
    }
    static void Add(Panel p,UIElement x,int gap=0){
        if(gap!=0)((FrameworkElement)x).Margin=new Thickness(gap,0,0,0);
        p.Children.Add(x);
    }
    void Section(string s){Add(content,Txt(s,11,Gold,true,12));}
    void CardText(string head,string detail,string color=White){
        var stack=new StackPanel();Add(stack,Txt(head,14,color,true));if(detail!="")Add(stack,Txt(detail,12.5,Dim,false,4));Add(content,Box(stack));
    }
    void Render(bool retain){
        SyncLive();
        if(PlannerOpen){if(page==8&&retain)return;RenderPlanner();return;}
        double y=retain&&view!=null?view.VerticalOffset:0;
        Height=mini?(prompt==""?279:375):Math.Min(736,SystemParameters.WorkArea.Height-42);
        if(!testing&&Top>=SystemParameters.WorkArea.Top&&Top<SystemParameters.WorkArea.Bottom&&Left>=SystemParameters.WorkArea.Left&&Left<SystemParameters.WorkArea.Right)
            Top=Math.Max(SystemParameters.WorkArea.Top,Math.Min(Top,SystemParameters.WorkArea.Bottom-Height));
        var dock=new DockPanel();
        var outer=Box(dock,Ink,13,0);outer.BorderBrush=B(locked?Mint:"#405167");outer.BorderThickness=new Thickness(1);FramePage(outer);if(locked)outer.BorderBrush=B(Mint);
        Content=outer;
        var head=new StackPanel();DockPanel.SetDock(head,Dock.Top);Add(dock,head);
        var title=Row();title.Background=B(Ink);title.Cursor=Cursors.SizeAll;
        title.MouseLeftButtonDown+=(o,e)=>{if(e.ButtonState==MouseButtonState.Pressed){DragMove();Save();}};
        Add(title,Icon("Ember Fusillade",24,Gold,IconLibrary.Button(0)));
        var brand=new StackPanel{Width=110};Add(brand,Txt("Ember Guide",14.5,Gold,true));Add(brand,Txt(locked?"CTRL ALT L   /   UNLOCK":p.Auto?"AUTO   /   STORMWEAVER":"MANUAL   /   CALIATH",10,Mint,true,1));Add(title,brand,10);
        Add(title,Btn("PoB",TogglePlanner,51,Gold,Ink,"Full build • Ctrl+Alt+B"));Add(title,new Border{Width=5});
        Add(title,Btn("?",()=>Go(3),27,Card,Dim,"Settings and shortcuts"));
        Add(title,Btn(locked?"On":"Lock",Lock,43,Card,locked?Mint:Dim,"Click-through • Ctrl+Alt+L"),4);
        Add(title,Btn(mini?"+":"−",()=>{mini=!mini;Render(false);},24,Card,Dim,"Compact • Ctrl+Alt+M"),4);
        Add(title,Btn(p.BarAtTop?"↑":"←",BarOnly,24,Card,Mint,"Return to quick bar"),4);
        Add(title,Btn("×",Close,25,Card,Dim,"Exit"),4);
        Add(head,title);
        if(mini){
            var main=MainGem();
            Add(head,Txt(Plan.Stages[stage]+"   /   Lv "+p.Level+"    •    "+main.Label,14,Gold,true,7));
            Add(head,Txt(follow!=null&&follow.Active?follow.State:Coach.Now(stage,p.Level),13,White,true,3));
            var links=Txt(follow!=null&&follow.NoText?"English OCR unavailable • see settings":main.Links(p.Level),12,Dim,false,3);links.TextTrimming=TextTrimming.CharacterEllipsis;links.TextWrapping=TextWrapping.NoWrap;Add(head,links);
            Add(head,Txt("NEXT    "+Coach.Next(stage,p.Level),12,Mint,true,6));
            var route=Txt(p.Tip(),12,White,true,4);route.MaxHeight=34;route.TextTrimming=TextTrimming.CharacterEllipsis;Add(head,route);
            if(stage<6)Add(head,Txt(p.AreaName()+(p.Town||p.AreaLevel==0?"":"    /    Area "+p.AreaLevel+"   •   "+(p.Level-p.AreaLevel).ToString("+0;-0;0")+" levels"),11,Dim,false,3));
            var quick=Row();quick.Margin=new Thickness(0,6,0,0);Add(quick,InspectButton(65));Add(quick,Btn("Aura · "+Combat.Status(p),()=>ShowPage(8),108,Card,Mint),4);Add(quick,Txt(Inspecting?follow.State:"Ctrl + Alt + I    /    Inspect",11,Dim,true),7);Add(head,quick);
            if(!Inspecting&&status!=""&&status!="Updated from Client.txt")Add(head,Txt(status,11,Gold,true,3));
            if(prompt!="")Add(head,Box(Txt(prompt,12,White,true),Soft,9,6));return;
        }
        var pick=Row();pick.Margin=new Thickness(0,13,0,0);
        Add(pick,Btn("‹",()=>Step(-1),27));Add(pick,Btn(Plan.Stages[stage],()=>Go(4),154,Card,Gold,"Select a stage"),4);Add(pick,Btn("›",()=>Step(1),27),4);
        Add(pick,Btn("−",()=>Change(-1),27),14);Add(pick,Btn("Lv  "+p.Level,()=>Go(3),68,Card,Mint,"Set level"),3);Add(pick,Btn("+",()=>Change(1),27),3);Add(head,pick);
        var tabs=Row();tabs.Margin=new Thickness(0,11,0,6);
        string[] labels={"Skills   S","Tree   T","Shop   V"};
        for(int i=0;i<3;i++){int j=i;Add(tabs,Btn(labels[j],()=>Go(j),117,tab==j?Gold:Card,tab==j?Ink:Dim,"Ctrl+Alt+"+hot[j],33),i==0?0:4);}
        Add(head,tabs);
        var tools=Row();Add(tools,Btn("Aura · "+Combat.Status(p),()=>ShowPage(8),117,Soft,Mint,"Ctrl + Alt + A"),0);
        Add(tools,Btn("Loot filter   F",()=>ShowPage(7),117),4);Add(tools,InspectButton(61),4);Add(tools,Btn("Tools",()=>ShowPage(6),52),4);Add(head,tools);
        var foot=new StackPanel();DockPanel.SetDock(foot,Dock.Bottom);Add(dock,foot);
        if(status!="")Add(foot,Txt(status,12,Gold,true,5));
        if(warning!="")Add(foot,Txt(warning,11,Gold,false,3));
        var bar=new DockPanel{Margin=new Thickness(0,9,0,0)};
        var right=Txt(warning==""?"Ctrl + Alt   /   I inspect   ·   B guide":"Use buttons or focus this panel",11,Dim);DockPanel.SetDock(right,Dock.Right);Add(bar,right);
        Add(bar,Txt(p.Auto&&!logError?"●  Client.txt  /  Auto":"○  Manual"+(logError?"  •  No log":""),11,p.Auto&&!logError?Mint:Dim,true));
        Add(foot,bar);
        content=new StackPanel{Margin=new Thickness(0,0,4,0)};
        view=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=content};
        view.Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar),ScrollStyle);
        view.Resources.Add(SystemParameters.VerticalScrollBarWidthKey,8.0);
        Add(dock,view);
        if(tab==0)Skills();else if(tab==1)Tree();else if(tab==2)Shop();else if(tab==3)Settings();else if(tab==6)Sources();else Stages();
        if(y>0)view.ScrollToVerticalOffset(y);
    }
    Gem MainGem(){
        return stage==0||stage==1&&p.Level<14?Plan.All[0].skills[0]:plan.skills.First(g=>g.Label=="Ember Fusillade");
    }
    bool firstGame=true;
    public void OnGame(Frame f){
        if(!firstGame||!PanelShown)return;
        firstGame=false;
        if(tab!=0||PlannerOpen)return;
        var src=HwndSource.FromHwnd(hwnd);
        double dpi=src.CompositionTarget.TransformToDevice.M11;
        if(p.X<-90000||Left*dpi<f.X||Left*dpi>f.X+f.Width-100){
            Left=(f.X+f.Width-20)/dpi-Width;
            Top=(f.Y+80)/dpi;
        }
        mini=true;Render(false);
    }
    static Style ScrollStyle {get{return ScrollResources.Value;}}
    static class ScrollResources {
    public static readonly Style Value=(Style)System.Windows.Markup.XamlReader.Parse(
        @"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ScrollBar'>
            <Setter Property='Width' Value='8'/>
            <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
             <Track Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
              <Track.DecreaseRepeatButton><RepeatButton Opacity='0' Command='ScrollBar.PageUpCommand'/></Track.DecreaseRepeatButton>
              <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Margin='2,0' Background='#506478' CornerRadius='2'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
              <Track.IncreaseRepeatButton><RepeatButton Opacity='0' Command='ScrollBar.PageDownCommand'/></Track.IncreaseRepeatButton>
             </Track>
            </ControlTemplate></Setter.Value></Setter>
          </Style>");
    }
    void Skills(){
        var main=MainGem();
        var info=new StackPanel();
        Add(info,Txt("MAIN SKILL    /    "+(main.Min>p.Level?"FROM LEVEL "+main.Min:"CURRENT PLAN"),10,Mint,true));
        var lead=new DockPanel();var art=Icon(main.Label,34);art.Margin=new Thickness(0,3,9,0);Docked(lead,art,Dock.Left);
        Add(lead,Txt(main.Label,21,White,true,2));Add(info,lead);Add(info,Txt(main.Links(p.Level),13,Gold,true,3));
        Add(info,Txt(stage==1&&p.Level<14?"Keep Spark until level 14. Prepare Ember Fusillade and Orb of Storms next.":Plan.Notes[stage],12.5,Dim,false,7));
        Add(content,Box(info,"#30271F",12,4));
        if(stage==1&&p.Level>=14)Add(info,Txt("Move Controlled Destruction from Spark. Keep Spark usable until Ember works.",12.5,Mint,true,6));
        if(!p.LogConsent)Add(content,Box(Btn("Enable Client.txt act and level tracking",EnableLog,0,Soft,Mint),Ink,0,6));
        var gs=plan.skills.OrderBy(g=>g.Min>p.Level?2:g.Asc?1:0).ThenBy(g=>g.Min>p.Level?g.Min:0).ToArray();
        Section("GEM LINKS    /    "+gs.Count(g=>p.Done.Contains(p.Key(g)))+" OF "+gs.Length+" CHECKED");
        var topGem=Priority.NextGem(stage,p.Level,p);
        foreach(var g in gs.OrderByDescending(x=>x==topGem)){
            string key=p.Key(g);bool done=p.Done.Contains(key);
            var row=new DockPanel();var check=Btn(done?"✓":"○",()=>{if(done)p.Done.Remove(key);else p.Done.Add(key);Save();Render(true);},27,done?Mint:Soft,done?Ink:Dim,"Mark this gem setup ready",27);
            DockPanel.SetDock(check,Dock.Left);check.Margin=new Thickness(0,0,10,0);Add(row,check);
            var glyph=Icon(g.Label,30,null,g.id.Split('/').Last());glyph.Margin=new Thickness(0,0,9,0);Docked(row,glyph,Dock.Left);
            var st=new StackPanel();string label=g.Asc?"   /   Ascendancy":g.Min>1?"   /   Lv "+g.Min:"";
            Add(st,Txt((g==topGem?"★  ":"")+g.Label+label,13.5,done?Mint:g==topGem?Gold:g.Min>p.Level?Dim:White,true));
            foreach(var gem in g.support_skills??new Gem[0]){
                var support=new DockPanel{Margin=new Thickness(0,3,0,0)};
                Docked(support,Icon(gem.Label,18,null,gem.id.Split('/').Last()),Dock.Left);
                Add(support,Txt(gem.Label+(gem.Min>p.Level?" (Lv "+gem.Min+")":""),12.5,Dim),6);Add(st,support);
            }
            Add(row,st);Add(content,Box(row,Card,9,5));
        }
        if(stage==0)CardText("Next  /  Act 2 · Lv 14","Ember Fusillade + Controlled Destruction + Rising Tempest. Keep Frost Bomb and add Orb of Storms.",Gold);
        if(stage>0){
            string gone=string.Join(", ",Plan.All[stage-1].skills.Select(g=>g.Label).Except(plan.skills.Select(g=>g.Label)));
            if(gone!="")CardText("Leaving the previous setup",gone);
        }
        Add(content,Txt("Levels come from the guide. Check your available gems, Spirit and sockets in game.",12,Dim,false,8));
    }
    void Tree(){
        var route=LevelRoute.For(p,stage,p.Level,true);
        Add(content,Txt("LEVEL "+p.Level+"    ◆    "+route.Due.Count+" MAIN TREE TARGETS",13,Gold,true,6));
        ActionRow(content,"View highlighted level route",()=>ShowPage(3),Gold,Ink);
        Add(content,Txt(p.TreeOnP?"Press P for gold rings. Ctrl + Alt + T refreshes them.":"Use Ctrl + Alt + I to inspect or enable P in Settings.",12,Dim,false,6));
        LiveOptions();
        if(!p.Imports.ContainsKey(stage.ToString())){
        bool installed=!testing&&Plan.Installed(stage);
        var block=new StackPanel();Add(block,Txt("IN-GAME BUILD PLANNER",10,Mint,true));Add(block,Txt(Plan.Title(stage),18,White,true,4));
        Add(block,Txt("Open the passive tree (P). Choose the blue planner icon and select this plan to highlight nodes. Reselect after changing stage.",13,Dim,false,6));
        var buttons=Row();buttons.Margin=new Thickness(0,10,0,0);
        Add(buttons,Btn(installed?"✓  Installed":"Add 10 plans",Install,142,installed?Soft:Gold,installed?Mint:Ink,"Add missing files to the game's BuildPlanner folder"));
        Add(buttons,Btn("Open folder",OpenFolder,132),8);Add(block,buttons);Add(content,Box(block,"#30271F",12,4));
        }
        var last=stage==0?new string[0]:Plan.All[stage-1].Ids.ToArray();
        var add=plan.Ids.Except(last).ToArray();var gone=last.Except(plan.Ids).ToArray();
        Section(plan.Ids.Count()+" UNIQUE IDS    /    +"+add.Length+" ADDED    /    "+gone.Length+" REMOVED");
        if(add.Length>0)Families(add,"New this stage",Mint);else CardText("Same passive targets","The loadout changes. Keep the same node IDs.");
        if(gone.Length>0)Families(gone,"Review before refunding",Gold);
        if(plan.passives.Any(n=>n.weapon_set>0))CardText("Weapon sets","The native plan contains separate weapon-set allocations. Check both sets before changing points.",Gold);
        Add(content,Txt("Groups summarise exported IDs, including starts and attributes. They are not point costs or an allocation order. Use the highlighted tree for placement.",12,Dim,false,9));
    }
    void Families(string[] ids,string name,string color){
        var block=new StackPanel();Add(block,Txt(name,14,color,true));
        foreach(var group in ids.GroupBy(Plan.Family).OrderByDescending(g=>g.Count())){
            var r=new DockPanel{Margin=new Thickness(0,6,0,0)};
            var count=Txt(group.Count().ToString(),13,color,true);DockPanel.SetDock(count,Dock.Right);Add(r,count);
            Add(r,Txt(group.Key));r.ToolTip=string.Join(", ",group);Add(block,r);
        }Add(content,Box(block));
    }
    void Install(){
        try{
            int n=Plan.Install();status=n==10?"All 10 plans ready. Reopen the planner in PoE 2.":n+" of 10 match. Existing files were kept.";
        }catch(Exception e){status="Could not add plans. "+e.Message;}
        Render(false);
    }
    void OpenFolder(){
        try{if(Directory.Exists(Plan.Folder))Process.Start("explorer.exe","\""+Plan.Folder+"\"");else status="Add the plans first.";}
        catch{status="Open Documents → My Games → Path of Exile 2 → BuildPlanner.";}Render(true);
    }
    void Shop(){
        var v=Verdict.Check(sample,stage,p.Level);
        var currency=Market.Currency(sample);
        var block=new StackPanel();
        Add(block,Txt("VENDOR CHECK   /   ENGLISH ITEMS",10,Mint,true));
        if(v.Valid){
            Add(block,Txt((v.Text=="Consider buying"?"Check cost and requirements":v.Text)+"   ·   "+v.Score+" pts",19,Gold,true,4));
            Add(block,Txt(v.Item+"   /   "+v.Slot,14,White,true,4));
            Add(block,Txt(v.Hits.Count==0?"No priority stats found.":string.Join("  ·  ",v.Hits),12.5,Dim,false,4));
            if(pins.ContainsKey(v.Slot)){
                var prev=Verdict.Check(pins[v.Slot],stage,p.Level);
                Add(block,Txt((v.Score-prev.Score).ToString("+0;-0;0")+" vs "+prev.Item,13,Mint,true,6));
            }
        }else if(currency!=null){
            Add(block,Txt(currency.BaseType,18,Gold,true,6));
            ActionRow(block,"Currency listings   ·   "+League+"   ↗",()=>OpenTrade(currency),Gold,Ink);
        }else Add(block,Txt("Hover in PoE 2 and press Ctrl+Alt+D for prices. For a build comparison use Ctrl+C then Ctrl+Alt+V.",13,White,false,5));
        var buttons=Row();buttons.Margin=new Thickness(0,10,0,0);
        Add(buttons,Btn("Check clipboard",Check,132,Gold,Ink));
        if(v.Valid)Add(buttons,Btn("Pin "+v.Slot,()=>{pins[v.Slot]=sample;if(follow!=null)follow.Reset();status="Pinned until exit.";Render(true);},98),6);
        if(pins.Count>0)Add(buttons,Btn("Clear",()=>{pins.Clear();if(follow!=null)follow.Reset();status="";Render(false);},59),6);
        Add(block,buttons);Add(content,Box(block,"#30271F",12,4));
        if(v.Valid){
            var pin=pins.ContainsKey(v.Slot)?Verdict.Check(pins[v.Slot],stage,p.Level):null;
            var review=pin!=null&&pins[v.Slot]==sample?"Equipped pin   /   Keep":Market.Review(sample,v,pin);
            Add(content,Txt(review,13,review.StartsWith("Sell")?Gold:Mint,true,8));
            var loss=Market.Loss(pin,v);
            if(loss!="")Add(content,Txt("Check possible loss of "+loss,12,Rose,true,5));
            var trade=Market.Compare(v,sample);
            Add(content,Txt(trade.Criteria,12,Dim,false,5));
            ActionRow(content,"Price check   ·   "+League+"   ↗",()=>OpenTrade(trade),Gold,Ink);
        }
        ActionRow(content,"Trade & upgrades   /   Ctrl + Alt + U",()=>ShowPage(9));
        Add(content,Txt(Verdict.Advice(stage,p.Level),13,White,false,10));
        Section("COPY A VENDOR SEARCH    /    PASTE IN GAME");
        var regex=Row();regex.Margin=new Thickness(0,7,0,0);
        for(int i=0;i<3;i++){string s=Verdict.Search(stage,p.Level,i);Add(regex,Btn(new[]{"Caster","Life / speed","Mana / ES"}[i],()=>Copy(s),104,Soft,White,s),i==0?0:5);}
        Add(content,regex);
        Add(content,Txt("Points estimate build fit only. Check price, requirements, weapon swaps and resistance losses.",12,Dim,false,9));
        Section("GUIDE TARGETS    /    EXAMPLE ROLLS");
        foreach(var slot in plan.inventory_slots.OrderBy(a=>a.inventory_id=="Boots1"?1:a.inventory_id=="Weapon1"?0:2)){
            string lv=slot.level_interval==null?"":"   /   Lv "+slot.level_interval[0];
            CardText(slot.Title+lv,slot.Detail);
        }
    }
    void Stages(){
        Section("CHOOSE A BUILD STAGE");
        for(int i=0;i<10;i++){int j=i;
            var b=Btn((i+1).ToString("00")+"    /    "+Plan.Stages[i],()=>{p.Stage=j;Save();Go(0);},0,i==stage?Gold:Card,i==stage?Ink:White,"",33);
            b.Margin=new Thickness(0,6,0,0);Add(content,b);
        }
        Add(content,Txt("Stage changes update this guide. Select the matching Ember plan on the in-game passive tree.",12,Dim,false,9));
    }
    void EnableLog(){if(!File.Exists(p.Log))p.Log=LogReader.Locate();p.Auto=p.LogConsent=true;reader=new LogReader();Tick(player==DefaultName);Save();status=logError?"Locate Client.txt in settings.":"Act and level tracking enabled.";Render(false);}
    void Settings(){
        LevelSettings();
        Section("OTHER MENUS");
        ActionRow(content,p.ShadowMenus?"Menu snapshots on   /   Turn off":"Enable menu snapshots",ToggleShadow,Gold,Ink);
        Add(content,Txt("Reads the screen once per G, I or Ctrl + F in PoE 2, even if chat is missed. Ctrl + F in a vendor enables a single paste on your click. Esc clears the guide.",12,Dim,false,7));
        Section("QUICK BAR");
        ActionRow(content,p.BarAtTop?"Move bar to left":"Move bar to top",()=>SetBarLayout(!p.BarAtTop,p.BarScale,p.BarInset));
        ActionRow(content,"Icon reference   /   PoE 2",EditIcons,Mint,Ink);
        Add(content,Txt("Right-click the bar for every action and size options. Ctrl + Alt + K folds the bar. Use the arrow to return to the bar.",12,Dim,false,5));
        Add(content,Txt("Ctrl + Alt + G   /   Magnify top-left buffs once",12,Mint,false,5));
        Add(content,Txt(hwnd!=IntPtr.Zero&&!registered[PriceKey]?"Ctrl + Alt + D unavailable. Close the other app using it and restart Ember Guide.":"Ctrl + Alt + D copies the hovered item once and opens trade listings in your browser.",12,Gold,false,5));
        Section("ONE-SHOT INSPECTION");
        if(hwnd!=IntPtr.Zero&&!registered[10]){
            Add(content,Box(Btn(manualFallback?"Disable alternate Inspect key":"Enable alternate Inspect key",()=>{manualFallback=!manualFallback;fallbackReady=false;Render(true);},0,Soft,Mint),Ink,0));
            Add(content,Txt("If registration failed, this optional fallback checks only Ctrl, Alt and I while PoE 2 is in front. Press once per inspection. Avoid binding conflicts.",12,Dim,false,5));
        }
        Add(content,Txt("In PoE 2, press Ctrl + Alt + I to read the visible game area once. Tree hints last 10 seconds. Other hints last 5 seconds. Press X with the same modifiers to clear.",12.5,Dim,false,5));
        Add(content,Txt("A   Ember Aura     B   Full guide     F   Loot filter",13,Mint,true,6));
        Profiles();
        Section("PROGRESSION");
        var opts=Row();opts.Margin=new Thickness(0,6,0,0);
        Add(opts,Btn(p.Auto?"Auto on":"Auto off",()=>{if(!p.Auto){EnableLog();return;}p.Auto=p.LogConsent=false;reader=new LogReader();Save();Render(true);},104,Soft,p.Auto?Mint:White));
        Add(opts,Btn("Locate Client.txt",()=>{var d=new OpenFileDialog{Filter="PoE 2 client log|Client.txt"};if(d.ShowDialog()==true){p.Log=d.FileName;EnableLog();}},155),6);Add(content,opts);
        Add(content,Txt(string.IsNullOrEmpty(p.Log)?"No log found. Use manual controls.":p.Log,12,Dim,false,6));
        Add(content,Txt("Reads new English Sorceress and Stormweaver level messages and advances through recognised campaign areas. Switch manually for maps or another character.",12.5,White,false,7));
        CardText("Ctrl + Alt shortcuts","S   Skills       T   Tree       V   Check clipboard\nD   Price hovered item       K   Fold bar\nH   Hide / show       L   Click-through\nM   Compact mode       ← / →   Change stage");
        CardText("Setup","Use Windowed Fullscreen in PoE 2. Drag the title to move. Open Tree once to add the ten build plans.");
        Section("BUILD REFERENCES");
        var refs=Row();refs.Margin=new Thickness(0,6,0,0);
        Add(refs,Btn("Mobalytics",()=>Visit(plan.link),126));Add(refs,Btn("PoB • level 97",()=>Visit("https://pobb.in/X3HMlmA71pA5"),131),6);Add(content,refs);
        Add(content,Txt("Independent tool. No affiliation with or endorsement from Grinding Gear Games. The optional shop buttons send one paste on click.",11,Dim,false,9));
        Add(content,Txt("Ember Guide "+ReleaseInfo.Label+"   /   Independent Windows companion",11,Dim,false,10));
    }
    void Visit(string url){
        try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}catch{status="Could not open browser.";Render(true);}
    }
    public void SmokeTest(){
        new WindowInteropHelper(this).EnsureHandle();
        if(hwnd==IntPtr.Zero)throw new Exception("Window creation failed");
        int original=stage;
        TogglePlanner();PreviewStage((stage+1)%10);
        if(!PlannerOpen||stage!=original||preview==stage)throw new Exception("Preview affected live act");
        TogglePlanner();
        if(PlannerOpen||Width!=390||stage!=original)throw new Exception("Return from full guide");
        RunKey(9);if(!PlannerOpen||page!=8)throw new Exception("Aura shortcut");RunKey(9);
        RunKey(11);if(!PlannerOpen||page!=7)throw new Exception("Filter shortcut");RunKey(11);
        Console.WriteLine("Registered "+registered.Count(x=>x)+" of "+hot.Length+" hotkeys. "+warning);
        bool restore=registered[4];
        try{
            registered[4]=true; // Exercise the styles on this hidden test window only.
            Lock();
            if((GetLong(hwnd,-20)&0x20)==0)throw new Exception("Click-through flag missing");
            Lock();
            if((GetLong(hwnd,-20)&0x20)!=0)throw new Exception("Click-through flag stuck");
        }finally{registered[4]=restore;}
        Close();
    }
    public void Screenshot(string path,int t,int i,int level,string item){
        p.Stage=i;p.Level=level;SyncLive();sample=item;tab=t;mini=t==5;
        if(t>=10){PlannerOpen=true;preview=i;followPreview=true;page=t==13?4:t==14?3:(t-10)%4;slotIndex=-1;Width=t<14?1220:940;Height=t<14?762:615;}
        if(t==31){cutType="Support";page=1;Width=1220;Height=762;}
        else if(t>=20){page=t-20;Width=1220;Height=762;}
        Render(false);
        var element=(FrameworkElement)Content;
        element.Measure(new Size(Width,Height));element.Arrange(new Rect(0,0,Width,Height));element.UpdateLayout();
        var bitmap=new RenderTargetBitmap((int)Width,(int)Height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(element);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var f=File.Create(path))png.Save(f);
        if(t>=10){PlannerOpen=false;Width=390;}
    }
    [STAThread] public static int Main(string[] args){
        var elapsed=Stopwatch.StartNew();
        bool bench=args.Length==1&&args[0]=="--benchmark";
        bool quiet=args.Length==1&&(args[0]=="--quiet-test"||args[0]=="--test");
        bool smoke=args.Length==1&&args[0]=="--bar-test";
        bool test=quiet||bench||smoke||args.Length==1&&args[0]=="--window-test";
        try{
            if(quiet||bench){Process.GetCurrentProcess().PriorityClass=ProcessPriorityClass.BelowNormal;Silent=true;}
            var tree=System.Threading.Tasks.Task.Run((Action)Vision.Load);
            var plans=System.Threading.Tasks.Task.Run((Action)Plan.Load);
            var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
            tree.GetAwaiter().GetResult();plans.GetAwaiter().GetResult();
            IconLibrary.Initialize(test);
            if(bench)return RunBenchmark(app,elapsed);
            if(smoke)return RunBarTest(app);
            if(test){Tests.Run(new Overlay(true));return 0;}
            bool first;
            using(var mutex=new System.Threading.Mutex(true,"Local\\EmberGuide_Stormweaver_1",out first)){
                if(!first){MessageBox.Show("Another copy is running. Exit it from the left bar before starting Ember Guide "+ReleaseInfo.Label+".");return 0;}
                var main=new Overlay(false);app.MainWindow=main;if(main.p.Setup61)main.WindowState=WindowState.Minimized;else main.p.Setup61=true;return app.Run(main);
            }
        }catch(Exception e){if(test)Console.Error.WriteLine(e);else MessageBox.Show(e.Message,"Ember Guide");return 1;}
    }
}
}
