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
using System.Runtime.InteropServices;
using Shape=System.Windows.Shapes.Path;

namespace Ember {
public partial class Progress {
    public bool FoldBar,BarAtTop;
    public int BarScale=100;
    public int BarInset=8;
}
public partial class Overlay {
    QuickBar bar;
    bool barHidden,returnToBar;
    bool PanelShown {get{return IsVisible&&WindowState!=WindowState.Minimized;}}
    void StartBar(){
        bar=new QuickBar(this);
        bar.Start();
    }
    void SetBarLayout(bool top,int scale,int gap){
        p.BarAtTop=top;p.BarScale=scale;p.BarInset=gap;
        if(bar!=null)bar.UpdateBar();
        if(PlannerOpen){PlacePlanner();RenderPlanner();}
        else if(PanelShown){ClearLeftBar();Render(true);}
        Save();
    }
    void ClearLeftBar(){
        if(bar==null||p.BarAtTop||!bar.IsVisible||PlannerOpen||!PanelShown)return;
        var bounds=new Rect(bar.Left,bar.Top,bar.Width,bar.Height);
        if(bounds.IntersectsWith(new Rect(Left,Top,Width,Height))&&bounds.Right+Width+8<=bar.ClientArea.Right)Left=bounds.Right+8;
    }
    void Fold(){
        p.FoldBar=!p.FoldBar;Save();if(bar!=null)bar.UpdateBar();
    }
    void WakePanel(){
        barHidden=false;
        if(!IsVisible)Show();
        if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        ClearLeftBar();
        if(!PlannerOpen&&bar!=null&&bar.GameWindow!=IntPtr.Zero){
            var frame=Scanner.Client(bar.GameWindow);var src=HwndSource.FromHwnd(hwnd);
            if(frame!=null&&src!=null&&src.CompositionTarget!=null){
                double d=src.CompositionTarget.TransformToDevice.M11;
                if(Left*d<frame.X||Left*d+Width*d>frame.X+frame.Width||Top*d<frame.Y||Top*d>=frame.Y+frame.Height-30){
                    Left=Math.Max(frame.X/d,(frame.X+frame.Width)/d-Width-18);Top=frame.Y/d+62;
                }
            }
        }
    }
    void BarOnly(){
        returnToBar=false;
        if(PlannerOpen)TogglePlanner();
        WindowState=WindowState.Minimized;
        if(bar!=null)bar.UpdateBar();
    }
    void AllVisibility(){
        DismissPrice();
        if(barHidden){
            barHidden=false;
            if(bar!=null)bar.UpdateBar();
            else WakePanel();
        }else{
            if(follow!=null)follow.Reset();
            barHidden=true;BarOnly();
        }
    }
    internal void ClearForTree(){
        if(!PlannerOpen&&PanelShown)BarOnly();
    }
    void InspectTree(){
        pendingMenu=null;
        if(PlannerOpen){BarOnly();return;}
        if(follow!=null)follow.Inspect("Tree",true);
    }
    internal static int BarTarget(int id,bool shift){
        if(id==3&&!shift)return 89;
        if(id==12&&shift)return 9;
        return id;
    }
    void OpenFromBar(int target){
        if(target==89){InspectTree();return;}
        if(target==90){Fold();return;}
        if(target==91){RunKey(10);return;}
        if(target==92){AllVisibility();return;}
        if(target==93){BarOnly();return;}
        if(target==94){RunKey(2);return;}
        if(target==95){RunKey(12);return;}
        if(target==96){Close();return;}
        if(target==97){if(!PanelShown)WakePanel();if(PlannerOpen){returnToBar=false;TogglePlanner();}Lock();return;}
        if(target==98){if(PanelShown&&mini&&!PlannerOpen){BarOnly();return;}WakePanel();if(PlannerOpen){returnToBar=false;TogglePlanner();}mini=true;Render(false);return;}
        bool guide=target<10;
        int panel=target-10;
        if(PanelShown&&(guide?PlannerOpen&&page==target:!PlannerOpen&&!mini&&tab==panel)){BarOnly();return;}
        bool hadPanel=PanelShown;
        WakePanel();
        if(guide){
            if(!PlannerOpen)returnToBar=!hadPanel;
            ShowPage(target);
        }else{
            if(PlannerOpen){returnToBar=false;TogglePlanner();}
            if(locked)Lock();
            Go(panel);
        }
        Activate();
        if(bar!=null)bar.UpdateBar();
    }
    public sealed class QuickBar:Window {
        readonly Overlay host;
        readonly DispatcherTimer pulse=new DispatcherTimer();
        IntPtr handle,front,game;
        bool inGame;
        string last="";
        ContextMenu popup;
        double length=44;
        const double thickness=44;
        bool vertical {get{return !host.p.BarAtTop;}}
        public Rect ClientArea {get;private set;}
        static readonly string[] labels={"Build overview","Skill gems","Equipment","Full passive planner","Path of Building","Campaign","Tools","Loot filter","Ember Aura","Trade & upgrades"};
        public QuickBar(Overlay owner){
            host=owner;
            WindowStyle=WindowStyle.None;AllowsTransparency=true;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;
            ShowActivated=false;Focusable=false;Topmost=true;Background=Brushes.Transparent;
            FontFamily=new FontFamily("Segoe UI");Title="Ember Guide "+ReleaseInfo.Label+" • Quick bar";
            Width=1;Height=1;
            SourceInitialized+=delegate{
                handle=new WindowInteropHelper(this).Handle;
                SetLong(handle,-20,GetLong(handle,-20)|0x08000080);
                HwndSource.FromHwnd(handle).AddHook(NonActivate);
                if(!host.testing)Scanner.SetWindowDisplayAffinity(handle,0x11);
            };
            MouseRightButtonUp+=(a,b)=>{b.Handled=true;Menu();};
            pulse.Interval=TimeSpan.FromMilliseconds(240);
            pulse.Tick+=delegate{UpdateBar();};
        }
        IntPtr NonActivate(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool used){
            if(msg==0x21){used=true;return new IntPtr(3);}
            return IntPtr.Zero;
        }
        public void Start(){new WindowInteropHelper(this).EnsureHandle();UpdateBar();pulse.Start();}
        public void Stop(){pulse.Stop();if(popup!=null)popup.IsOpen=false;Close();}
        static string Outline(int id){
            switch(id){
            case 3:return "M12 19 V12 M5 7 L12 12 19 7 M12 12 V4 M2 6 A3 3 0 1 0 8 6 A3 3 0 1 0 2 6 M16 6 A3 3 0 1 0 22 6 A3 3 0 1 0 16 6 M9 19 A3 3 0 1 0 15 19 A3 3 0 1 0 9 19 M10 3 A2 2 0 1 0 14 3 A2 2 0 1 0 10 3";
            case 1:return "M7 3 H17 L23 9 12 22 1 9 Z M1 9 H23 M7 3 L8 9 12 22 16 9 17 3 M8 9 L12 3 16 9";
            case 2:return "M3 5 L12 2 21 5 V11 Q21 18 12 22 Q3 18 3 11 Z M12 6 V17 M7 9 L12 12 17 9";
            case 4:return "M12 6 Q7 2 1 4 V20 Q6 18 12 22 Q18 18 23 20 V4 Q17 2 12 6 V22 M4 8 L9 9 M4 12 L9 13 M15 9 L20 8 M15 13 L20 12";
            case 5:return "M1 5 L8 2 16 5 23 2 V19 L16 22 8 19 1 22 Z M8 2 V19 M16 5 V22";
            case 91:return "M2 9 V2 H9 M15 2 H22 V9 M22 15 V22 H15 M9 22 H2 V15 M7 12 A5 5 0 1 0 17 12 A5 5 0 1 0 7 12 M12 11 V13";
            case 12:return "M2 6 C2 1 16 1 16 6 C16 11 2 11 2 6 Z M2 6 V16 Q2 19 8 19 M2 11 Q4 14 9 14 M16 6 V9 M10 16 A6 6 0 1 0 22 16 A6 6 0 1 0 10 16 M16 13 L18 16 16 19 14 16 Z";
            case 7:return "M2 3 H22 L15 12 V19 L9 22 V12 Z M7 7 H17";
            case 6:return "M4 3 L10 9 M3 2 L6 3 4 5 Z M14 13 L21 20 19 22 12 15 M21 6 A5 5 0 0 1 15 12 L5 22 2 19 12 9 A5 5 0 0 1 18 3 L15 6 18 9 Z";
            case 13:return "M10 1 H14 L15 4 18 5 21 4 23 8 20 10 V14 L23 16 21 20 18 19 15 20 14 23 10 23 9 20 6 19 3 20 1 16 4 14 V10 L1 8 3 4 6 5 9 4 Z M8 12 A4 4 0 1 0 16 12 A4 4 0 1 0 8 12";
            case 90:return "M4 16 L12 8 20 16";
            case 99:return "M2 8 H22 M2 14 H22 M2 20 H22";
            default:return "";
            }
        }
        static SolidColorBrush Paint(string hex){return B(hex);}
        static LinearGradientBrush Metal(bool active){
            var b=new LinearGradientBrush{StartPoint=new Point(.35,0),EndPoint=new Point(.55,1)};
            b.GradientStops.Add(new GradientStop(Paint(active?"#D3FFF6":"#FFE0A0").Color,0));
            b.GradientStops.Add(new GradientStop(Paint(active?"#188E8D":"#9A713F").Color,.36));
            b.GradientStops.Add(new GradientStop(Paint(active?"#72FFF0":"#4D3628").Color,.72));
            b.GradientStops.Add(new GradientStop(Paint(active?"#D3FFF5":"#E0AB64").Color,1));
            return b;
        }
        TextBlock Bind(Border button,string name,string detail,int id){
            button.Cursor=Cursors.Hand;button.Focusable=false;
            System.Windows.Automation.AutomationProperties.SetName(button,name);
            var col=new StackPanel{MaxWidth=260};
            Add(col,Txt(name,13,Gold,true));var tip=Txt(detail,12,White,false,3);Add(col,tip);
            button.ToolTip=new ToolTip{Content=col,Background=Paint("#F81C1814"),BorderBrush=Paint("#946F47"),Padding=new Thickness(10,7,10,8),Placement=vertical?System.Windows.Controls.Primitives.PlacementMode.Right:System.Windows.Controls.Primitives.PlacementMode.Bottom,VerticalOffset=vertical?0:6,HorizontalOffset=vertical?7:0};
            ToolTipService.SetInitialShowDelay(button,180);ToolTipService.SetBetweenShowDelay(button,600);
            button.MouseLeftButtonDown+=(o,e)=>{e.Handled=true;button.CaptureMouse();};
            button.MouseLeftButtonUp+=(o,e)=>{
                e.Handled=true;if(!button.IsMouseCaptured)return;
                button.ReleaseMouseCapture();
                if(!button.IsMouseOver)return;
                bool shift=(Keyboard.Modifiers&ModifierKeys.Shift)!=0;
                if(id==99)Menu();
                else if(id==8&&shift)host.RunKey(14);
                else host.OpenFromBar(BarTarget(id,shift));
            };
            return tip;
        }
        Border Orb(int id,string text,string info,string hue,bool selected,int diameter=32){
            bool filled=id==0||id==8;
            var frame=new Border{Width=diameter,Height=diameter,CornerRadius=new CornerRadius(diameter),BorderThickness=new Thickness(selected?2:1.35),BorderBrush=Metal(selected),Margin=vertical?new Thickness(0,2,0,2):new Thickness(2,0,2,0),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
            var icon=new Shape{Data=ShapeData(filled?ShapeFor(id==0?"Flame Wall":"Ember Fusillade"):Outline(id)),Width=diameter*.55,Height=diameter*.55,Stretch=Stretch.Uniform,StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round};
            if(filled)icon.Fill=new LinearGradientBrush(Paint("#FFF9C9").Color,Paint(hue).Color,85);
            else{icon.Stroke=Paint(hue);icon.StrokeThickness=1.6;}
            var well=new Border{CornerRadius=new CornerRadius(diameter),BorderThickness=new Thickness(1),BorderBrush=Paint("#090C13"),Child=icon};
            var idle=new RadialGradientBrush(Paint((selected?"#91":"#48")+hue.Substring(1)).Color,Paint("#130F0C").Color){RadiusX=.72,RadiusY=.72};
            well.Background=idle;frame.Child=well;
            frame.MouseEnter+=delegate{well.Background=new RadialGradientBrush(Paint("#88"+hue.Substring(1)).Color,Paint("#2A2019").Color);frame.BorderBrush=Paint("#FFECB3");};
            frame.MouseLeave+=delegate{well.Background=idle;frame.BorderBrush=Metal(selected);};
            var key=IconLibrary.Button(id);var artwork=IconLibrary.Source(key);
            var detail=Bind(frame,text,info,id==0&&host.p.FoldBar?90:id);
            Action show=()=>{
                var art=IconLibrary.Source(key);if(art==null)return;
                well.Child=IconLibrary.Picture(art,Math.Floor(diameter*.72));
                detail.Text=info+"\n"+IconLibrary.Origin(key);
            };
            if(artwork!=null)show();else IconLibrary.Request(key,show);
            return frame;
        }
        Border Control(int id,string label,string tip){
            var path=new Shape{Width=13,Height=12,Stretch=Stretch.Uniform,Data=ShapeData(Outline(id)),Stroke=Paint("#E7CB99"),StrokeThickness=1.7,StrokeLineJoin=PenLineJoin.Round};
            var btn=Box(path,"#00000000",0,0);btn.Width=vertical?32:23;btn.Height=vertical?25:27;
            if(vertical&&id==90){path.RenderTransformOrigin=new Point(.5,.5);path.RenderTransform=new RotateTransform(-90);}
            var artwork=IconLibrary.Source(IconLibrary.Button(id));if(artwork!=null)btn.Child=IconLibrary.Picture(artwork,18);
            btn.MouseEnter+=delegate{btn.Background=Paint("#383944");};
            btn.MouseLeave+=delegate{btn.Background=Brushes.Transparent;};
            Bind(btn,label,tip,id);return btn;
        }
        Border Divider(){return new Border{Width=vertical?20:1,Height=vertical?1:20,Background=Paint("#816341"),Margin=vertical?new Thickness(0,5,0,5):new Thickness(5,0,5,0)};}
        int Current(){
            if(!host.PanelShown)return -1;
            if(host.PlannerOpen)return host.page;
            return host.mini?98:host.tab+10;
        }
        public FrameworkElement Body(int current,bool folded){
            var p=host.p;
            var line=new StackPanel{Orientation=vertical?Orientation.Vertical:Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};line.VerticalAlignment=VerticalAlignment.Center;
            Add(line,Orb(0,folded?"Expand Ember Guide":"Build overview",folded?"Click to expand. Right-click for all options.":"Open the full build guide  ·  Ctrl + Alt + B","#FF692D",current==0,36));
            if(!folded){
                var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                var stage=Txt(host.stage<6?"ACT "+new[]{"I","II","III","IV","V","VI"}[host.stage]:"MAP "+(host.stage-5),10.5,"#FFDC9D",true);
                stage.TextAlignment=TextAlignment.Center;Add(info,stage);
                var level=Txt("Lv "+p.Level,10.5,p.Auto&&!host.logError?Mint:White,true);level.TextAlignment=TextAlignment.Center;Add(info,level);
                var act=Box(info,"#00000000",0,0);act.Width=vertical?42:46;act.Height=33;
                act.MouseEnter+=delegate{act.Background=Paint("#303341");};act.MouseLeave+=delegate{act.Background=Brushes.Transparent;};
                Bind(act,"Choose stage  ·  "+Plan.Stages[host.stage],Coach.Now(host.stage,p.Level)+"\n"+p.Tip(),14);Add(line,act);
                Add(line,Divider());
                Add(line,Orb(3,"Highlight next passive","Open P in PoE 2, then click to refresh the gold rings. Shift-click for the full passive planner.","#86F2C2",current==3||current==11));
                Add(line,Orb(1,"Skill gems","Choose a Skill, Support or Spirit gem.","#8EDCFF",current==1||current==10));
                Add(line,Orb(2,"Equipment","Compare guide rolls with your latest item.","#F2C186",current==2));
                Add(line,Orb(5,"Campaign",p.Tip(),"#F2DC93",current==5));
                Add(line,Orb(4,"Path of Building","Tree variants, build notes and saved stats.","#D5B8FF",current==4||current==16));
                Add(line,Divider());
                Add(line,Orb(91,"Inspect once  ·  Ctrl + Alt + I",host.Inspecting?"Snapshot active. Use Clear in the bar menu.":host.follow!=null&&host.follow.State!="Ctrl + Alt + I   /   Inspect once"?host.follow.State:"One game snapshot. Close the full guide and focus PoE 2 first.","#82FAF2",host.Inspecting));
                Add(line,Orb(12,"Shop    ·    Shift-click for Trade","Copy with Ctrl + C, then Ctrl + Alt + D for prices. Ctrl + Alt + V compares copied gear. Ctrl + Alt + U opens upgrades.","#FFCC61",current==12||current==9));
                Add(line,Orb(7,"Loot filter  ·  Ctrl + Alt + F",Loot.Names[Loot.Mode(host.stage)]+"  /  "+Loot.Style(p)+"  ·  Install filter and native plans.","#AAC4FF",current==7));
                Add(line,Orb(8,"Ember Aura  ·  "+Combat.Status(p),"Ctrl + Alt + A for the meter. Shift-click or Ctrl + Alt + G to magnify the top-left buffs once.","#FF7735",current==8||p.AuraEnabled));
                Add(line,Divider());
                Add(line,Orb(6,"Tools","Vendor search, gold reserve, notes and external apps.","#D9E5F4",current==6));
                Add(line,Orb(13,"Settings","Level, log tracking, profiles and shortcut availability.","#C3D0EC",current==13));
                Add(line,Control(99,"All options","Shortcuts, bar size, location and exit. Right-click anywhere on the bar."));
                Add(line,Control(90,"Collapse","Keep only the build icon  ·  Ctrl + Alt + K"));
            }
            var pad=vertical?new Thickness(0,folded?1:4,0,folded?1:7):new Thickness(folded?1:4,0,folded?1:7,0);
            var body=new Border{Child=line,Padding=pad,BorderBrush=Metal(false),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(22),Background=new LinearGradientBrush(Paint("#F935271C").Color,Paint("#F50E0D0B").Color,vertical?0:90)};
            if(vertical)body.Width=thickness;else body.Height=thickness;
            body.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            length=vertical?body.DesiredSize.Height:body.DesiredSize.Width;
            if(vertical)body.Height=length;else body.Width=length;
            return body;
        }
        static void Entry(ContextMenu list,string title,Action action,string shortcut=""){
            var item=new MenuItem{Header=title,InputGestureText=shortcut,Padding=new Thickness(5,3,6,3)};
            item.Click+=delegate{action();};list.Items.Add(item);
        }
        public IntPtr GameWindow {get{return game;}}
        void Menu(){
            if(popup!=null&&popup.IsOpen)return;
            var m=popup=new ContextMenu{PlacementTarget=this,Placement=System.Windows.Controls.Primitives.PlacementMode.MousePoint,MaxHeight=Math.Max(260,SystemParameters.WorkArea.Height-80)};
            var p=host.p;
            Entry(m,"Ember Guide "+ReleaseInfo.Label+"   ·   Check for updates",()=>host.Dispatcher.BeginInvoke(new Action(host.CheckFromBar)));
            Entry(m,p.TreeOnP?"Disable P tree guide":"Enable P tree guide",host.ToggleTree);
            Entry(m,p.BarAtTop?"Move bar to left":"Move bar to top",()=>host.SetBarLayout(!p.BarAtTop,p.BarScale,p.BarInset));
            Entry(m,p.FoldBar?"Expand bar":"Collapse to build icon",host.Fold,"Ctrl+Alt+K");
            Entry(m,"PoE 2 icon reference",()=>host.Dispatcher.BeginInvoke(new Action(host.EditIcons)));
            Entry(m,"Online PoE 2 icons   /   "+(IconLibrary.Online?"On":"Off"),host.ToggleReferences);
            Entry(m,"Start Ember on right mouse",host.RightMouseAura);
            Entry(m,p.AuraEnabled?"Pause Ember meter":"Enable Ember meter",host.ToggleAura);
            Entry(m,"Return to bar",host.BarOnly);
            Entry(m,"Compact guide",()=>host.OpenFromBar(98),"Ctrl+Alt+M");
            Entry(m,"Choose act or stage",()=>host.OpenFromBar(14));
            m.Items.Add(new Separator());
            for(int i=0;i<labels.Length;i++){int j=i;Entry(m,labels[j],()=>host.OpenFromBar(j),j==0?"Ctrl+Alt+B":j==7?"Ctrl+Alt+F":j==8?"Ctrl+Alt+A":j==9?"Ctrl+Alt+U":"");}
            m.Items.Add(new Separator());
            Entry(m,"Skills checklist",()=>host.OpenFromBar(10),"Ctrl+Alt+S");
            Entry(m,"Native plans",()=>host.OpenFromBar(11));
            Entry(m,"PoB import and MultiTool",()=>host.OpenFromBar(16));
            Entry(m,"Shop",()=>host.OpenFromBar(12));
            Entry(m,"Compare copied item",()=>host.OpenFromBar(94),"Ctrl+Alt+V");
            Entry(m,p.ShadowMenus?"Disable menu snapshots":"Enable menu snapshots   /   G · I · Ctrl+F",host.ToggleShadow);
            Entry(m,"Inspect once",()=>host.OpenFromBar(91),"Ctrl+Alt+I");
            Entry(m,"Clear snapshot",()=>host.OpenFromBar(95),"Ctrl+Alt+X");
            Entry(m,"Settings and profiles",()=>host.OpenFromBar(13));
            m.Items.Add(new Separator());
            var size=new MenuItem{Header="Bar size"};
            foreach(int percent in new[]{80,90,100,115,130}){
                var option=new MenuItem{Header=percent+"%",IsChecked=p.BarScale==percent};
                option.Click+=delegate{host.SetBarLayout(p.BarAtTop,percent,p.BarInset);};size.Items.Add(option);
            }
            m.Items.Add(size);
            var top=new MenuItem{Header=vertical?"Distance from left":"Distance from top"};
            foreach(int inset in new[]{4,8,16,32,56,84}){
                var option=new MenuItem{Header=inset+" px",IsChecked=p.BarInset==inset};
                option.Click+=delegate{host.SetBarLayout(p.BarAtTop,p.BarScale,inset);};top.Items.Add(option);
            }
            m.Items.Add(top);
            Entry(m,host.locked?"Unlock side panel":"Lock side panel",()=>host.OpenFromBar(97),"Ctrl+Alt+L");
            Entry(m,"Hide guide and bar",host.AllVisibility,"Ctrl+Alt+H");
            Entry(m,"Exit Ember Guide",host.Close);
            m.IsOpen=true;
        }
        public static Rect Position(Rect area,double length,double scale,double inset,bool top){
            double span=top?area.Width:area.Height;
            double across=top?area.Height:area.Width;
            scale=Math.Min(scale,Math.Min(Math.Max(1,span-16)/length,across/thickness));
            double edge=Math.Min(inset,Math.Max(0,across-thickness*scale));
            double center=Math.Round((span-length*scale)/2);
            return top?new Rect(area.Left+center,area.Top+edge,length*scale,thickness*scale)
                      :new Rect(area.Left+edge,area.Top+center,thickness*scale,length*scale);
        }
        public void UpdateBar(){
            if(host.barHidden){if(IsVisible)Hide();return;}
            var fg=host.testing?IntPtr.Zero:Scanner.GetForegroundWindow();
            if(front!=fg){front=fg;inGame=Scanner.IsGame(fg);if(inGame)game=fg;}
            var f=game==IntPtr.Zero?null:Scanner.Client(game);
            if(f==null)game=IntPtr.Zero;
            if(game!=IntPtr.Zero&&!inGame&&fg!=host.hwnd&&fg!=handle&&!(popup!=null&&popup.IsOpen)&&!host.PanelShown){
                if(IsVisible)Hide();return;
            }
            var p=host.p;
            int current=Current();
            string key=string.Join("|",new object[]{IconLibrary.Revision,p.BarAtTop,p.FoldBar,current,host.stage,p.Level,p.Auto,p.Zone,p.FocusLoot,p.TightLoot,host.logError,host.Inspecting,Combat.Status(p),p.Cleared.Count,host.follow==null?"":host.follow.State});
            if(last!=key&&!IsMouseCaptureWithin){
                last=key;
                Content=new Viewbox{Child=Body(current,p.FoldBar),Stretch=Stretch.Uniform};
            }
            var src=HwndSource.FromHwnd(handle);
            if(src==null||src.CompositionTarget==null)return;
            double dpi=src.CompositionTarget.TransformToDevice.M11;
            Rect area=SystemParameters.WorkArea;
            if(f!=null)area=new Rect(f.X/dpi,f.Y/dpi,f.Width/dpi,f.Height/dpi);
            double zoom=p.BarScale<80||p.BarScale>130?1:p.BarScale/100.0;
            ClientArea=area;
            var bounds=Position(area,length,zoom,Math.Min(84,Math.Max(0,p.BarInset)),p.BarAtTop);
            if(Left!=bounds.X)Left=bounds.X;if(Top!=bounds.Y)Top=bounds.Y;
            if(Width!=bounds.Width)Width=bounds.Width;if(Height!=bounds.Height)Height=bounds.Height;
            if(!IsVisible)Show();
        }
    }
}
}
