using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Ember {
public partial class Overlay {
    void AddReferencePicker(StackPanel target,TextBlock statusText){
        var sample=combat==null?null:combat.Recent;
        Label(target,"EMBER ICON    /    "+(string.IsNullOrEmpty(p.EmberPattern)?"SKILL ART":"CUSTOM MATCH"),8);
        if(sample==null){
            Add(target,Txt("If the counter misses Ember, press Ctrl + Alt + G in game with stacks visible. Reopen Aura within 60 seconds to select the icon.",12,Dim,false,4));
        }else{
            Add(target,Txt("Drag from the top left to the bottom right of the Ember icon. Include the number. The guide saves a small pattern for this profile.",12,Dim,false,4));
            var canvas=new Canvas{Width=sample.PixelWidth,Height=sample.PixelHeight,ClipToBounds=true,Cursor=Cursors.Cross};
            var img=new Image{Source=sample,Width=canvas.Width,Height=canvas.Height};Add(canvas,img);
            var border=new Border{BorderBrush=B(Mint),BorderThickness=new Thickness(2),IsHitTestVisible=false};Add(canvas,border);
            Point start=new Point();
            Action<Point> resize=end=>{
                double size=Math.Max(0,Math.Min(Math.Min(end.X-start.X,end.Y-start.Y),Math.Min(canvas.Width-start.X,canvas.Height-start.Y)));
                border.Width=border.Height=size;
            };
            canvas.MouseLeftButtonDown+=(o,e)=>{
                start=e.GetPosition(canvas);Canvas.SetLeft(border,start.X);Canvas.SetTop(border,start.Y);
                resize(start);canvas.CaptureMouse();e.Handled=true;
            };
            canvas.MouseMove+=(o,e)=>{if(canvas.IsMouseCaptured)resize(e.GetPosition(canvas));};
            canvas.MouseLeftButtonUp+=(o,e)=>{
                if(!canvas.IsMouseCaptured)return;
                resize(e.GetPosition(canvas));canvas.ReleaseMouseCapture();
                int size=(int)border.Width;
                string signature=EmberReader.Fingerprint(sample,new Int32Rect((int)start.X,(int)start.Y,size,size));
                if(signature==""){statusText.Text="Select the entire icon, including the bottom edge.";return;}
                p.EmberPattern=signature;Save();statusText.Text="Ember pattern saved. Return to the game and cast.";
            };
            Add(target,new Viewbox{Child=canvas,Margin=new Thickness(0,6,0,4)});
        }
        if(sample!=null||!string.IsNullOrEmpty(p.EmberPattern))
            ActionRow(target,"Use skill artwork instead",()=>{p.EmberPattern="";Save();statusText.Text="Using the Ember Fusillade skill artwork.";});
    }
}
}
