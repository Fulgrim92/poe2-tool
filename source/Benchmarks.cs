using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Ember {
public partial class Overlay {
    static void MeasureOnly(FrameworkElement element,double w,double h){
        var box=new Size(w,h);
        element.Measure(box);element.Arrange(new Rect(box));element.UpdateLayout();
    }
    static int RunBenchmark(Application app,Stopwatch elapsed){
        var main=new Overlay(true);
        var bar=new QuickBar(main);
        var controls=bar.Body(-1,false);
        MeasureOnly(controls,44,700);
        var startup=elapsed.ElapsedMilliseconds;
        main.p.Level=42;main.p.Stage=2;main.PlannerOpen=true;main.preview=2;main.followPreview=true;
        main.Width=1220;main.Height=762;
        var watch=Stopwatch.StartNew();
        var times=new List<long>();
        foreach(var page in new[]{3,1,2,0,3,4,5,6,7,8}){
            watch.Restart();
            main.OpenPage(page);
            var view=(FrameworkElement)main.Content;MeasureOnly(view,1220,762);
            times.Add(watch.ElapsedMilliseconds);
        }
        watch.Restart();
        var vision=new Vision(2);GC.KeepAlive(vision);
        Console.WriteLine("PERF bar={0} firstTree={1} pages={2} treeIndex={3} ms  [{4}]",
            startup,times[0],times.Skip(1).Sum(),watch.ElapsedMilliseconds,string.Join(",",times));
        return 0;
    }
}
}
