using System;
using Path = Nocturne.Kit.Path;

namespace Nocturne
{
    // Pure data path, also run by the synthetic receiver tests. Coordinates in
    // display pixels, +Y down. No references to the EFT world in a saved frame.
    internal static class Q4Signal
    {
        internal static float Unit(float x) => x < 0 ? 0 : x > 1 ? 1 : x;
        internal static float Smooth(float x) => x * x * (3 - 2 * x);
        internal static bool Valid(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
        // A small isolated highlight should not black out the entire view. Use
        // the upper tail of the histogram only when the bright area is broad.
        internal static float Meter(int[] bins, int n, float sum)
        {
            if (bins==null || bins.Length<2 || n <= 0 || !Valid(sum)) return -1;
            int upper = 0, count = 0;
            for (int i = bins.Length-1; i >= 0; --i)
            {
                count += bins[i];
                if (count * 8 >= n) { upper = i; break; }
            }
            // A flashlight cone covers more pixels than an isolated laser line.
            // Blend in a soft clipping guard above 2% white to avoid step changes.
            int clipped=bins[bins.Length-1]+bins[bins.Length-2];
            float white=Smooth(Unit((clipped/(float)n-.02f)/.095f));
            float shoulder=.42f*white;
            return Unit(Math.Max(shoulder,Math.Max(sum/n,.42f*upper/(bins.Length-1))));
        }
        internal const float IrBase=.365f;
        internal static float HeatTarget(float meter,float gain,int floor)
        {
            if(!Valid(meter)||!Valid(gain)||meter<0||gain<=0)return 1;
            // Undo the linear LUT offset before adjusting gain. A selected black
            // level is not scene luminance and should never drive a dark loop.
            float black=Math.Max(12,Math.Min(84,floor));
            float v=Unit((meter*255-black)/(220-black));
            return Math.Max(.36f,Math.Min(1.7f,Target(v,gain)));
        }
        internal static float InfraredTarget(float meter,float gain)
        {
            if(!Valid(meter)||!Valid(gain)||meter<0||gain<=0)return 1;
            const float middle=.105f;
            float next=middle*gain/Math.Max(.01f,meter);
            // A small dead band avoids pumping with EFT grain and narrow beams.
            if(Math.Abs(meter-middle)<.006f)next=gain;
            return Math.Max(.16f,Math.Min(2.85f,next));
        }
        // Invert the bounded WhiteHot transfer curve at the measured midtone.
        internal static float Target(float meter,float gain)
        {
            if(!Valid(meter)||!Valid(gain)||meter<0||gain<=0)return 1;
            float v=Unit(meter);
            const float middle=.17f;
            float target=gain*middle*(1-v)/((1-middle)*Math.Max(.01f,v));
            return Math.Max(.32f,Math.Min(3.35f,target));
        }
        internal static float Adapt(float current, float target, float seconds)
        {
            if(!Valid(current) || current<=0)current=1;
            if(!Valid(target) || target<=0 || !Valid(seconds))return current;
            float rate = target < current ? 34f : 3.8f;
            return current + (target-current) * (1-(float)Math.Exp(-rate*Math.Min(.25f,Math.Max(0,seconds))));
        }
        internal static int Quota(int remaining, int candidates)
            => Math.Min(220, Math.Max(0, remaining) / Math.Max(1, candidates));
        // Reserve capacity for later limbs before refining the current one.
        internal static int Probes(float diameter, float length, int remaining, int parts)
        {
            if (remaining <= 0) return 0;
            int slots = remaining / Math.Max(1, parts);
            if (slots >= 9 && diameter >= 14 && length >= 8) return 9;
            if (slots >= 5 && diameter >= 4) return 5;
            if (slots >= 3 && Math.Max(length,diameter) >= 2.4f) return 3;
            return 1;
        }
        internal struct Span
        {
            internal float Left, Top, Right, Bottom;
            internal bool Valid => Right > Left && Bottom > Top;
            internal float W => Right-Left;
            internal float H => Bottom-Top;
            internal Span(float l,float t,float r,float b)
            { Left=l; Top=t; Right=r; Bottom=b; }
            internal Span Union(Span b) => !Valid ? b : new Span(Math.Min(Left,b.Left), Math.Min(Top,b.Top), Math.Max(Right,b.Right), Math.Max(Bottom,b.Bottom));
            internal Span Crop(float w,float h) => new Span(Math.Max(0, Left), Math.Max(0, Top), Math.Min(w, Right), Math.Min(h, Bottom));
            internal Span Pad(float d) => new Span(Left-d,Top-d,Right+d,Bottom+d);
        }
        internal static Span Follow(Span last, Span fresh, float elapsed, float slack)
        {
            // Always translate with the current measurement. Dampen only small
            // residual edge changes, with a hard bound on latency. When the
            // visible extent collapses (cover), drop the old edge immediately.
            if (!last.Valid || !fresh.Valid || elapsed <= 0 || elapsed > .12f ||
                Math.Abs(last.W-fresh.W) > fresh.W*.28f || Math.Abs(last.H-fresh.H) > fresh.H*.28f ||
                Math.Abs(last.Left-fresh.Left) > fresh.W*.5f || Math.Abs(last.Top-fresh.Top) > fresh.H*.5f)
                return fresh;
            float a = (float)Math.Exp(-elapsed * 17);
            float Step(float prev, float now) => now + Math.Max(-slack, Math.Min(slack, (prev-now)*a));
            return new Span(Step(last.Left,fresh.Left), Step(last.Top,fresh.Top), Step(last.Right,fresh.Right), Step(last.Bottom,fresh.Bottom));
        }
        // A measured projected capsule. Samples 0/1/2 are centre / end A /
        // end B, 3/4 are lateral, 5..8 are the two off-axis pairs at A/B.
        internal struct Strip
        {
            internal float X,Y,U,V,Radius,Half;
            internal int Count;
            uint routes;
            internal Strip(float ax,float ay,float bx,float by,float radius,int count)
            {
                X=(ax+bx)*.5f; Y=(ay+by)*.5f;
                float dx=bx-ax,dy=by-ay;
                float len=(float)Math.Sqrt(dx*dx+dy*dy);
                Half=len*.5f;
                U=len>.001f ? dx/len : 0; V=len>.001f ? dy/len : 1;
                Radius=radius;
                Count=count;
                routes=uint.MaxValue; // unknown is blocked
            }
            internal void Set(int i,Path material)
            {
                int shift=i*2;
                routes=(routes & ~(3u << shift)) | ((uint)material << shift);
            }
            internal Path At(int i) => (Path)((routes>>(2*i)) & 3);
            internal bool Visible => routes!=uint.MaxValue && Count>0;
            internal Span Bounds
            {
                get
                {
                    float x=Math.Abs(U)*Half+Radius*1.72f;
                    float y=Math.Abs(V)*Half+Radius*1.72f;
                    return new Span(X-x,Y-y,X+x,Y+y);
                }
            }
            internal static int Row(int i) => i==1||i==5||i==6 ? -1 : i==2||i==7||i==8 ? 1 : 0;
            internal static int Side(int i) => i<3 ? 0 : (i&1)==1 ? -1 : 1;
            internal byte Signal(float x,float y)=>Signal(x,y,out _);
            internal byte Signal(float x,float y,out Path material)
            {
                material=Path.Blocked;
                float dx=x-X,dy=y-Y;
                float s=dx*U+dy*V,t=dy*U-dx*V;
                float end=Math.Max(0,Math.Abs(s)-Half);
                float r2=(end*end+t*t)/(Radius*Radius);
                if (r2>=2.95f) return 0;
                int index=0;
                if (Count>=3)
                {
                    float along=Math.Abs(s)/(.5f*Half+.28f*Radius);
                    float across=Math.Abs(t)/(.325f*Radius);
                    if (along>1) index=s<0 ? 1 : 2;
                    if (Count>=5 && across>1)
                    {
                        if (Count==9 && index!=0) index=(index==1?5:7)+(t<0?0:1);
                        else if (across>along || index==0) index=t<0?3:4;
                    }
                }
                Path p=material=At(index);
                if (p==Path.Blocked) return 0;
                // The blurred lobes flatten and widen behind transmissive
                // surfaces. Overlaps are resolved with max, never additive.
                float shape=p==Path.Clear ? Smooth(Unit((1.045f-r2)*2.1f)) :
                    p==Path.Glass ? Smooth(Unit(1-r2/1.76f)) : Smooth(Unit(1-r2/2.95f));
                return (byte)(255*Kit.Opacity(p)*shape*(1-.12f*Unit(r2))+.5f);
            }
        }
        // Fixed-size alpha plane per reusable display slot. All exposure and
        // occlusion decisions are made afresh. No cached marks after a miss.
        internal sealed class Plane
        {
            internal const int W=64,H=96;
            internal readonly byte[] Pixels=new byte[W*H];
            internal Span Texture, Detected;
            internal bool Render(Strip[] items,int n,float screenW,float screenH,float sensitivity=1,float accent=1)
            {
                Array.Clear(Pixels,0,Pixels.Length);
                Texture=Detected=default;
                for(int i=0;i<n;++i)
                    if(items[i].Visible) Texture=Texture.Union(items[i].Bounds);
                Texture=Texture.Pad(1).Crop(screenW,screenH);
                if(n==0||!Texture.Valid) return false;
                float dx=Texture.W/W,dy=Texture.H/H;
                int x0=W,y0=H,x1=-1,y1=-1;
                for(int i=0;i<n;++i)
                {
                    ref Strip strip=ref items[i];
                    if(!strip.Visible) continue;
                    Span b=strip.Bounds;
                    int l=Math.Max(0,(int)((b.Left-Texture.Left)/dx));
                    int r=Math.Min(W-1,(int)((b.Right-Texture.Left)/dx));
                    int t=Math.Max(0,(int)((b.Top-Texture.Top)/dy));
                    int btm=Math.Min(H-1,(int)((b.Bottom-Texture.Top)/dy));
                    for(int y=t;y<=btm;++y)
                    {
                        int offset=(H-1-y)*W;
                        float cy=Texture.Top+(y+.5f)*dy;
                        for(int x=l;x<=r;++x)
                        {
                            byte v=strip.Signal(Texture.Left+(x+.5f)*dx,cy,out var material);
                            if(sensitivity!=1)v=(byte)Math.Max(0,Math.Min(255,(int)(v*sensitivity+.5f)));
                            byte drawn=material==Path.Clear?(byte)(v*accent+.5f):v;
                            if(drawn>Pixels[offset+x])Pixels[offset+x]=drawn;
                            if(v<16)continue;
                            if(x<x0)x0=x; if(x>x1)x1=x;
                            if(y<y0)y0=y; if(y>y1)y1=y;
                        }
                    }
                }
                if(x1<x0 || y1<y0)return false;
                Detected=new Span(Texture.Left+x0*dx,Texture.Top+y0*dy,Texture.Left+(x1+1)*dx,Texture.Top+(y1+1)*dy);
                return true;
            }
        }
    }
}
