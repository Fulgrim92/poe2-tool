using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Ember {
public partial class Progress {
    public bool ShadowMenus;
    public string MarketLeague="Standard";
    public int MarketBudget;
}
internal sealed class MenuKeys {
    int prior=-1;
    public void Reset(){prior=-1;}
    // One edge, even if a key repeats while the game finishes opening a menu.
    public string Next(int mask,bool control,bool other){
        int pressed=prior<0?0:mask&~prior;prior=mask;
        if((pressed&16)!=0)return "Cancel";
        if(other||pressed==0||(mask&(mask-1))!=0)return null;
        if(control)return pressed==8?"Vendor":null;
        return pressed==1?"Tree":pressed==2?"Skills":pressed==4?"Inventory":null;
    }
    public static bool Matches(string requested,Frame f){
        if(requested==null)return true;
        if(requested=="Tree")return f.Panel==null&&(f.TreeTitle||f.Fit!=null&&f.Fit.Votes>=10&&f.Nodes.Count>=2);
        if(f.Panel==null)return false;
        if(requested=="Vendor")return f.Panel.ShopSearch;
        if(requested=="Skills")return f.Panel.Kind=="Skills"||f.Panel.Kind=="Gemcutting";
        return requested=="Inventory"&&f.Panel.Inventory;
    }
}
public partial class Overlay {
    [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
    static bool Down(int key){return (GetAsyncKeyState(key)&0x8000)!=0;}
    readonly MenuKeys menuKeys=new MenuKeys();
    readonly DispatcherTimer watchMenu=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(24)};
    IntPtr menuWindow;
    bool typing,enterHeld,menuGame;
    string pendingMenu;
    DateTime inspectAfter;
    void WatchStart(){
        watchMenu.Stop();watchMenu.Tick-=WatchTick;
        menuWindow=IntPtr.Zero;pendingMenu=null;menuKeys.Reset();typing=enterHeld=false;
        if(testing||Silent||!p.ShadowMenus&&!p.TreeOnP)return;
        watchMenu.Tick+=WatchTick;watchMenu.Start();
    }
    void ToggleTree(){
        p.TreeOnP=!p.TreeOnP;WatchStart();
        if(follow!=null)follow.Reset();Save();if(PanelShown)Render(true);
    }
    void ToggleShadow(){
        p.ShadowMenus=!p.ShadowMenus;WatchStart();
        if(follow!=null)follow.Reset();
        Save();if(PanelShown)Render(true);
    }
    void WatchTick(object sender,EventArgs args){
        var w=Scanner.GetForegroundWindow();
        if(barHidden||PlannerOpen||editor!=null||bar==null||w==IntPtr.Zero){
            menuWindow=IntPtr.Zero;pendingMenu=null;menuKeys.Reset();return;
        }
        if(w!=menuWindow){
            menuWindow=w;menuGame=Scanner.IsGame(w);menuKeys.Reset();pendingMenu=null;typing=false;enterHeld=Down(13);}
        if(!menuGame)return;
        int keys=(p.TreeOnP&&Down(80)?1:0)|(p.ShadowMenus&&Down(71)?2:0)|(p.ShadowMenus&&Down(73)?4:0)|(p.ShadowMenus&&Down(70)?8:0)|(Down(27)?16:0);
        bool enter=Down(13);
        if(enter&&!enterHeld){
            typing=!typing;pendingMenu=null;
            if(follow.Active)follow.Reset();
        }
        enterHeld=enter;
        if((keys&16)!=0)typing=false;
        if(typing){menuKeys.Reset();return;}
        string request=menuKeys.Next(keys,Down(17),Down(18)||Down(16)||Down(91)||Down(92));
        if(request!=null){
            pendingMenu=null;
            if(request=="Cancel"){if(follow.Active)follow.Reset();return;}
            if(p.AuraEnabled){
                string bind=Combat.Setting(p,Combat.Key(stage,p.Level)).Bind;
                if(bind.Length==1&&"PGIF".IndexOf(bind,StringComparison.Ordinal)>=0&&Down((int)bind[0]))return;
            }
            follow.Reset(request=="Vendor");pendingMenu=request;
            inspectAfter=DateTime.UtcNow.AddMilliseconds(request=="Vendor"?160:360);
        }
        if(pendingMenu!=null&&DateTime.UtcNow>=inspectAfter){
            var action=pendingMenu;pendingMenu=null;
            if((DateTime.UtcNow-inspectAfter).TotalSeconds<.45)follow.Inspect(action);
        }
    }
    internal static string QuoteSearch(string pattern){return "\""+pattern+"\"";}
    internal static string[] VendorPatterns(int stage,int level){
        var caster=stage==0||level<14?"spell skills|lightning spell|spell damage|cast speed":"spell skills|fire skills|spell damage|cast speed";
        return new[]{caster,"movement speed|maximum life|resistance",stage>=8?"maximum mana|mana regen|spirit|energy shield":"energy shield|maximum mana|resistance"}.Select(QuoteSearch).ToArray();
    }
    internal static FrameworkElement VendorBody(int stage,int level,bool paste,Action<string> choose,Action dismiss){
        var stack=new StackPanel();
        var header=new DockPanel();
        Docked(header,Btn("×",dismiss,24,Card,Dim,"Dismiss",21),Dock.Right);
        Add(header,Txt(paste?"VENDOR   ◆   PASTE INTO FOCUSED SEARCH":"VENDOR   ◆   COPY A SEARCH",11,Gold,true));
        Add(stack,header);
        var line=new System.Windows.Controls.Primitives.UniformGrid{Columns=3,Margin=new Thickness(0,6,0,0)};
        var patterns=VendorPatterns(stage,level);
        int best=stage>=6?2:0;
        foreach(int i in new[]{best,1,2-best}){
            string entry=patterns[i];
            string title=i==0?(stage==0||level<14?"Spark":"Fire spells"):i==1?"Speed · Life":stage>=8?"Mana · Spirit":"ES · Mana";
            bool pressed=false;
            var btn=Btn((i==best?"★  ":"")+title,()=>{if(pressed)choose(entry);pressed=false;},0,i==best?Gold:Soft,i==best?Ink:White,entry,28);
            btn.PreviewMouseLeftButtonDown+=delegate{pressed=true;};
            btn.MouseLeave+=delegate{pressed=false;};
            btn.Margin=new Thickness(2,0,2,0);Add(line,btn);
        }
        Add(stack,line);
        Add(stack,Txt(paste?"Check the search cursor first. One click replaces the clipboard.":"Ctrl + F in the shop opens the paste strip with menu help on.",11,Dim,false,5));
        return Tile(stack,"#B38B4D",10,0);
    }
    internal sealed class SearchStrip:Window {
        [DllImport("user32.dll")] static extern uint SendInput(uint count,Input[] inputs,int size);
        [StructLayout(LayoutKind.Sequential)]struct KeyInput { public ushort Key,Scan; public uint Flags,Time; public UIntPtr Extra; }
        // Windows x64 INPUT contains a 32-byte union at offset 8.
        [StructLayout(LayoutKind.Explicit,Size=40)]struct Input {
            [FieldOffset(0)]public uint Type;
            [FieldOffset(8)]public KeyInput Keyboard;
        }
        static Input Stroke(ushort key,bool up){return new Input{Type=1,Keyboard=new KeyInput{Key=key,Flags=up?2u:0}};}
        internal static bool CopyHoveredOnce(IntPtr game){
            // Preserve the user's held modifiers. PoE can include advanced rolls with Alt.
            if(game==IntPtr.Zero||Down(67)||Down(16)||Down(91)||Down(92))return false;
            var inputs=Down(17)?new[]{Stroke(67,false),Stroke(67,true)}:
                new[]{Stroke(17,false),Stroke(67,false),Stroke(67,true),Stroke(17,true)};
            if(Scanner.GetForegroundWindow()!=game)return false;
            return SendInput((uint)inputs.Length,inputs,Marshal.SizeOf(typeof(Input)))==inputs.Length;
        }
        static bool PasteOnce(IntPtr game){
            if(game==IntPtr.Zero||Scanner.GetForegroundWindow()!=game||!Scanner.IsGame(game)||Down(17)||Down(18)||Down(16)||Down(91)||Down(92)||Down(86))return false;
            var inputs=new[]{Stroke(17,false),Stroke(86,false),Stroke(86,true),Stroke(17,true)};
            return SendInput(4,inputs,Marshal.SizeOf(typeof(Input)))==4;
        }
        public SearchStrip(){
            Title="Ember Guide • Vendor";WindowStyle=WindowStyle.None;AllowsTransparency=true;
            ResizeMode=ResizeMode.NoResize;ShowActivated=false;Focusable=false;ShowInTaskbar=false;
            Topmost=true;Background=Brushes.Transparent;Width=355;SizeToContent=SizeToContent.Height;
            SourceInitialized+=delegate{
                var h=new WindowInteropHelper(this).Handle;
                SetLong(h,-20,GetLong(h,-20)|0x08000080);Scanner.SetWindowDisplayAffinity(h,0x11);
                HwndSource.FromHwnd(h).AddHook(KeepGameFocus);
            };
        }
        IntPtr KeepGameFocus(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled){
            if(msg==0x21){handled=true;return new IntPtr(3);}return IntPtr.Zero;
        }
        public void Present(Frame f,int stage,bool paste,Func<bool> valid,Action close){
            if(!f.Panel.ShopSearch)return;
            var h=new WindowInteropHelper(this).EnsureHandle();
            double dpi=HwndSource.FromHwnd(h).CompositionTarget.TransformToDevice.M11;
            Left=(f.X+f.Width*.5)/dpi-Width/2;Top=(f.Y+f.Height*.125)/dpi;
            bool used=false;
            Content=VendorBody(stage,f.Level,paste,pattern=>{
                if(used||!valid()||!Scanner.IsGame(f.Game)||Down(27)){close();return;}
                used=true;
                try{
                    Clipboard.SetText(pattern);
                    if(paste&&valid())PasteOnce(f.Game);
                }catch{}finally{close();}
            },close);
            Show();
        }
    }
}
public static class ShadowRoute {
    public static List<string> Steps(Frame f,int stage){
        var path=new List<string>();
        var plan=new HashSet<string>(Plan.All[stage].passives.Where(a=>a.weapon_set==0).Select(a=>a.id));
        var pending=new HashSet<string>(f.Nodes.Where(x=>!x.Value.Gold&&plan.Contains(x.Key)&&Vision.ById[x.Key].Rank!=3).Select(x=>x.Key));
        var current=f.Choice;
        if(current==null||!pending.Contains(current.Id))return path;
        path.Add(current.Id);pending.Remove(current.Id);
        // Keep a connected path toward the best reachable notable. Never jump across unseen nodes.
        var queue=new Queue<List<string>>();queue.Enqueue(path);
        double value=double.NegativeInfinity;
        while(queue.Count>0){
            var leg=queue.Dequeue();var last=Vision.ById[leg.Last()];
            if(leg.Count>=8||leg.Count>1&&last.Rank>=2)continue;
            foreach(string id in last.Links){
                if(!pending.Remove(id))continue;
                var next=new List<string>(leg){id};queue.Enqueue(next);
                double score=Priority.NodeScore(Vision.ById[id],stage)-12*next.Count;
                if(score>value){value=score;path=next;}
            }
        }
        return path.Take(3).ToList();
    }
}
}
