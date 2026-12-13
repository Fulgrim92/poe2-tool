using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Web.Script.Serialization;
using EmberAura;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
namespace Ember {
public class Calibration {
    public double Cast=.4,Hover=1.30,Height=77,Scale=100,First=1;
    public bool ManualTiming,BuildTiming,LearnSpeed;
    public bool CanLearn {get{return !ManualTiming||LearnSpeed;}}
    public int Cap=7,Gain=1;
    public bool Idle=true;
    public string Bind="Right mouse";
    public Calibration Copy(){return (Calibration)MemberwiseClone();}
    public bool Valid(){return First>=.1&&First<=1&&Cap>=1&&Cap<=20&&Gain>=1&&Gain<=5&&Cast>=.05&&Cast<=2&&Hover>=.05&&Hover<=4&&Height>=54&&Height<=89&&Scale>=65&&Scale<=165&&Bind!=null&&Combat.Keys.ContainsKey(Bind);}
    public void Apply(Meter m){m.Reset();m.Cap=Cap;m.Gain=Gain;m.Cast=Cast;m.Hover=Hover;m.First=First;m.ForgetTiming();}
}
public partial class Progress {
    public Dictionary<string,Calibration> Calibrations=new Dictionary<string,Calibration>();
    public bool AuraEnabled,AuraConfigured,BuffOnPress;
    public bool SyncEmbers=true;
    public string EmberPattern="";
    public int BuffOffset=0,BuffDepth=9;
    public int Reserve;
    public bool LogConsent;
    public bool FocusLoot;
    public bool TightLoot=true;
}
public sealed class Combat {
    public static readonly Dictionary<string,int> Keys=new Dictionary<string,int>{{"Right mouse",2},{"Middle mouse",4},{"Mouse 4",5},{"Mouse 5",6},{"Left mouse",1}};
    static Combat(){foreach(char c in "QWERTYUIOPASDFGHJKLZXCVBNM1234567890")Keys[c.ToString()]=c;}
    public static string Key(int stage,int level){
        if(stage==0||level<14)return "";
        Gem main=Plan.All[stage].skills.FirstOrDefault(g=>g.Label=="Ember Fusillade");
        return main==null?"":main.id+"|"+main.Links(100);
    }
    public static Calibration Setting(Progress p,string key){
        Calibration c;
        bool saved=!string.IsNullOrEmpty(key)&&p.Calibrations.TryGetValue(key,out c);
        if(saved)c=p.Calibrations[key];
        else if(!p.Calibrations.TryGetValue("seed",out c))c=p.Calibrations.Values.FirstOrDefault(v=>v!=null&&v.Valid());
        c=(c!=null&&c.Valid()?c:new Calibration()).Copy();
        if(c.ManualTiming)return c;
        // Legacy user-entered values stay authoritative. Only replace 5.4 defaults.
        if((c.Hover!=1.3||c.Cast!=.4||c.Cap!=7)&&!c.BuildTiming){c.ManualTiming=true;return c;}
        if(key=="")return c;
        ApplyBuild(c,key,p.Level);return c;
    }
    public static void ApplyBuild(Calibration c,string key,int level){
        c.Hover=1.30*(key.Contains("Compressed Duration II")?.65:key.Contains("Compressed Duration I")?.70:1);
        c.Cast=.40/(key.Contains("Rapid Casting II")?1.20:key.Contains("Considered Casting")?.85:1);
        bool mastery=key.Contains("Fire Mastery");
        c.Cap=level>=(mastery?84:90)?10:level>=(mastery?64:66)?9:level>=(mastery?36:41)?8:7;
        c.First=1;c.ManualTiming=false;c.BuildTiming=true;
    }
    public static void StartDefaults(Progress p){
        if(p.AuraConfigured)return;
        p.AuraConfigured=true;
        if(p.Calibrations.Count==0){p.Calibrations["seed"]=new Calibration();p.AuraEnabled=true;}
        else if(p.Calibrations.Count==1&&p.Calibrations.ContainsKey("seed")&&p.Calibrations["seed"].Bind=="Right mouse")p.AuraEnabled=true;
    }
    public static string Status(Progress p){
        if(!p.AuraEnabled)return "Paused";
        return p.Calibrations.ContainsKey(Key(p.Stage,p.Level))?"On":"On • base";
    }
    public static void Restore(Progress p,bool test){
        if(p.Calibrations==null)p.Calibrations=new Dictionary<string,Calibration>();
        foreach(var k in p.Calibrations.Keys.ToArray())if(p.Calibrations[k]==null||!p.Calibrations[k].Valid())p.Calibrations.Remove(k);
        if(p.Calibrations.Count!=0||test)return;
        p.AuraEnabled=false;
        try{
            var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EmberGuide","aura.json");
            if(File.Exists(path)){
                var c=new JavaScriptSerializer().Deserialize<Calibration>(File.ReadAllText(path));
                if(c!=null&&c.Valid())p.Calibrations["seed"]=c;
            }
        }catch{}
    }
    readonly Progress p;
    readonly Overlay owner;
    readonly DispatcherTimer timer=new DispatcherTimer();
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly Meter meter=new Meter();
    Hud hud;
    IntPtr focus;
    Calibration used;
    bool game,wasDown,armed;
    readonly BuffLens lens;
    readonly LocalReader digitReader=new LocalReader();
    bool reading;int session;
    string learned="";
    public BitmapSource Recent {get{return lens.Recent;}}
    public int RecentHeight {get{return lens.RecentHeight;}}
    public string SpeedSummary {
        get{
            if(used==null)return "Meter paused";
            string source=!used.CanLearn?"Fixed":meter.TimingSamples>=3?"Learned":"Learning "+meter.TimingSamples+" / 3";
            return source+"   ·   "+meter.Cast.ToString("0.000")+" s per cast   ·   Cap "+meter.Cap;
        }
    }
    string Reference(){
        if(!string.IsNullOrEmpty(p.EmberPattern))return p.EmberPattern;
        if(learned==""){
            var icon=IconLibrary.Source("SkillGemEmberFusillade");
            if(icon!=null)learned=EmberReader.FromIcon(icon);
        }
        return learned;
    }
    async void ReadRow(BitmapSource image,int height){
        if(used==null||reading)return;
        var pattern=Reference();
        if(pattern==""){LastEvent="Select Ember in a Ctrl + Alt + G snapshot below.";return;}
        int generation=session;var mark=meter.Mark(clock.Elapsed.TotalSeconds);
        reading=true;
        try{
            var bounds=Int32Rect.Empty;
            int result=await Task.Run(()=>EmberReader.Read(image,pattern,height,digitReader,out bounds));
            if(session!=generation||focus==IntPtr.Zero||focus!=Hud.GetForegroundWindow()||!p.SyncEmbers)return;
            lens.MarkBuff(image,bounds,result);
            if(meter.Observe(mark,result,clock.Elapsed.TotalSeconds,used.CanLearn,!used.ManualTiming)){
                LastEvent="Read "+result+" embers  ·  "+meter.Cast.ToString("0.000")+" s per cast  ·  "+meter.TimingSamples+" timing samples";
            }else LastEvent=result>meter.Cap&&used.ManualTiming?"Read "+result+" above your manual cap. Check Maximum embers.":"No reliable count. Estimate kept. Check the icon below.";
        }catch{if(generation==session)LastEvent="Buff reading unavailable. Check English OCR.";}
        finally{reading=false;}
    }
    readonly DispatcherTimer sampleTimeout=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
    public string LastEvent="Waiting for Path of Exile 2 in the foreground.";
    double placement;
    public Combat(Overlay app,Progress data){
        owner=app;p=data;
        lens=new BuffLens(()=>clock.Elapsed.TotalSeconds,p);lens.Received=ReadRow;
        sampleTimeout.Tick+=delegate{Pause();};
        timer.Interval=TimeSpan.FromMilliseconds(12);
        timer.Tick+=delegate{try{Tick();}catch(Exception ex){LastEvent="Meter stopped  ·  "+ex.Message;p.AuraEnabled=false;timer.Stop();Pause();owner.AuraError();}};
        Refresh();
    }
    internal static void ApplyTiming(Meter meter,Calibration previous,Calibration current,bool sameLinks){
        if(!sameLinks||previous==null||!current.CanLearn||!previous.CanLearn||
           previous.ManualTiming!=current.ManualTiming||previous.Cap!=current.Cap||
           current.Gain!=previous.Gain||current.Bind!=previous.Bind||current.Cast!=previous.Cast||
           current.Hover!=previous.Hover||current.First!=previous.First){
            current.Apply(meter);
        }else{
            meter.Reset();
            meter.Cap=Math.Max(current.Cap,meter.Cap);
        }
    }
    string previousKey;
    public void Refresh(bool resetLearning=false){
        var previous=used;
        Pause();timer.Stop();used=null;
        if(p.AuraEnabled){
            learned="";
            var key=Key(p.Stage,p.Level);
            used=Setting(p,key);
            ApplyTiming(meter,previous,used,!resetLearning&&key==previousKey);
            previousKey=key;timer.Start();
        }
    }
    public void Pause(){
        session++;sampleTimeout.Stop();lens.Clear();focus=IntPtr.Zero;game=false;wasDown=false;armed=false;placement=0;meter.Reset();
        if(hud!=null&&hud.IsVisible)hud.Hide();
    }
    public void Close(){timer.Stop();Pause();lens.Close();if(hud!=null)hud.Close();}
    public void Snapshot(){
        if(owner.PlannerOpen||owner.Inspecting)return;
        bool ok=lens.Once(Hud.GetForegroundWindow(),Setting(p,Key(p.Stage,p.Level)));
        LastEvent=ok?"Top-left snapshot displayed.":"Focus PoE 2 in windowed fullscreen and retry the snapshot.";
    }
    public bool Preview(Calibration c){
        Pause();if(hud==null)hud=new Hud();
        hud.Dial.Set(Math.Min(5,c.Cap),c.Cap,Math.Max(0,c.Cap-5)*c.Cast,c.Hover,true,false,false,true);
        var handle=new System.Windows.Interop.WindowInteropHelper(owner).Handle;
        if(!hud.Place(handle,c.Height/100,c.Scale/100)){Pause();return false;}
        sampleTimeout.Start();return true;
    }
    internal static bool Press(ref bool armed,ref bool wasDown,bool down){
        bool pressed=armed&&down&&!wasDown;
        if(!down)armed=true;
        wasDown=down;return pressed;
    }
    void Tick(){
        if(owner==null)return;
        if(owner.PlannerOpen||owner.Inspecting){if(focus!=IntPtr.Zero)Pause();return;}
        IntPtr w=Hud.GetForegroundWindow();
        if(focus!=w){Pause();focus=w;game=Scanner.IsGame(w);
            if(game&&LastEvent.StartsWith("Waiting"))LastEvent="PoE 2 detected. Waiting for "+used.Bind+"."; }
        if(!game)return;
        bool down=Hud.BoundDown(w,Keys[used.Bind]);
        ProcessCast(w,clock.Elapsed.TotalSeconds,down);
    }
    internal void ProcessCast(IntPtr w,double now,bool down){
        bool press=Press(ref armed,ref wasDown,down);
        if(press&&!LastEvent.StartsWith("Read "))LastEvent=p.SyncEmbers&&Reference()==""?"No buff reference. Press Ctrl + Alt + G while charging.":used.Bind+" detected in PoE 2.";
        meter.Tick(now,down);
        if(used.Idle&&meter.Count==0&&!meter.Casting){if(hud!=null&&hud.IsVisible)hud.Hide();return;}
        if(hud==null)hud=new Hud();
        hud.Dial.Display(meter,now);
        if(!hud.IsVisible||now>=placement){
            placement=now+.2;
            if(!hud.Place(w,used.Height/100,used.Scale/100)){LastEvent="Could not place the meter. Use windowed fullscreen.";Pause();return;}
        }
        if(press&&(p.BuffOnPress||p.SyncEmbers&&!reading&&Reference()!="")&&!lens.Once(w,used,false))LastEvent="Could not capture the top-left row.";
    }
    internal bool Visible {get{return hud!=null&&hud.IsVisible;}}
    internal int Estimated {get{return meter.Count;}}
}
public partial class Overlay {
    Combat combat;
    bool manualFallback,fallbackReady;
    readonly DispatcherTimer inspectKey=new DispatcherTimer();
    public static bool Edge(ref bool armed,bool down,bool modifiers){
        if(!down){armed=true;return false;}
        bool inspect=armed&&modifiers;armed=false;return inspect;
    }
    void InitFallback(){
        IntPtr last=IntPtr.Zero;
        bool game=false;
        inspectKey.Interval=TimeSpan.FromMilliseconds(30);
        inspectKey.Tick+=delegate{
            if(!manualFallback||registered[10]||PlannerOpen){fallbackReady=false;return;}
            var h=Scanner.GetForegroundWindow();
            if(h!=last){last=h;game=Scanner.IsGame(h);fallbackReady=false;}
            if(!game)return;
            bool down=Hud.BoundDown(h,0x49);
            if(Edge(ref fallbackReady,down,down&&Hud.BoundDown(h,0x11)&&Hud.BoundDown(h,0x12)))RunKey(10);
        };
        inspectKey.Start();
    }
    int liveStage=-1,liveLevel=-1;
    string liveZone;
    DispatcherTimer demoTimer;
    public bool Inspecting {get{return follow!=null&&follow.Active;}}
    public void AuraError(){status="Meter paused. Check windowed fullscreen and reopen Aura.";Render(true);}
    void SyncLive(){
        if(stage==liveStage&&liveLevel==p.Level&&liveZone==p.Zone)return;
        string old=liveStage<0?"":Combat.Key(liveStage,liveLevel),current=Combat.Key(stage,p.Level);
        if(follow!=null)follow.Reset();
        if(liveZone!=p.Zone)Data.Clear();
        if(liveStage>=0&&old!=current&&current!=""&&!p.Calibrations.ContainsKey(current)){
            status="Ember links changed. Check the timing in Aura.";
        }
        if(liveStage>=0&&(stage!=liveStage||liveLevel!=p.Level))ClearOffers();
        if(liveStage>=0&&stage!=liveStage){sample="";filterStatus="";if(stage==0)pins.Clear();}
        Data.Sync(stage,p.Level);liveStage=stage;liveLevel=p.Level;liveZone=p.Zone;
        if(combat!=null)combat.Refresh();
    }
    void ShowPage(int n){if(!PlannerOpen)TogglePlanner(n);else OpenPage(n);}
    void StopDemo(){if(demoTimer!=null){demoTimer.Stop();demoTimer=null;}}
    void AuraBook(StackPanel col,StackPanel right){
        string key=Combat.Key(preview,guideLevel);
        bool edit=followPreview;
        Banner(col,"Ember Aura","Hold to charge   /   Let go at cap   /   Wait for launch","Ember Fusillade");
        bool known=p.Calibrations.ContainsKey(key);
        var cfg=Combat.Setting(p,key).Copy();
        bool magnify=p.BuffOnPress,sync=p.SyncEmbers;
        int offset=p.BuffOffset,depth=p.BuffDepth;
        var sim=new Meter();var dial=new Dial();
        var clock=Stopwatch.StartNew();
        var sampleBox=new Viewbox{Child=dial,Stretch=Stretch.Uniform,Height=86,Margin=new Thickness(0,12,0,6)};
        var example=new DockPanel();
        sampleBox.Width=158;Docked(example,sampleBox,Dock.Left);
        var info=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        Add(info,Txt("Mint number    ·    Buff read",13,Mint,true));
        Add(info,Txt("~    Estimated stacks between reads",12,Dim,false,3));
        Add(info,Txt("Each segment is one ember. Gold means full.",12,Gold,false,3));
        Add(example,info);Add(col,example);
        var hold=new Button{Content="Hold to try a volley",Height=34,Foreground=B(Ink),Background=B(Mint),FontWeight=FontWeights.SemiBold,BorderThickness=new Thickness(0)};
        Add(col,hold);
        bool tried=false;
        Action configure=()=>{cfg.Apply(sim);tried=false;dial.Set(Math.Min(5,cfg.Cap),cfg.Cap,Math.Max(0,cfg.Cap-5)*cfg.Cast,cfg.Hover,true,false,false,true);sampleBox.Height=86*cfg.Scale/100;};
        configure();
        if(!testing){
            demoTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(20)};
            demoTimer.Tick+=delegate{
                if(!hold.IsPressed&&!tried)return;
                tried=true;double t=clock.Elapsed.TotalSeconds;sim.Tick(t,hold.IsPressed);
                dial.Display(sim,t);
            };demoTimer.Start();
        }
        Label(col,known?"SAVED FOR THESE LINKS":"MATCH YOUR EQUIPPED SKILL",11);
        var keyRow=new DockPanel{Margin=new Thickness(0,6,0,4)};
        var bind=new ComboBox{Width=150,ItemsSource=Combat.Keys.Keys.ToArray(),SelectedItem=cfg.Bind,Height=27,VerticalContentAlignment=VerticalAlignment.Center};
        bind.SelectionChanged+=delegate{cfg.Bind=(string)bind.SelectedItem;configure();};Docked(keyRow,bind,Dock.Right);
        Add(keyRow,Txt("Cast button",13,White,true));Add(col,keyRow);
        Action<string,double,double,double,double,string,Action<double>> slider=(name,min,max,tick,value,format,set)=>{
            var line=new DockPanel{Height=32};
            var label=Txt(name,13);label.Width=144;Docked(line,label,Dock.Left);
            var result=Txt(value.ToString(format),13,Gold,true);result.Width=61;result.TextAlignment=TextAlignment.Right;Docked(line,result,Dock.Right);
            var input=new Slider{Minimum=min,Maximum=max,TickFrequency=tick,SmallChange=tick,Value=value,IsSnapToTickEnabled=true,VerticalAlignment=VerticalAlignment.Center};
            input.ValueChanged+=delegate{set(input.Value);result.Text=input.Value.ToString(format);configure();};Add(line,input);Add(col,line);
        };
        slider("Maximum embers",1,20,1,cfg.Cap,"0",v=>{cfg.Cap=(int)v;cfg.ManualTiming=true;});
        slider("Embers per cast",1,5,1,cfg.Gain,"0",v=>cfg.Gain=(int)v);
        slider("Cast time",.05,2,.01,cfg.Cast,"0.00' s'",v=>{cfg.Cast=v;cfg.ManualTiming=true;});
        slider("First cast point",10,100,5,100*cfg.First,"0\'%\'",v=>{cfg.First=v/100;cfg.ManualTiming=true;});
        slider("Hover duration",.05,4,.01,cfg.Hover,"0.00' s'",v=>{cfg.Hover=v;cfg.ManualTiming=true;});
        slider("Position from top",54,89,1,cfg.Height,"0'%'",v=>cfg.Height=v);
        slider("Size",65,165,5,cfg.Scale,"0'%'",v=>cfg.Scale=v);
        var idle=new CheckBox{Content="Hide when empty",IsChecked=cfg.Idle,Foreground=B(White),Margin=new Thickness(0,6,0,6)};
        idle.Click+=delegate{cfg.Idle=idle.IsChecked==true;};Add(col,idle);
        var syncBox=new CheckBox{Content="Read Ember stacks once per manual cast press",IsChecked=sync,Foreground=B(White),Margin=new Thickness(0,4,0,6)};
        syncBox.Click+=delegate{sync=syncBox.IsChecked==true;};Add(col,syncBox);
        var speedBox=new CheckBox{Content="Learn cast speed even with manual timing",IsChecked=cfg.LearnSpeed,IsEnabled=sync,Foreground=B(White),Margin=new Thickness(0,3,0,6)};
        speedBox.Click+=delegate{cfg.LearnSpeed=speedBox.IsChecked==true;};Add(col,speedBox);
        syncBox.Click+=delegate{speedBox.IsEnabled=sync;};
        var zoom=new CheckBox{Content="Magnify top-left buffs once per cast press",IsChecked=magnify,Foreground=B(White),Margin=new Thickness(0,3,0,6)};
        zoom.Click+=delegate{magnify=zoom.IsChecked==true;};Add(col,zoom);
        slider("Buff row start",0,75,1,offset,"0'%'",v=>offset=(int)v);
        slider("Buff row height",5,15,1,depth,"0'%'",v=>depth=(int)v);
        Add(col,Txt("Start shifts the crop right. Increase height to see more buffs. The image is magnified locally for 1.6 seconds.",12,Dim,false,2));
        Label(right,"LIVE METER    /    "+Combat.Status(p).ToUpperInvariant(),0);
        if(edit){
            ActionRow(right,"Save and enable meter",()=>{
                if(!cfg.Valid())return;
                if(key!="")p.Calibrations[key]=cfg.Copy();
                p.Calibrations["seed"]=cfg.Copy();p.AuraEnabled=true;p.AuraConfigured=true;p.BuffOnPress=magnify;p.SyncEmbers=sync;p.BuffOffset=offset;p.BuffDepth=depth;
                if(combat!=null)combat.Refresh();Save();status="Aura enabled. Return to PoE 2 to cast.";BarOnly();
            },Gold,Ink);
            var result=Txt(combat==null?"Right mouse  ·  Waiting for PoE 2":combat.LastEvent,12.5,Mint,true,6);
            ActionRow(right,"Test floating counter for 3 seconds",()=>{if(combat!=null)result.Text=combat.Preview(cfg)?"Test shown over this guide. Return to PoE 2 for live casts.":"Could not place test window.";});
            if(p.AuraEnabled)ActionRow(right,"Pause meter",ToggleAura);
            Add(right,result);
            if(combat!=null)Add(right,Txt(p.SyncEmbers?combat.SpeedSummary:"Buff reading off   ·   Estimates only",12,White,true,4));
            if(guideLevel<14&&preview>0)Add(right,Txt("Saved level "+guideLevel+" is below the level 14 switch. Set your current level in Settings for build timing.",12,Gold,true,6));
            AddReferencePicker(right,result);
            Add(right,Txt(cfg.ManualTiming?"Manual values saved. Enable speed learning to tune only the cast interval. Your cap and hover stay fixed.":"Timing uses planned supports and estimated gem level. Change the cast point, duration or cap to set manual timing.",12.5,Dim,false,7));
            ActionRow(right,"Use build timing and reset learned speed",()=>{var c=cfg.Copy();Combat.ApplyBuild(c,key,p.Level);if(key!="")p.Calibrations[key]=c.Copy();p.Calibrations["seed"]=c;Save();if(combat!=null)combat.Refresh(true);RenderPlanner();});
            Add(right,Txt("From empty, hold your cast button. Press Ctrl + Alt + G at 2 or more casts, before full. Repeat on 3 separate holds. Holding alone takes no extra images.",12.5,Gold,false,7));
        }else{
            Add(right,Tile(Txt("Return to your current stage to edit the live meter.",13,Gold,true)));
            ActionRow(right,"Return to current act",()=>PreviewStage(stage));
        }
        Label(right,"BUILD CHECK");
        var gem=guidePlan.skills.FirstOrDefault(g=>g.Label=="Ember Fusillade");
        if(gem!=null)Add(right,Tile(GemLine(gem,false)));
        Add(right,Txt(preview>=8?"Recheck cast time with Considered Casting.":preview==7?"Check Rapid Casting II and Compressed Duration II.":preview>=2?"Compressed Duration I changes the hover time. Check your tooltip.":"Check the effective gem level and projectile count.",13,White,false,8));
        Label(right,"BASE CAP    /    GEM LEVEL");
        Add(right,Tile(Txt("5–10     7 embers         11–15     8 embers\n16–19   9 embers         20         10 embers",12.5,White,true)));
        Label(right,"HOW TO READ IT");
        Add(right,Txt("Mint digits mark a buff read. ~ marks an estimate. Each arc is one ember. HOLD counts down to full. LET GO suggests releasing your cast button. WAIT counts down to the first shot. FIRING counts down the volley.",13,Dim,false,6));
        Add(right,Txt("Settings are shared by stages with identical Ember links. Recheck after changing speed or gem level. Unsaved changes are discarded on leaving.",12,Dim,false,8));
    }
    void RightMouseAura(){
        string key=Combat.Key(stage,p.Level);var c=Combat.Setting(p,key).Copy();c.Bind="Right mouse";
        if(key!="")p.Calibrations[key]=c.Copy();
        p.Calibrations["seed"]=c;p.AuraEnabled=true;p.AuraConfigured=true;
        if(combat!=null)combat.Refresh();Save();BarOnly();
    }
    void ToggleAura(){
        p.AuraConfigured=true;p.AuraEnabled=!p.AuraEnabled;
        if(p.AuraEnabled&&!p.Calibrations.ContainsKey("seed"))p.Calibrations["seed"]=Combat.Setting(p,Combat.Key(stage,p.Level)).Copy();
        if(combat!=null)combat.Refresh();Save();if(bar!=null)bar.UpdateBar();
        if(PanelShown)Render(false);
    }
}
}
