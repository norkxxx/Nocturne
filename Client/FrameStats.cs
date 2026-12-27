using System;
using System.Globalization;
using System.Text;
namespace Nocturne
{
    // Bounded 0.25 ms histogram. No per-frame samples or game objects are retained.
    internal sealed class FrameStats
    {
        const int Overflow=4001;
        readonly int[] hist=new int[Overflow+1];
        public int Count,Over50,Over100,PeakRays,PeakActors;
        public double Milliseconds,Worst;
        public double Average => Milliseconds>0?Count*1000d/Milliseconds:0;
        public void Clear(){
            Count=Over50=Over100=PeakRays=PeakActors=0;Milliseconds=Worst=0;
            Array.Clear(hist,0,hist.Length);
        }
        public void Record(float dt,int rays,int actors){
            if(!(dt>0)||float.IsInfinity(dt))return;
            double ms=dt*1000d;
            hist[Math.Min(Overflow,(int)Math.Ceiling(Math.Min(Overflow,ms*4-0.0001)))]++;
            Count++;Milliseconds+=ms;
            if(dt>.05f)Over50++;if(dt>.1f)Over100++;
            Worst=Math.Max(Worst,ms);
            if(rays>PeakRays)PeakRays=rays;
            if(actors>PeakActors)PeakActors=actors;
        }
        public double Quantile(double q){
            if(Count==0)return 0;
            int left=Math.Max(1,(int)Math.Ceiling(q*Count));
            for(int i=0;i<hist.Length;i++)if((left-=hist[i])<=0)return i==Overflow?1000.25:i*.25;
            return Worst;
        }
        public string Columns()=>string.Format(CultureInfo.InvariantCulture,
            "{0}\t{1:F2}\t{2:F2}\t{3:F2}\t{4:F2}\t{5:F2}\t{6}\t{7}\t{8}\t{9}",
            Count,Average,Quantile(.50),Quantile(.95),Quantile(.99),Worst,Over50,Over100,PeakRays,PeakActors);
    }
    internal sealed class RaidReport
    {
        public readonly FrameStats Total=new FrameStats(),Window=new FrameStats();
        const int Capacity=360;
        readonly string[] rows=new string[Capacity];
        int length;
        public void Reset(){Array.Clear(rows,0,Capacity);length=0;Total.Clear();Window.Clear();}
        public void Frame(float seconds,int rays,int actors){
            Total.Record(seconds,rays,actors);Window.Record(seconds,rays,actors);
        }
        public void Sample(int managed,int resident,int squad,int dead,bool closed){
            if(Window.Count==0)return;
            rows[length++%Capacity]=((long)(Total.Milliseconds/1000))+"\t"+Window.Columns()+"\t"+
                managed+"\t"+resident+"\t"+squad+"\t"+dead+"\t"+(closed?1:0);
            Window.Clear();
        }
        public string Table(){
            var b=new StringBuilder("elapsed_s\tframes\tfps\tp50_ms\tp95_ms\tp99_ms\tmax_ms\tover50\tover100\tpeak_q4_rays\tpeak_actors\tmanaged_MiB\tresident_MiB\tnoc_registered\tnoc_dead\tcordon\n");
            for(int i=Math.Max(0,length-Capacity);i<length;i++)b.AppendLine(rows[i%Capacity]);
            return b.ToString();
        }
    }
}
