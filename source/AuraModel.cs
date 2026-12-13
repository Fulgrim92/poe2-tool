using System;
using System.Collections.Generic;
using System.Linq;
namespace EmberAura {
 public sealed class Meter {
    public int Count {get;private set;}
    public int Cap=7, Gain=1;
    public double Cast=.4, Hover=1.3, First=1;
    const double Never=double.PositiveInfinity, Epsilon=.000001, Shot=.100;
    double next=Never, fire=Never, last=-1,ready,holdStart=-1;
    bool held,repeat,queued;
    double previousStart=-1,previousEnd=-1;
    int session,completed,fired;
    public bool Releasing {get;private set;}
    public bool Casting {get{return next!=Never;}}
    public bool Full {get{return Count==Cap;}}
    public bool Charging {get{return held&&Casting&&!Releasing;}}
    public int CastsLeft {get{return Math.Max(0,(Cap-Count+Gain-1)/Gain);}}
    // Show time to cap only when the projected stack survives between casts.
    public double UntilFull(double t){
        if(!Charging||Full||Cast>Hover||(Count>0&&fire+Epsilon<next))return 0;
        return Math.Max(0,next-t+(CastsLeft-1)*Cast);
    }
    public bool Observed {get;private set;}
    public double Remaining(double t){return Count==0?0:Math.Max(0,fire-t+(Releasing?(Count-1)*Shot:0));}
    public void Reset(){
        session++;learnedStart=-1;Count=0;next=fire=Never;last=holdStart=previousStart=previousEnd=-1;ready=0;
        held=repeat=queued=Releasing=Observed=false;completed=fired=0;
    }
    void Begin(double at,bool repeating){
        next=at+First*Cast;ready=at+Cast;repeat=repeating;
    }
    // Completion, cooldown and individual projectile launches are separate events.
    public void Tick(double t,bool down){
        if(t<last||(last>=0&&t-last>Math.Max(.65,Cast*1.6)))Reset();
        bool press=down&&!held;
        while(Math.Min(next,fire)<=t+Epsilon){
            Observed=false;
            if(next<=fire+Epsilon){
                double at=next;
                Count=Math.Min(Cap,Count+Gain);completed++;
                fire=at+Hover;Releasing=false;
                if(queued||(held&&down)){Begin(ready,!queued);queued=false;}
                else next=Never;
            }else{
                Count--;fired++;Releasing=Count>0;
                fire=Count>0?fire+Shot:Never;
            }
        }
        // A short tap commits one cast. A hold never adds an extra future repeat after release.
        if(!down&&held){
            if(repeat&&next!=Never){next=Never;ready=Math.Min(ready,t);repeat=false;}
            previousStart=holdStart;previousEnd=t;holdStart=-1;
        }
        if(press){
            if(next==Never){
                holdStart=Count==0&&t>=ready?t:-1;
                Begin(Math.Max(ready,t),false);
            }else if(!repeat&&t>=ready-Math.Min(.11,Cast*.32))queued=true;
        }
        held=down;last=t;
    }
    public struct Sample {
        internal double Time,Start,End;
        internal int Session,Completed,Fired;
    }
    public Sample Mark(double time){
        // A fresh press can see the result of the previous hold before the next cast.
        bool previous=held&&holdStart<0&&previousStart>=0&&time-previousEnd<=Math.Min(.26,Hover*.40)&&Count>0&&!Releasing&&fire>time;
        return new Sample{Time=time,Start=previous?previousStart:holdStart,End=previous?previousEnd:time,Session=session,Completed=completed,Fired=fired};
    }
    readonly List<double> timings=new List<double>();
    double learnedStart=-1;
    public void ForgetTiming(){timings.Clear();learnedStart=-1;}
    public int TimingSamples {get{return timings.Count;}}
    public bool Observe(Sample sample,int count,double now,bool learn,bool expandCap=false){
        if(sample.Session!=session||count<=0||(count>Cap&&(!expandCap||count>10))||now<sample.Time||now-sample.Time>.40||sample.Fired!=fired)return false;
        Cap=Math.Max(Cap,count);
        // A sample partway through an uninterrupted hold bounds the true period.
        if(learn&&sample.Start>=0&&sample.Start!=learnedStart&&(sample.Start==holdStart||sample.End<sample.Time)&&count<Cap&&count%Gain==0&&count/Gain>=2&&Hover>Cast){
            double period=(sample.End-sample.Start)/(count/Gain+First-.5);
            if(period>=Cast*.55&&period<=Cast*1.55&&period>=.05&&period<=2){
                if(timings.Count==7)timings.RemoveAt(0);
                learnedStart=sample.Start;timings.Add(period);
                if(timings.Count>=3)Cast=timings.OrderBy(v=>v).ElementAt(timings.Count/2);
            }
        }
        int delta=completed-sample.Completed;
        Count=Math.Min(Cap,count+Gain*delta);
        if(fire==Never)fire=sample.Time+Hover;
        Observed=delta==0;return true;
    }
 }
}
