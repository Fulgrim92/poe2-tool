using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Ember {
public partial class GuideLayer {
    static readonly Brush Sun=ColorOf("#FFF3BC"),GoldEdge=ColorOf("#FFB73D"),
        FadeGold=ColorOf("#E8FFD08D"),InkTree=ColorOf("#CF100E0D");

    void TraceEdge(Spot a,Spot b,double unit,Brush color){
        var delta=new Vector(b.X-a.X,b.Y-a.Y);
        double length=delta.Length*unit;
        double start=a.R*unit+7,end=b.R*unit+7;
        if(length<=start+end||length>9*unit*(a.R+b.R))return;
        delta.Normalize();
        var p=new Point(a.X*unit,a.Y*unit)+delta*start;
        var q=new Point(b.X*unit,b.Y*unit)-delta*end;
        Put(new Line{X1=p.X,Y1=p.Y,X2=q.X,Y2=q.Y,Stroke=color,
            StrokeThickness=2,StrokeDashArray=new DoubleCollection{2,2},StrokeDashCap=PenLineCap.Round},0,0);
    }
    void TargetRing(Spot spot,double unit,bool next){
        double x=spot.X*unit,y=spot.Y*unit,r=spot.R*unit+5;
        Ring(x,y,r+1.5,Shadow,next?5:4);
        Ring(x,y,r,next?GoldEdge:FadeGold,next?2.8:1.6);
        if(!next)return;
        Ring(x,y,r+4,Sun,1.3);
        foreach(var v in new[]{new Vector(0,-1),new Vector(1,0),new Vector(0,1),new Vector(-1,0)}){
            var p=new Point(x,y)+v*(r+4);
            var side=new Vector(-v.Y,v.X)*3.5;
            Put(new Polygon{Points=new PointCollection{p-v*3,p+side,p+v*6,p-side},
                Stroke=Shadow,StrokeThickness=1,Fill=Sun},0,0);
        }
    }
    static Border TreeTag(string text,bool next,bool number){
        return new Border{
            BorderBrush=next?Sun:FadeGold,BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(number?13:4),Background=number&&next?GoldEdge:InkTree,
            MinWidth=number?23:0,MinHeight=number?23:0,Padding=new Thickness(number?3:9,2,number?3:9,3),
            Child=new TextBlock{Text=text,Foreground=number&&next?Shadow:next?Sun:Amber,
                FontSize=next?14:13,FontWeight=FontWeights.Bold,VerticalAlignment=VerticalAlignment.Center,
                HorizontalAlignment=HorizontalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis}};
    }
    // Reserve the entire visible node footprint, including passives outside this build.
    static Rect Footprint(Spot node,double unit,double padding){
        double r=node.R*unit+padding;
        return new Rect(node.X*unit-r,node.Y*unit-r,2*r,2*r);
    }
    bool NearNode(Border tag,Spot node,double unit,Rect view,List<Rect> occupied,bool number){
        tag.Measure(new Size(Math.Min(280,view.Width),50));
        double w=tag.DesiredSize.Width,h=tag.DesiredSize.Height;
        var center=new Point(node.X*unit,node.Y*unit);
        double r=node.R*unit+12;
        // Tuck the number beside its ring. Reserve more room for the name.
        foreach(bool tucked in number?new[]{true,false}:new[]{false})
        foreach(int octant in number?new[]{5,7,3,1,6,2,4,0}:new[]{4,0,6,2,5,7,3,1}){
            double t=octant*Math.PI/4;
            double x=Math.Cos(t),y=Math.Sin(t);
            var p=center+new Vector(Math.Round(x),Math.Round(y))*r;
            var bounds=new Rect(Math.Round(p.X+(x>.5?0:x<-.5?-w:-w/2)),
                Math.Round(p.Y+(y>.5?0:y<-.5?-h:-h/2)),w,h);
            if(tucked){
                var badge=center+new Vector(x,y)*(r+(tag.Background==GoldEdge?8:4));
                bounds=new Rect(Math.Round(badge.X-w/2),Math.Round(badge.Y-h/2),w,h);
            }
            if(!view.Contains(bounds)||occupied.Any(a=>!(number&&a.Contains(center))&&a.IntersectsWith(bounds)))continue;
            if(!tucked){
                var tip=new Point(Math.Max(bounds.Left,Math.Min(center.X,bounds.Right)),
                                  Math.Max(bounds.Top,Math.Min(center.Y,bounds.Bottom)));
                var direction=tip-center;
                direction.Normalize();
                var start=center+direction*(node.R*unit+9);
                Put(new Line{X1=start.X,Y1=start.Y,X2=tip.X,Y2=tip.Y,
                    Stroke=FadeGold,StrokeThickness=1.2},0,0);
            }
            Put(tag,bounds.X,bounds.Y);
            bounds.Inflate(2,2);occupied.Add(bounds);
            return true;
        }
        return false;
    }
    void TreeHint(string text,Rect view,List<Rect> occupied){
        var hint=TreeTag(text,true,false);
        hint.Measure(new Size(view.Width,60));
        double w=hint.DesiredSize.Width,h=hint.DesiredSize.Height;
        double left=view.X+(view.Width-w)*.5;
        foreach(double y in new[]{view.Bottom-h-25,view.Y+26,view.Bottom-h-62,view.Y+63}){
            var rect=new Rect(left,y,w,h);
            if(!view.Contains(rect)||occupied.Any(a=>a.IntersectsWith(rect)))continue;
            Put(hint,left,y);return;
        }
    }
    void DrawTreeOverlay(Frame f,double dpi){
        var route=f.Route;
        if(route==null||f.Ratio<=0||dpi<=0)return;
        double unit=1/(f.Ratio*dpi);
        var view=new Rect(5,5,Math.Max(0,f.Width/dpi-10),Math.Max(0,f.Height/dpi-10));
        var avoid=new List<Rect>();
        string level="Lv "+route.Level+"    ·    ";
        if(f.TreeMessage!=null||route.Steps.Count==0){
            TreeHint(level+(f.TreeMessage??route.Hint)+"    ·    Ctrl + Alt + T",view,avoid);
            return;
        }
        var steps=route.Steps;
        var first=f.Nodes[steps[0]];
        var source=Vision.ById[steps[0]].Links.Where(id=>f.Nodes.ContainsKey(id)&&f.Nodes[id].Gold)
            .Select(id=>f.Nodes[id]).OrderBy(s=>Math.Pow(s.X-first.X,2)+Math.Pow(s.Y-first.Y,2)).FirstOrDefault();
        if(source!=null)TraceEdge(source,first,unit,Cyan);
        if(f.Detected!=null)avoid.AddRange(f.Detected.Select(s=>Footprint(s,unit,2)));
        avoid.AddRange(f.Nodes.Values.Select(s=>Footprint(s,unit,3)));
        for(int i=0;i<steps.Count;i++){
            var node=f.Nodes[steps[i]];
            if(i>0)TraceEdge(f.Nodes[steps[i-1]],node,unit,FadeGold);
            avoid.Add(Footprint(node,unit,i==0?8:5));
        }
        string name=route.Describe(steps[0]);
        bool named=NearNode(TreeTag(name,true,false),first,unit,view,avoid,false);
        for(int i=0;i<steps.Count;i++){
            var node=f.Nodes[steps[i]];
            TargetRing(node,unit,i==0);
            NearNode(TreeTag((i+1).ToString(),i==0,true),node,unit,view,avoid,true);
        }
        if(!named)TreeHint("Next    "+name,view,steps.Select(id=>Footprint(f.Nodes[id],unit,14)).ToList());
    }
}
}
