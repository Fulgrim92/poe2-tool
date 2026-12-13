using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;

namespace Ember {
public partial class Overlay {
    static readonly FontFamily Inscription=new FontFamily("Georgia");
    static LinearGradientBrush Patina(string a,string b,double angle){
        var brush=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(a),(Color)ColorConverter.ConvertFromString(b),angle);brush.Freeze();return brush;
    }
    static readonly Brush Antique=Patina("#F9DDA1","#AF7740",87);
    static readonly Brush Recess=Patina("#31291F","#1B1816",88);
    static readonly Brush PageWash=Patina("#211B16","#0F1011",65);
    static readonly Brush Hearth=Patina("#49301F","#1D1917",10);
    sealed class InlaidBorder:Border {
        static Pen Stroke(string color,double thickness){var p=new Pen(B(color),thickness);p.Freeze();return p;}
        static readonly Pen GoldEdge=Stroke("#BC8D50",1),Deep=Stroke("#5D462F",1);
        public bool Framed;
        protected override void OnRender(DrawingContext dc){
            base.OnRender(dc);
            if(!Framed||ActualWidth<100||ActualHeight<54)return;
            double w=ActualWidth,h=ActualHeight;
            dc.DrawRectangle(null,Deep,new Rect(4.5,4.5,w-9,h-9));
            for(int i=0;i<4;i++){
                double x=i%2==0?.5:w-.5,y=i<2?.5:h-.5,a=i%2==0?1:-1,b=i<2?1:-1;
                dc.DrawLine(GoldEdge,new Point(x+27*a,y),new Point(x+7*a,y));
                dc.DrawLine(GoldEdge,new Point(x+7*a,y),new Point(x,y+7*b));
                dc.DrawLine(GoldEdge,new Point(x,y+7*b),new Point(x,y+27*b));
                dc.DrawLine(GoldEdge,new Point(x+12*a,y+4*b),new Point(x+4*a,y+12*b));
                dc.DrawEllipse(B("#CD9857"),null,new Point(x+4.5*a,y+4.5*b),2,2);
            }
            double m=Math.Floor(w/2)+.5;
            dc.DrawLine(GoldEdge,new Point(m-60,4.5),new Point(m-8,4.5));
            dc.DrawLine(GoldEdge,new Point(m+60,4.5),new Point(m+8,4.5));
            dc.DrawLine(GoldEdge,new Point(m-7,1),new Point(m,8));
            dc.DrawLine(GoldEdge,new Point(m+7,1),new Point(m,8));
            dc.DrawEllipse(B("#EDB86A"),null,new Point(m,3),2,2);
        }
    }
    static void FramePage(Border page){
        page.Background=PageWash;page.BorderBrush=Antique;page.CornerRadius=new CornerRadius(1);
        page.BorderThickness=new Thickness(1);((InlaidBorder)page).Framed=true;
    }
}
}
