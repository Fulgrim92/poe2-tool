using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Text.RegularExpressions;
using D=System.Drawing;

namespace Ember {
// Compare the picture above the digits, never an arbitrary number from the buff row.
internal static class EmberReader {
    const int Cols=9, Rows=6, N=Cols*Rows;
    static byte[] Gray(BitmapSource src){
        if(src.Format!=PixelFormats.Bgr32&&src.Format!=PixelFormats.Bgra32){
            var converted=new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0);
            converted.Freeze();src=converted;
        }
        var rgb=new byte[src.PixelWidth*src.PixelHeight*4];src.CopyPixels(rgb,src.PixelWidth*4,0);
        var gray=new byte[rgb.Length/4];
        for(int i=0;i<gray.Length;i++)gray[i]=(byte)((rgb[4*i]*2+rgb[4*i+1]*5+rgb[4*i+2]*3)/10);
        return gray;
    }
    static int[] Offsets(int stride,int size){
        var offsets=new int[N];
        for(int j=0;j<Rows;j++)for(int i=0;i<Cols;i++)
            offsets[j*Cols+i]=(int)(size*(.09+.085*j))*stride+(int)(size*(.10+.10*i));
        return offsets;
    }
    static int Pixel(byte[] data,int index,int hop){
        return (data[index]+data[index-hop]+data[index+hop]+data[index-1]+data[index+1])/5;
    }
    public static string Fingerprint(BitmapSource image,Int32Rect square){
        if(image==null||square.Width<18||square.Height<18||square.X<0||square.Y<0||
           square.X+square.Width>image.PixelWidth||square.Y+square.Height>image.PixelHeight)return "";
        var data=Gray(image);int w=image.PixelWidth;
        int start=square.Y*w+square.X;
        var samples=Offsets(w,Math.Min(square.Width,square.Height)).Select(x=>(byte)Pixel(data,start+x,w)).ToArray();
        if(samples.Max()-samples.Min()<45)return "";
        return Convert.ToBase64String(samples);
    }
    public static string FromIcon(BitmapSource icon){
        if(icon==null)return "";
        int d=Math.Min(icon.PixelWidth,icon.PixelHeight);
        return Fingerprint(icon,new Int32Rect((icon.PixelWidth-d)/2,(icon.PixelHeight-d)/2,d,d));
    }
    struct Match {public double Score;public int X,Y,Size;}
    static Match Locate(byte[] image,int w,int h,string key,int clientHeight){
        byte[] pattern;
        try{pattern=Convert.FromBase64String(key);}catch{return new Match();}
        if(pattern.Length!=N)return new Match();
        double mean=pattern.Average(x=>(double)x);
        double[] centered=pattern.Select(x=>x-mean).ToArray();
        double norm=centered.Sum(x=>x*x);
        if(norm<N*80)return new Match();
        int max=Math.Min(h,(int)(clientHeight*.083));
        var found=new List<Match>();
        for(int d=Math.Max(18,(int)(clientHeight*.028));d<=max;d+=Math.Max(2,d/15)){
            int[] offsets=Offsets(w,d);int step=Math.Max(1,d/22);
            for(int y=0;y<=h-d;y+=step)for(int x=0;x<=w-d;x+=step){
                int pos=y*w+x;double total=0,square=0,product=0;
                for(int k=0;k<N;k++){
                    int v=Pixel(image,pos+offsets[k],w);
                    total+=v;square+=v*v;product+=v*centered[k];
                }
                double variance=square-total*total/N;
                if(variance<N*75||product<=0)continue;
                double score=product/Math.Sqrt(variance*norm);
                if(score>.66)found.Add(new Match{Score=score,X=x,Y=y,Size=d});
            }
        }
        if(found.Count==0)return new Match();
        var best=found.OrderByDescending(c=>c.Score).First();
        if(best.Score<.78||found.Any(c=>c.Score>best.Score-.085&&Math.Abs(c.X+c.Size/2-best.X-best.Size/2)>best.Size*.62))return new Match();
        return best;
    }
    // Require two independent thresholds to agree on a single integer.
    static int Number(byte[] pixels,int w,int h,Match m,int threshold,LocalReader reader){
        int top=m.Y+(int)(m.Size*.50),bottom=Math.Min(h,m.Y+(int)(m.Size*1.14));
        int left=m.Size,right=-1,low=bottom,high=top,ink=0;
        for(int j=top;j<bottom;j++)for(int i=0;i<m.Size;i++){
            if(pixels[j*w+m.X+i]<threshold)continue;
            ink++;left=Math.Min(left,i);right=Math.Max(right,i);low=Math.Min(low,j);high=Math.Max(high,j);
        }
        int hh=high-low+1,ww=right-left+1;
        if(ink<7||hh<5||hh>m.Size*.58||ww>hh*1.95||ww<hh*.15||ink>m.Size*m.Size*.20)return 0;
        const int height=40;
        int span=(int)Math.Round((double)ww*height/hh);
        // Bracket isolated digits with fixed numerals to keep single-digit OCR in numeric mode.
        using(var tile=new D.Bitmap(230,96)){
            using(var g=D.Graphics.FromImage(tile))using(var font=new D.Font("Arial",55,D.FontStyle.Bold,D.GraphicsUnit.Pixel)){
                g.Clear(D.Color.Black);g.DrawString("42",font,D.Brushes.White,8,15);
                g.DrawString("62",font,D.Brushes.White,84+span,15);
            }
            for(int y=0;y<height;y++)for(int x=0;x<span;x++){
                if(pixels[(low+y*hh/height)*w+m.X+left+x*ww/span]>=threshold)tile.SetPixel(86+x,26+y,D.Color.White);
            }
            string words=string.Join("",reader.Read(tile).Select(r=>r.Text)).Replace(" ","");
            var hit=Regex.Match(words,@"^42([1-9]|1[0-9]|20)62$");
            return hit.Success?int.Parse(hit.Groups[1].Value):0;
        }
    }
    public static int Read(BitmapSource row,string pattern,int clientHeight,LocalReader reader){
        Int32Rect unused;
        return Read(row,pattern,clientHeight,reader,out unused);
    }
    public static int Read(BitmapSource row,string pattern,int clientHeight,LocalReader reader,out Int32Rect bounds){
        bounds=Int32Rect.Empty;
        var data=Gray(row);int w=row.PixelWidth,h=row.PixelHeight;
        var icon=Locate(data,w,h,pattern,clientHeight);
        if(icon.Size==0)return 0;
        int a=Number(data,w,h,icon,176,reader);
        if(a<=0||a!=Number(data,w,h,icon,212,reader))return 0;
        bounds=new Int32Rect(icon.X,icon.Y,icon.Size,icon.Size);
        return a;
    }
}
}
