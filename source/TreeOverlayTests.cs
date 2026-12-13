using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Ember {
internal static class TreeOverlayTests {
    public static void Run(Action<bool,string> expect){
        expect(Overlay.BarTarget(3,false)==89&&Overlay.BarTarget(3,true)==3,"passive inspection vs full planner");
        expect(Overlay.BarTarget(12,true)==9&&Overlay.BarTarget(12,false)==12,"shop shortcut preserved");
        var layer=new GuideLayer();
        expect(!layer.IsHitTestVisible&&!layer.Surface.IsHitTestVisible&&layer.AllowsTransparency&&
            !layer.Focusable&&!layer.ShowActivated&&layer.Background==Brushes.Transparent,"nonactivating tree layer");
        var route=LevelRoute.For(new Progress(),0,8,true);
        var f=new Frame{Width=1200,Height=720,Route=route,Level=8};
        foreach(double dpi in new[]{1.0,1.25,1.5,2.0}){
            f.Ratio=dpi==1?1:.5;
            f.FreePoints=3;
            f.Nodes.Clear();
            for(int i=0;i<7;i++)f.Nodes[route.Order[i]]=new Spot{
                X=(150+140*i)*f.Ratio,Y=(340+(i%2)*70)*f.Ratio,R=20*f.Ratio,Gold=i<4};
            f.Choice=route.PickVisible(f);
            expect(route.Steps.Count==3,"three visible recommendations");
            layer.Draw(f,0,dpi);
            var canvas=layer.Surface;
            var size=new Size(f.Width/dpi,f.Height/dpi);
            canvas.Measure(size);canvas.Arrange(new Rect(size));canvas.UpdateLayout();
            var img=new RenderTargetBitmap(f.Width,f.Height,dpi*96,dpi*96,PixelFormats.Pbgra32);
            img.Render(canvas);
            var pixels=new byte[f.Width*f.Height*4];img.CopyPixels(pixels,f.Width*4,0);
            Func<int,int,int> alpha=(x,y)=>pixels[(y*f.Width+x)*4+3];
            int ink=0;
            for(int i=3;i<pixels.Length;i+=4)if(pixels[i]>0)ink++;
            Console.WriteLine("Tree "+dpi+" ink pixels "+ink);
            expect(ink>350&&ink<f.Width*f.Height*.03,"sparse tree overlay at "+dpi+" ink "+ink);
            foreach(string id in route.Steps){
                var node=f.Nodes[id];
                int x=(int)(node.X/f.Ratio),y=(int)(node.Y/f.Ratio);
                bool clear=true;
                for(int i=-12;i<=12;i++)for(int j=-12;j<=12;j++)clear&=alpha(x+i,y+j)==0;
                expect(clear&&Enumerable.Range(20,18).Any(d=>alpha(x+d,y)>80),"clear node and correctly scaled ring at "+dpi);
            }
            f.FreePoints=0;f.Choice=route.PickVisible(f);layer.Draw(f,0,dpi);
            expect(!canvas.Children.OfType<Ellipse>().Any()&&canvas.Children.OfType<Border>().Count()==1,"no stale route on zero points");
        }
        layer.Close();
    }
}
}
