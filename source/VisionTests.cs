using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.IO;
using System.Diagnostics;
namespace Ember {
class VisionTests {
    public static void Run(string dir){
        var watch=new Stopwatch();
        for(int i=0;i<6;i++){
            int stage=new[]{0,0,1,3,7,9}[i];
            var v=new Vision(stage);
            var z=new[]{.155,.24,.086,.125,.11,.14}[i];
            int cx=new[]{-345,-100,-1050,2500,-3200,-4900}[i];
            int cy=new[]{-3380,-3050,-7100,-8130,-6100,-8800}[i];
            var a=new Alignment{Scale=z,X=553-z*cx,Y=315-z*cy};
            using(var bmp=new Bitmap(1100,630)){
                var rand=new Random(8+i);
                using(var g=Graphics.FromImage(bmp)){
                    g.Clear(Color.FromArgb(17,21,24));
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    for(int j=0;j<120;j++)g.DrawLine(Pens.DarkSlateGray,rand.Next(1100),rand.Next(630),rand.Next(1100),rand.Next(630));
                    foreach(var n in Vision.World){
                        float x=(float)a.Px(n),y=(float)a.Py(n);
                        if(x<0||y<0||x>=1100||y>=630||rand.Next(100)<14&&!Plan.All[stage].Ids.Contains(n.Id))continue;
                        float r=(float)(z*(n.Rank==1?52:82));
                        g.FillEllipse(Brushes.Black,x-r,y-r,2*r,2*r);
                        using(var pen=new Pen(rand.Next(6)==0?Color.Gold:Color.FromArgb(112,90,68),Math.Max(1.3f,r*.18f)))g.DrawEllipse(pen,x-r,y-r,r*2,r*2);
                        g.DrawLine(Pens.Gray,x-r*.45f,y-r*.25f,x+r*.55f,y+r*.25f);
                    }
                }
                watch.Restart();var spots=v.Find(bmp);var res=v.Match(spots,null);watch.Stop();
                Console.WriteLine("View "+i+" | "+spots.Count+" circles | "+watch.ElapsedMilliseconds+" ms | "+(res==null?"no match":res.Votes+" aligned at "+res.Scale.ToString("0.0000")+" dx "+(res.X-a.X).ToString("0.0")+" dy "+(res.Y-a.Y).ToString("0.0")));
                if(res==null||Math.Abs(res.Scale-z)>.002||Math.Abs(res.Px(new Site{X=cx})-553)>3||Math.Abs(res.Py(new Site{Y=cy})-315)>3)throw new Exception("Test alignment "+i);
                if(v.Match(spots,res)==null)throw new Exception("Tracking");
                if(i==1){
                    var frame=new Frame{Width=1100,Height=630,Fit=res,Ratio=1,Detected=spots};
                    foreach(var id in Plan.All[stage].Ids){
                        var spot=v.Hit(res,Vision.ById[id]);
                        if(spot!=null){spot.Gold=Vision.ById[id].Y>-2700;frame.Nodes[id]=spot;}
                    }
                    if(frame.Nodes.Count<6)throw new Exception("Missing markers");
                    frame.Level=8;frame.Route=LevelRoute.For(new Progress(),stage,frame.Level,true);
                    frame.Choice=frame.Route.PickVisible(frame);
                    var layer=new GuideLayer();
                    layer.Draw(frame,stage,1);
                    var surface=layer.Surface;
                    var tags=surface.Children.OfType<System.Windows.Controls.Border>()
                        .Select(b=>((System.Windows.Controls.TextBlock)b.Child).Text).ToArray();
                    if(!new[]{"1","2","3"}.All(tags.Contains))throw new Exception("Missing step in simulated cluster: "+string.Join(",",tags));
                    var bg=new System.Windows.Controls.Canvas{Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(14,22,32))};
                    foreach(var n in Vision.World){
                        double x=a.Px(n),y=a.Py(n);
                        if(x<0||y<0||x>=1100||y>=630)continue;
                        double radius=z*(n.Rank==1?52:82);
                        bool taken=frame.Nodes.ContainsKey(n.Id)&&frame.Nodes[n.Id].Gold;
                        var circle=new System.Windows.Shapes.Ellipse{Width=radius*2,Height=radius*2,Stroke=taken?System.Windows.Media.Brushes.Gold:System.Windows.Media.Brushes.SlateGray,StrokeThickness=taken?3:1.5,Fill=System.Windows.Media.Brushes.DarkSlateGray};
                        System.Windows.Controls.Canvas.SetLeft(circle,x-radius);System.Windows.Controls.Canvas.SetTop(circle,y-radius);
                        bg.Children.Add(circle);
                    }
                    var label=new System.Windows.Controls.TextBlock{Text="SIMULATED TREE    /    LEVEL 8",Foreground=System.Windows.Media.Brushes.White,FontSize=14,Background=bg.Background};
                    System.Windows.Controls.Canvas.SetLeft(label,24);System.Windows.Controls.Canvas.SetTop(label,20);bg.Children.Add(label);
                    var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(1100,630,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                    foreach(var c in new[]{bg,surface}){
                        c.Measure(new System.Windows.Size(1100,630));c.Arrange(new System.Windows.Rect(0,0,1100,630));c.UpdateLayout();bitmap.Render(c);
                    }
                    var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                    using(var file=File.Create(Path.Combine(dir,"Overlay-test.png")))png.Save(file);
                    layer.Close();
                }
                using(var g=Graphics.FromImage(bmp)){
                    g.Clear(Color.FromArgb(35,32,28));
                    for(int j=0;j<110;j++){
                        int x=rand.Next(1080),y=rand.Next(610);g.DrawEllipse(Pens.Goldenrod,x,y,17,17);
                    }
                }
                var distractors=v.Find(bmp);
                if(v.Match(distractors,null)!=null)throw new Exception("False match");
            }
        }
    }
}
}
