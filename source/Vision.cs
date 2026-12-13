using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Reflection;

namespace Ember {
public class Site {
    public int X,Y,Rank,Skill;
    public string Id,Name;
    public string Stats="";
    public string[] Links;
    public bool Target;
    public Site[] Nearby;
}
public class Spot {
    public double X,Y,R,Quality;
    public bool Gold;
}
public class Alignment {
    public double Scale,X,Y,Error;
    public int Votes;
    public double Px(Site s){return X+Scale*s.X;}
    public double Py(Site s){return Y+Scale*s.Y;}
    public bool Agrees(Alignment a,Site anchor,double tol){
        if(a==null||Math.Abs(Scale/a.Scale-1)>.035)return false;
        return Math.Abs(Px(anchor)-a.Px(anchor))<tol&&Math.Abs(Py(anchor)-a.Py(anchor))<tol;
    }
}
public class Vision {
    public static Site[] World;
    public static Dictionary<string,Site> ById;
    public static Dictionary<int,Site> BySkill;
    public static void Load(){
        using(var reader=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("geometry"))){
            var list=new List<Site>();
            while(!reader.EndOfStream){
                var t=reader.ReadLine().Split('|');if(t.Length!=7)continue;
                list.Add(new Site{X=int.Parse(t[0]),Y=int.Parse(t[1]),Rank=int.Parse(t[2]),Skill=int.Parse(t[3]),Id=t[4],Name=t[5],Links=t[6].Split(',')});
            }
            World=list.ToArray();
            ById=World.Where(t=>t.Id!="").ToDictionary(t=>t.Id);
            BySkill=World.ToDictionary(t=>t.Skill);
            using(var sr=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("stats"))){
                while(!sr.EndOfStream){
                    var fields=sr.ReadLine().Split('|');Site s;int key;
                    if(int.TryParse(fields[0],out key)&&BySkill.TryGetValue(key,out s))s.Stats=string.Join("  •  ",fields.Skip(1));
                }
            }
        }
    }
    class Pair {
        public Site A;
        public double Len,Angle;
    }
    List<Pair>[] pairs=new List<Pair>[180];
    Site[] anchors;
    public Vision(int stage){
        Site[] plan=Plan.All[stage].Ids.Select(t=>ById[t]).ToArray();
        anchors=World.Where(a=>plan.Any(t=>Sq(a.X-t.X)+Sq(a.Y-t.Y)<1300*1300)).ToArray();
        for(int i=0;i<180;i++)pairs[i]=new List<Pair>();
        foreach(var a in anchors){
            var near=World.Where(t=>Sq(a.X-t.X)+Sq(a.Y-t.Y)<2500*2500).OrderBy(t=>Sq(a.X-t.X)+Sq(a.Y-t.Y)).ToArray();
            a.Nearby=near;
            foreach(var b in near){
                double dx=b.X-a.X,dy=b.Y-a.Y,len=Math.Sqrt(dx*dx+dy*dy);
                if(len<375||len>1320)continue;
                double angle=Math.Atan2(dy,dx);
                pairs[Bin(angle)].Add(new Pair{A=a,Len=len,Angle=angle});
            }
        }
    }
    static int Bin(double r){return ((int)Math.Round(r*90/Math.PI)+180)%180;}
    static double Sq(double x){return x*x;}
    int w,h;
    byte[] data;
    int[][] radial;
    public List<Spot> Find(Bitmap bmp){
        w=bmp.Width;h=bmp.Height;
        var bits=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
        data=new byte[w*h*4];
        try{Marshal.Copy(bits.Scan0,data,0,data.Length);}finally{bmp.UnlockBits(bits);}
        int[] lum=new int[w*h], votes=new int[w*h];
        for(int i=0,j=0;i<lum.Length;i++,j+=4)lum[i]=(data[j]+2*data[j+1]+data[j+2])/4;
        // Vote on both sides of high-contrast edges along the gradient.
        int max=Math.Min(41,h/12);
        for(int y=2;y<h-2;y++){
            for(int x=2;x<w-2;x++){
                int k=y*w+x;
                int dx=lum[k+1]-lum[k-1],dy=lum[k+w]-lum[k-w];
                if(Math.Abs(dx)+Math.Abs(dy)<27)continue;
                dx=2*dx+lum[k+1+w]-lum[k-1+w]+lum[k+1-w]-lum[k-1-w];
                dy=2*dy+lum[k+w+1]-lum[k-w+1]+lum[k+w-1]-lum[k-w-1];
                int n=dx*dx+dy*dy;if(n<9800)continue;
                double inv=1024.0/Math.Sqrt(n);
                int ix=(int)(dx*inv),iy=(int)(dy*inv);
                for(int r=4;r<=max;r++){
                    int sx=(ix*r+512)>>10,sy=(iy*r+512)>>10;
                    if(x+sx<1||x-sx<1||x+sx>=w-1||x-sx>=w-1||y+sy<1||y-sy<1||y+sy>=h-1||y-sy>=h-1)break;
                    int d=sy*w+sx;votes[k+d]++;votes[k-d]++;
                }
            }
        }
        int[] sum=new int[w*h];
        var peaks=new List<int>();
        for(int y=4;y<h-4;y++)for(int x=4;x<w-4;x++){
            int k=y*w+x;
            if(votes[k]<8)continue;
            sum[k]=votes[k]*2+votes[k+1]+votes[k-1]+votes[k+w]+votes[k-w]+votes[k+w+1]+votes[k+w-1]+votes[k-w+1]+votes[k-w-1];
        }
        for(int k=4*w;k<sum.Length-4*w;k++){
            if(sum[k]<108)continue;
            bool high=true;
            for(int j=-2;j<=2&&high;j++)for(int i=-2;i<=2;i++)if(sum[k+j*w+i]>sum[k]){high=false;break;}
            if(high)peaks.Add(k);
        }
        radial=new int[max+4][];
        for(int r=0;r<radial.Length;r++){
            radial[r]=new int[24];
            for(int i=0;i<24;i++){double a=i*Math.PI/12;radial[r][i]=(int)Math.Round(r*Math.Cos(a))+w*(int)Math.Round(r*Math.Sin(a));}
        }
        var result=new List<Spot>();
        foreach(int k in peaks.OrderByDescending(x=>sum[x]).Take(850)){
            int x=k%w,y=k/w;
            if(result.Any(s=>Sq(x-s.X)+Sq(y-s.Y)<Sq(s.R*1.35)))continue;
            double best=0;int radius=0;
            int lim=Math.Min(max,Math.Min(Math.Min(x,w-1-x),Math.Min(y,h-1-y))-3);
            // The outer edge of a metallic ring must face a darker background.
            for(int r=4;r<=lim;r++){
                int good=0,total=0;
                for(int j=0;j<24;j++){
                    int inside=Math.Max(lum[k+radial[r-1][j]],lum[k+radial[r][j]]);
                    int contrast=inside-lum[k+radial[r+2][j]];
                    if(contrast>13)good++;
                    total+=Math.Max(-20,Math.Min(57,contrast));
                }
                double q=good*35+total;
                if(good>=15&&q>best){best=q;radius=r;}
            }
            if(radius==0)continue;
            int orange=0;
            for(int j=0;j<24;j++){
                bool bright=false;
                for(int r=Math.Max(2,radius-3);r<=radius+1;r++){
                    int c=(k+radial[r][j])*4;
                    if(data[c+2]>162&&data[c+1]>92&&data[c+2]>data[c]+42)bright=true;
                }
                if(bright)orange++;
            }
            result.Add(new Spot{X=x,Y=y,R=radius,Quality=best+Math.Min(sum[k],500),Gold=orange>=13});
            if(result.Count>=230)break;
        }
        return result.OrderByDescending(s=>s.Quality).ToList();
    }
    Spot[] nearest;
    int sw,sh;
    void Index(List<Spot> spots){
        sw=w/2+1;sh=h/2+1;nearest=new Spot[sw*sh];
        foreach(var s in spots){
            int d=(int)Math.Max(3,s.R*.34);
            int x=(int)s.X/2,y=(int)s.Y/2;
            for(int i=Math.Max(0,y-d);i<=Math.Min(sh-1,y+d);i++)
                for(int j=Math.Max(0,x-d);j<=Math.Min(sw-1,x+d);j++){
                    var old=nearest[i*sw+j];
                    if(old==null||Sq(j*2-s.X)+Sq(i*2-s.Y)<Sq(j*2-old.X)+Sq(i*2-old.Y))nearest[i*sw+j]=s;
                }
        }
    }
    public Spot Hit(Alignment a,Site t){
        double x=a.Px(t),y=a.Py(t);
        int i=(int)((x+1)*.5),j=(int)((y+1)*.5);
        if(i<0||j<0||i>=sw||j>=sh)return null;
        Spot s=nearest[j*sw+i];if(s==null)return null;
        if(Sq(x-s.X)+Sq(y-s.Y)>Sq(Math.Max(2.8,Math.Min(8,28*a.Scale))))return null;
        return s;
    }
    Alignment Refine(Alignment a){
        for(int run=0;run<2;run++){
            double sx=0,sy=0,tx=0,ty=0,num=0,den=0,err=0;
            int k=0;
            foreach(var t in World){
                Spot s=Hit(a,t);if(s==null)continue;
                k++;sx+=t.X;sy+=t.Y;tx+=s.X;ty+=s.Y;
                num+=t.X*s.X+t.Y*s.Y;den+=Sq(t.X)+Sq(t.Y);
                err+=Sq(a.Px(t)-s.X)+Sq(a.Py(t)-s.Y);
            }
            if(k<13||den-(sx*sx+sy*sy)/k<2000000)return null;
            double z=(num-(sx*tx+sy*ty)/k)/(den-(sx*sx+sy*sy)/k);
            a=new Alignment{Scale=z,X=(tx-z*sx)/k,Y=(ty-z*sy)/k,Votes=k,Error=Math.Sqrt(err/k)};
        }
        return a.Error<=Math.Min(3.35,Math.Max(2.15,a.Scale*15))?a:null;
    }
    public Alignment Match(List<Spot> spots,Alignment prior){
        if(spots.Count<13)return null;
        Index(spots);
        if(prior!=null){
            var tracked=Refine(prior);
            if(tracked!=null&&tracked.Votes>=12)return tracked;
        }
        var selected=spots.Take(65).ToArray();
        Alignment best=null;
        var candidate=new Alignment();
        int attempts=0;
        for(int i=0;i<Math.Min(30,selected.Length);i++){
            Spot p=selected[i];
            for(int j=i+1;j<selected.Length;j++){
                Spot q=selected[j];
                double dx=q.X-p.X,dy=q.Y-p.Y,len=Math.Sqrt(dx*dx+dy*dy);
                double r=Math.Min(p.R,q.R);
                if(len<5*r||len>23*r||len<26)continue;
                double angle=Math.Atan2(dy,dx);int bin=Bin(angle);
                for(int u=-1;u<=1;u++)foreach(var pair in pairs[(bin+u+180)%180]){
                    double z=len/pair.Len;
                    if(z<.037||z>.57||r/z<22||r/z>123||Math.Abs(Math.Sin(angle-pair.Angle))*len>3.7)continue;
                    if(++attempts>200000)return best;
                    var a=pair.A;
                    candidate.Scale=z;candidate.X=p.X-z*a.X;candidate.Y=p.Y-z*a.Y;
                    int hits=0,seen=0;
                    foreach(var t in a.Nearby){
                        if(Hit(candidate,t)!=null)hits++;
                        if(++seen==18&&hits<4)break;
                        if(seen==40&&hits<6)break;
                        if(hits>=8){
                            var test=Refine(candidate);
                            if(test!=null&&(best==null||test.Votes>best.Votes||test.Votes==best.Votes&&test.Error<best.Error))best=test;
                            if(best!=null&&best.Votes>=Math.Max(24,spots.Count*.61))return best;
                            break;
                        }
                    }
                }
            }
        }
        return best;
    }
}
}
