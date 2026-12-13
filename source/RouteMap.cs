using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Globalization;
namespace Ember {
public class RouteMap:FrameworkElement {
    public Site Goal,Step;
    public HashSet<string> LevelTargets;
    readonly HashSet<string> ids,previous;
    Site[] targets;
    bool ascend;
    Point drag;
    double zoom,panX,panY;
    public Action<Site> Inspect;
    Site focus;
    static Brush BrushFor(string hex){
        var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));b.Freeze();return b;
    }
    static readonly Brush Bg=BrushFor("#131211"),Grid=BrushFor("#382D23"),Dim=BrushFor("#74614A"),Mint=BrushFor("#62EFD0"),Ice=BrushFor("#82ACEC"),Gold=BrushFor("#FFC281"),Red=BrushFor("#F28A82");
    static readonly Pen Minor=new Pen(Grid,1),Fresh=new Pen(Mint,2.4),Old=new Pen(Ice,2),Refund=new Pen(Red,1.3){DashStyle=DashStyles.Dash};
    static RouteMap(){Minor.Freeze();Fresh.Freeze();Old.Freeze();Refund.Freeze();}
    static readonly Typeface face=new Typeface("Segoe UI Semibold");
    readonly Dictionary<string,FormattedText> labels=new Dictionary<string,FormattedText>();
    double labelDpi;
    public RouteMap(IEnumerable<string> active,IEnumerable<string> prior,bool asc){
        ids=new HashSet<string>(active);previous=new HashSet<string>(prior);ascend=asc;
        targets=ids.Select(i=>Vision.ById[i]).Where(s=>IsAsc(s)==asc).ToArray();
        ClipToBounds=true;Cursor=Cursors.Hand;Focusable=true;
        SizeChanged+=delegate{Fit();};
        MouseWheel+=(o,e)=>{
            var point=e.GetPosition(this);
            double z=Math.Max(.009,Math.Min(1.3,zoom*(e.Delta>0?1.2:.833333)));
            if(zoom>0){panX=point.X+(panX-point.X)*z/zoom;panY=point.Y+(panY-point.Y)*z/zoom;}
            zoom=z;InvalidateVisual();e.Handled=true;
        };
        MouseLeftButtonDown+=(o,e)=>{drag=e.GetPosition(this);CaptureMouse();};
        MouseLeftButtonUp+=(o,e)=>{ReleaseMouseCapture();};
        MouseMove+=(o,e)=>{
            var p=e.GetPosition(this);
            if(IsMouseCaptured){panX+=p.X-drag.X;panY+=p.Y-drag.Y;drag=p;InvalidateVisual();return;}
            var pick=Vision.World.Where(s=>IsAsc(s)==ascend&&Math.Abs(s.X*zoom+panX-p.X)<11&&Math.Abs(s.Y*zoom+panY-p.Y)<11)
                .OrderBy(t=>(At(t)-p).Length-(ids.Contains(t.Id)?4:0)).FirstOrDefault();
            if(pick!=null&&pick!=focus){focus=pick;if(Inspect!=null)Inspect(pick);InvalidateVisual();}
        };
    }
    static bool IsAsc(Site s){return s.Id.StartsWith("Ascendancy",StringComparison.Ordinal);}
    public void FocusOn(Site s){
        focus=s;zoom=Math.Max(zoom,.145);
        panX=ActualWidth/2-s.X*zoom;panY=ActualHeight/2-s.Y*zoom;
        if(Inspect!=null)Inspect(s);InvalidateVisual();
    }
    public void Fit(){
        focus=null;
        if(targets.Length==0)return;
        double l=targets.Min(s=>s.X),r=targets.Max(s=>s.X),t=targets.Min(s=>s.Y),b=targets.Max(s=>s.Y);
        if(!IsHitTestVisible){
            zoom=Math.Min((ActualWidth-40)/Math.Max(200,r-l),(ActualHeight-25)/Math.Max(200,b-t));
            panX=ActualWidth/2-(l+r)*zoom/2;panY=ActualHeight/2-(b+t)*zoom/2;InvalidateVisual();return;
        }
        zoom=Math.Max(.009,Math.Min((ActualWidth-52)/Math.Max(680,r-l),(ActualHeight-72)/Math.Max(740,b-t)));
        panX=ActualWidth/2-(l+r)*zoom/2;panY=ActualHeight/2-(b+t)*zoom/2;InvalidateVisual();
    }
    Point At(Site s){return new Point(panX+s.X*zoom,panY+s.Y*zoom);}
    FormattedText Words(string s,Brush color,double size){
        double dpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
        if(dpi!=labelDpi){labels.Clear();labelDpi=dpi;}
        string key=(color==Gold?"G":color==Ice?"I":"M")+s;FormattedText t;
        if(!labels.TryGetValue(key,out t))labels[key]=t=new FormattedText(s,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,size,color,dpi);
        return t;
    }
    protected override void OnRender(DrawingContext dc){
        base.OnRender(dc);var area=new Rect(0,0,ActualWidth,ActualHeight);dc.DrawRectangle(Bg,null,area);
        if(targets.Length==0){dc.DrawText(Words("No targets in this view",Ice,15),new Point(24,30));return;}
        if(!IsHitTestVisible){
            foreach(var s in targets)foreach(string edge in s.Links)if(ids.Contains(edge))
                dc.DrawLine(previous.Contains(s.Id)&&previous.Contains(edge)?Old:Fresh,At(s),At(Vision.ById[edge]));
            foreach(var s in targets)dc.DrawEllipse(previous.Contains(s.Id)?Ice:Mint,null,At(s),s.Rank>1?4:2,s.Rank>1?4:2);
            if(Goal!=null){dc.DrawEllipse(Gold,new Pen(Bg,1),At(Goal),5,5);dc.DrawEllipse(null,new Pen(Gold,2),At(Goal),9,9);}
            return;
        }
        if(zoom<=0)Fit();
        var visible=Vision.World.Where(s=>IsAsc(s)==ascend&&area.Contains(At(s))).ToList();
        foreach(var s in visible)foreach(var id in s.Links){
            Site other;if(!Vision.ById.TryGetValue(id,out other)||IsAsc(other)!=ascend||other.Skill<s.Skill&&area.Contains(At(other)))continue;
            dc.DrawLine(Minor,At(s),At(other));
        }
        foreach(var s in visible)if(!ids.Contains(s.Id)&&!previous.Contains(s.Id))dc.DrawEllipse(Dim,null,At(s),s.Rank==1?1.8:3,s.Rank==1?1.8:3);
        foreach(var s in visible.Where(t=>ids.Contains(t.Id)||previous.Contains(t.Id))){
            foreach(var id in s.Links){
                Site other;if(!Vision.ById.TryGetValue(id,out other)||IsAsc(other)!=ascend)continue;
                bool kept=previous.Contains(s.Id)&&previous.Contains(id);
                if(ids.Contains(s.Id)&&ids.Contains(id))dc.DrawLine(LevelTargets!=null?(LevelTargets.Contains(s.Id)&&LevelTargets.Contains(id)?Fresh:Minor):kept?Old:Fresh,At(s),At(other));
                else if(kept)dc.DrawLine(Refund,At(s),At(other));
            }
        }
        var tags=new List<Rect>();
        foreach(var s in visible.Where(t=>ids.Contains(t.Id)||previous.Contains(t.Id)).OrderBy(t=>t.Rank)){
            var p=At(s);Brush color=!ids.Contains(s.Id)?Red:LevelTargets!=null?(LevelTargets.Contains(s.Id)?Mint:Dim):previous.Contains(s.Id)?Ice:Mint;
            double radius=(s.Rank==1?4:s.Rank==2?7:9)*Math.Min(1.15,Math.Max(.64,zoom*14));
            dc.DrawEllipse(Bg,new Pen(color,1.65),p,radius,radius);
            if(color==Dim)continue;
            var art=IconLibrary.Source("Passive-"+s.Id);
            if(art==null&&zoom>.048)IconLibrary.Request("Passive-"+s.Id,InvalidateVisual);
            if(art!=null&&zoom>.048){
                double d=Math.Min(s.Rank>1?25:17,zoom*160);
                dc.DrawEllipse(Bg,new Pen(color,1.5),p,d*.52,d*.52);
                dc.DrawImage(art,new Rect(p.X-d/2,p.Y-d/2,d,d));
                dc.DrawEllipse(null,new Pen(color,1.25),p,d*.52,d*.52);
            }else if(s.Rank>1)dc.DrawEllipse(color,null,p,radius*.48,radius*.48);
        }
        if(Step!=null){dc.DrawEllipse(null,new Pen(Gold,2.4),At(Step),zoom>.10?15:10,zoom>.10?15:10);if(zoom<=.048)dc.DrawEllipse(Gold,null,At(Step),5,5);}
        if(Goal!=null)dc.DrawEllipse(null,new Pen(Gold,2.4),At(Goal),12,12);
        foreach(var s in targets.Where(t=>t.Rank>1&&(LevelTargets==null||LevelTargets.Contains(t.Id))).OrderByDescending(t=>t==Goal?2:!previous.Contains(t.Id)?1:0)){
            var p=At(s);if(!area.Contains(p))continue;
            var text=Words(s==Goal?"★ "+s.Name:s.Name,s==Goal?Gold:LevelTargets==null&&previous.Contains(s.Id)?Ice:Mint,12.5);
            foreach(double dx in new[]{13.0,-(text.Width+24)}){
                var rect=new Rect(p.X+dx,p.Y-11,text.Width+12,22);
                if(!area.Contains(rect)||tags.Any(t=>t.IntersectsWith(rect)))continue;
                if(targets.Any(t=>t!=s&&rect.Contains(At(t))))continue;
                tags.Add(rect);dc.DrawRoundedRectangle(Bg,null,rect,5,5);
                dc.DrawText(text,new Point(rect.X+6,rect.Y+2));break;
            }
        }
        if(focus!=null&&focus!=Goal)dc.DrawEllipse(null,new Pen(Brushes.White,1.5),At(focus),11,11);
    }
}
}
