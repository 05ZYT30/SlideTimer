using System;
using SlideTimer;

internal static class CoreTests {
    private static int n=0;
    private static void Eq<T>(T actual,T expected,string name) {
        if(!Object.Equals(actual,expected)) throw new Exception(name+": expected "+expected+", got "+actual);
        n++;
    }
    private static void Reject(TimerConfig c,int slides,string name) {
        bool rejected=false;
        try { c.Validate(slides); } catch(ArgumentException) { rejected=true; }
        Eq(rejected,true,name);
    }
    public static int Main() {
        try {
            TimerConfig c=new TimerConfig();
            c.Groups.Add(new TimerGroup(7,7,180)); c.Groups.Add(new TimerGroup(3,5,300)); c.Groups.Add(new TimerGroup(8,9,180));
            c.Validate(10);
            Eq(c.GroupIndex(1),-1,"no group"); Eq(c.GroupIndex(3),0,"range start"); Eq(c.GroupIndex(5),0,"range end");
            Countdown t=new Countdown();
            Eq(t.Update(c,1,0),-1,"prelude hidden");
            Eq(t.Update(c,3,2),300,"enter first"); Eq(t.Update(c,4,22.9),280,"forward within group"); Eq(t.Update(c,3,32),270,"back within group");
            Eq(t.Update(c,5,302),0,"expiry"); Eq(t.Update(c,4,999),0,"clamp expiry");
            Eq(t.Update(c,6,1000),-1,"gap hidden"); Eq(t.Update(c,7,1003),180,"second starts");
            Eq(t.Update(c,8,1004),180,"adjacent equal-length group independent");
            Eq(t.Update(c,9,1009),175,"same adjacent group");
            Eq(t.Update(c,7,1010),180,"re-enter restarts"); t.Reset(); Eq(t.Update(c,7,1030),180,"restart session");
            int seconds;
            Eq(TimerConfig.TryDuration("3",out seconds),true,"minutes"); Eq(seconds,180,"minutes conversion");
            Eq(TimerConfig.TryDuration("05:00",out seconds),true,"mm:ss"); Eq(seconds,300,"mm:ss conversion");
            Eq(TimerConfig.TryDuration("01:02:03",out seconds),true,"hh:mm:ss"); Eq(seconds,3723,"hh:mm:ss conversion");
            Eq(TimerConfig.TryDuration("01:60",out seconds),false,"bad seconds"); Eq(TimerConfig.TryDuration("0",out seconds),false,"zero");
            Eq(TimerConfig.TryDuration("-3",out seconds),false,"negative"); Eq(TimerConfig.FormatTime(0),"00:00","zero display");
            Eq(TimerConfig.FormatTime(3723),"01:02:03","long display");
            TimerConfig clone=TimerConfig.Parse(c.Metadata(),delegate(int i){return TimerConfig.GroupValue(c.Groups[i]);}); clone.Validate(10);
            Eq(clone.Groups.Count,3,"round-trip"); Eq(clone.Groups[0].Seconds,300,"round-trip time");
            Eq(clone.Warning,0,"red at expiry by default");
            Eq(clone.Beeps.Count,0,"silent default");
            clone.SetBeeps("301，300, 30,30,0");
            Eq(String.Join(",",clone.Beeps),"301,300,30,0","normalize");
            t.Reset(); t.Update(clone,3,0); Eq(t.BeepDue,true,"start");
            t.Update(clone,4,0.2); Eq(t.BeepDue,false,"same second");
            t.Update(clone,4,271); Eq(t.BeepDue,true,"cross threshold");
            t.Update(clone,5,300); Eq(t.BeepDue,true,"expiry beep");
            t.Update(clone,5,301); Eq(t.BeepDue,false,"no repeat");
            t.Update(clone,7,302); Eq(t.BeepDue,false,"ignore longer points");
            t.Update(clone,3,303); Eq(t.BeepDue,true,"rearm");
            try { clone.SetBeeps("-1"); throw new Exception("negative beep"); } catch(FormatException) {}
            TimerConfig bad=new TimerConfig(); bad.Groups.Add(new TimerGroup(1,3,180)); bad.Groups.Add(new TimerGroup(3,4,300)); Reject(bad,10,"overlap");
            bad.Groups.RemoveAt(1); bad.Groups.Add(new TimerGroup(9,11,180)); Reject(bad,10,"slide bounds");
            Console.WriteLine("PASS: "+n+" timer-core checks."); return 0;
        } catch(Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
