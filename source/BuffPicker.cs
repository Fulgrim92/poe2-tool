using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Threading.Tasks;

namespace Ember {
public partial class Overlay {
    void AddReferencePicker(StackPanel target,TextBlock statusText){
        var sample=combat==null?null:combat.Recent;
        int selection=0;
        Label(target,"EMBER ICON    /    "+(string.IsNullOrEmpty(p.EmberPattern)?"SKILL ART":"CUSTOM MATCH"),8);
        if(sample==null){
            Add(target,Txt("If the counter misses Ember, press Ctrl + Alt + G in game with stacks visible. Reopen Aura within 60 seconds to select the icon.",12,Dim,false,4));
        }else{
            Add(target,Txt("Drag a square over Ember, including the number. The guide checks this image before saving the icon.",12,Dim,false,4));
            var profile=p;int height=combat.RecentHeight;
            var canvas=new Canvas{Width=sample.PixelWidth,Height=sample.PixelHeight,ClipToBounds=true,Cursor=Cursors.Cross};
            var img=new Image{Source=sample,Width=canvas.Width,Height=canvas.Height};Add(canvas,img);
            var border=new Border{BorderBrush=B(Mint),BorderThickness=new Thickness(2),IsHitTestVisible=false};Add(canvas,border);
            Point start=new Point();
            Action<Point> resize=end=>{
                double size=Math.Max(0,Math.Min(Math.Min(end.X-start.X,end.Y-start.Y),Math.Min(canvas.Width-start.X,canvas.Height-start.Y)));
                border.Width=border.Height=size;
            };
            canvas.MouseLeftButtonDown+=(o,e)=>{
                selection++;border.BorderBrush=B(Gold);start=e.GetPosition(canvas);Canvas.SetLeft(border,start.X);Canvas.SetTop(border,start.Y);
                resize(start);canvas.CaptureMouse();e.Handled=true;
            };
            canvas.MouseMove+=(o,e)=>{if(canvas.IsMouseCaptured)resize(e.GetPosition(canvas));};
            canvas.MouseLeftButtonUp+=async (o,e)=>{
                if(!canvas.IsMouseCaptured)return;
                resize(e.GetPosition(canvas));canvas.ReleaseMouseCapture();
                int size=(int)border.Width;
                string signature=EmberReader.Fingerprint(sample,new Int32Rect((int)start.X,(int)start.Y,size,size));
                if(signature==""){statusText.Text="Select the entire icon, including the bottom edge.";return;}
                int token=selection;var origin=start;
                statusText.Text="Checking the selected icon and number…";
                int count=0;var rect=Int32Rect.Empty;
                try{count=await Task.Run(()=>EmberReader.Read(sample,signature,height,new LocalReader(),out rect));}
                catch{if(token==selection)statusText.Text="Could not read the number. Check English OCR.";return;}
                if(selection!=token||p!=profile||!canvas.IsVisible||combat==null||combat.Recent!=sample)return;
                if(count==0||Math.Abs(rect.X+rect.Width*.5-origin.X-size*.5)>size*.35||
                   Math.Abs(rect.Y+rect.Height*.5-origin.Y-size*.5)>size*.35){
                    border.BorderBrush=B(Rose);statusText.Text="No clear number in that square. Select again or capture a different count.";return;
                }
                border.BorderBrush=B(Mint);
                if(p.EmberPattern!=signature){p.EmberPattern=signature;combat.Refresh(true);Save();}
                statusText.Text="Read "+count+" on the selected buff. Icon saved. Check it matches Ember.";
            };
            Add(target,new Viewbox{Child=canvas,Margin=new Thickness(0,6,0,4)});
        }
        if(sample!=null||!string.IsNullOrEmpty(p.EmberPattern))
            ActionRow(target,"Use skill artwork instead",()=>{selection++;p.EmberPattern="";if(combat!=null)combat.Refresh(true);Save();statusText.Text="Using the Ember Fusillade skill artwork.";});
    }
}
}
