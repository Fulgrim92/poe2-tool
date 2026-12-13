using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using EmberAura;
using D=System.Drawing;

namespace Ember {
public class TimingTests {
    static BitmapSource Row(int x,string number,bool duplicate){
        using(var canvas=new D.Bitmap(550,96))
        using(var g=D.Graphics.FromImage(canvas))
        using(var font=new D.Font("Arial",21,D.FontStyle.Bold,D.GraphicsUnit.Pixel))
        using(var memory=new MemoryStream()){
            g.Clear(D.Color.FromArgb(16,21,30));
            for(int j=0;j<(duplicate?2:1);j++){
                int left=x+j*125;
                g.FillRectangle(D.Brushes.Black,left,6,54,54);
                g.FillPolygon(D.Brushes.Orange,new[]{new D.Point(left+7,27),new D.Point(left+14,11),new D.Point(left+25,31)});
                g.FillEllipse(D.Brushes.SteelBlue,left+26,12,24,17);
                g.FillRectangle(D.Brushes.Bisque,left+29,20,7,9);
                g.DrawString(number,font,D.Brushes.White,left+16,33);
            }
            canvas.Save(memory,D.Imaging.ImageFormat.Png);memory.Position=0;return IconLibrary.Decode(memory,true);
        }
    }
    public static void Run(Action<bool,string> expect){
        var m=new Meter();
        m.Tick(0,true);m.Tick(.41,true);m.Tick(.56,false);m.Tick(.92,false);
        expect(m.Count==1&&!m.Casting,"no ghost repeat on release");
        m.Reset();m.Tick(0,true);m.Tick(.04,false);m.Tick(.36,true);m.Tick(.39,false);m.Tick(.82,false);
        expect(m.Count==2,"buffer a single recast at end of cooldown");
        m.Reset();m.Gain=3;m.Hover=.8;
        m.Tick(0,true);m.Tick(.4,true);m.Tick(.8,true);m.Tick(.84,false);m.Tick(1.3,false);m.Tick(1.61,true);
        expect(m.Count==5&&m.Releasing,"one at a time");
        m.Tick(1.85,true);expect(m.Count==3,"100ms volley");
        m.Tick(2.02,true);expect(m.Count==4&&!m.Releasing,"recast during volley");
        var snap=m.Mark(2.02);m.Tick(2.08,true);
        expect(m.Observe(snap,5,2.1,true)&&m.Count==5&&m.Observed,"confirmed stack read");
        expect(!m.Observe(snap,0,2.1,true)&&m.Count==5,"unreadable ignored");
        expect(!m.Observe(snap,3,2.6,true),"stale rejected");
        m.Reset();expect(!m.Observe(snap,3,2.08,true),"focus reset rejects pending result");
        m.Gain=1;m.Hover=1.3;m.First=.5;
        m.Tick(0,true);m.Tick(.21,true);expect(m.Count==1,"first cast point");
        m.Tick(.59,true);expect(m.Count==1,"cast interval independent of initial delay");
        m.Tick(.61,true);expect(m.Count==2,"second cast point");
        m=new Meter();
        for(int i=0;i<3;i++){
            m.Reset();m.Tick(0,true);m.Tick(.45,true);m.Tick(.9,true);m.Tick(1.05,true);
            expect(m.Observe(m.Mark(1.05),3,1.10,true),"sample during hold");
        }
        expect(Math.Abs(m.Cast-.30)<.001,"median hold speed");
        var pending=m.Mark(1.05);m.Tick(1.23,true);
        expect(m.Observe(pending,3,1.23,true)&&m.Count==4&&!m.Observed,"correct for OCR latency");
        m=new Meter();
        for(int i=0;i<3;i++){
            m.Reset();m.Tick(0,true);m.Tick(.5,true);m.Tick(1,true);m.Tick(1.05,false);m.Tick(1.17,true);
            expect(m.Observe(m.Mark(1.17),3,1.22,true),"previous hold measured on the next press");
        }
        expect(Math.Abs(m.Cast-.30)<.001,"automatic cadence from repeat holds");
        m.Reset();m.Tick(0,true);m.Tick(.5,true);m.Tick(1,true);m.Tick(1.05,false);m.Tick(1.53,true);
        expect(m.Observe(m.Mark(1.53),3,1.60,true)&&m.TimingSamples==3,"long gap excluded");
        expect(!m.Observe(m.Mark(1.53),9,2.1,true,true)&&m.Cap==7,"stale cap ignored");
        expect(m.Observe(m.Mark(1.53),9,1.65,true,true)&&m.Cap==9,"credible cap increase");
        var last=new Calibration();
        Combat.ApplyTiming(m,last,last.Copy(),true);
        expect(m.TimingSamples==3&&Math.Abs(m.Cast-.30)<.001&&m.Count==0&&m.Cap==9,"retain cadence on zone change");
        Combat.ApplyTiming(m,last,last.Copy(),false);
        expect(m.TimingSamples==0&&m.Cast==.4&&m.Cap==7,"forget cadence after changing links");
        var c=new Calibration();Combat.ApplyBuild(c,Combat.Key(2,42),42);
        expect(Math.Abs(c.Hover-.91)<.0001&&c.Cap==8,"act 3 duration and cap");
        Combat.ApplyBuild(c,Combat.Key(7,74),74);
        expect(Math.Abs(c.Hover-.845)<.001&&Math.Abs(c.Cast-1.0/3)<.001&&c.Cap==9,"rapid casting");
        Combat.ApplyBuild(c,Combat.Key(9,97),97);
        expect(Math.Abs(c.Cast-.40/.85)<.001&&c.Hover==1.3&&c.Cap==10,"considered casting");
        bool armed=false,down=false;
        Combat.Press(ref armed,ref down,false);
        expect(Combat.Press(ref armed,ref down,true),"manual down edge");
        for(int i=0;i<200;i++)if(Combat.Press(ref armed,ref down,true))throw new Exception("extra read during hold");
        var reader=new LocalReader();
        var pattern=EmberReader.Fingerprint(Row(40,"1",false),new Int32Rect(40,6,54,54));
        expect(pattern!=""&&EmberReader.FromIcon(null)=="","icon pattern");
        expect(EmberReader.Read(Row(40,"5",true),pattern,1080,reader)==0,"ambiguous icon");
        expect(EmberReader.Read(Row(40,"",false),pattern,1080,reader)==0,"absent digit");
        foreach(int n in new[]{1,2,3,4,5,6,7,8,9,10}){
            int result=EmberReader.Read(Row(108,n.ToString(),false),pattern,1080,reader);
            Console.WriteLine("Simulated Ember OCR "+n+" -> "+result);
            expect(result==n,"stack OCR "+n);
        }

    }
}
}
