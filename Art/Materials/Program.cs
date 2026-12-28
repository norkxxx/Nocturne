// Offline deterministic PBR bake for NOCTURNE. No runtime noise generation.
// TGA type 2, BGRA, bottom-left, linear normal and surface data, sRGB albedo.
using static System.Math;
const int tile = 512, size = 4 * tile;
// Retained for reproducing historical comparisons only. Never replace the 4K kit.
string dir = Path.Combine(args.Length == 1 ? args[0] : ".", "Legacy2K");
Console.WriteLine("Legacy 2K study in " + dir + ". For current assets run bash Art/Weave.sh.");
Directory.CreateDirectory(dir);
var palette = new (uint ink, int metal, int gloss, string type)[] {
    (0x1e1b1e, 74, 84, "ceramic"), (0x393639, 103, 105, "ceramic"),
    (0x171518, 9, 55, "rubber"), (0x504d50, 151, 137, "steel"),
    (0x181518, 0, 63, "fabric"), (0x262225, 1, 72, "webbing"),
    (0xb6aaa0, 211, 155, "steel"), (0xc79962, 136, 135, "steel"),
    (0x5b3e2d, 123, 194, "glass"), (0x583628, 149, 208, "glass"),
    (0x151215, 0, 39, "fabric"), (0x0e0d10, 0, 30, "fabric"),
    (0x383538, 56, 76, "ceramic"), (0x343135, 0, 44, "fabric"),
    (0x050405, 0, 20, "rubber"), (0x252124, 3, 73, "leather")};
var diffuse = new byte[size * size * 4];
var normals = new byte[diffuse.Length];
var surface = new byte[diffuse.Length];
static byte Byte(double v) => (byte)Clamp((int)Round(v), 0, 255);
static double Noise(int x, int y, int seed)
{
    uint v = unchecked((uint)(x * 113693 + y * 84143 + seed * 9597991 + 29375471));
    v ^= v >> 16;
    v *= 0x7feb352du;
    v ^= v >> 15;
    v *= 0x846ca68bu;
    v ^= v >> 16;
    return (v & 65535) / 32767.5 - 1;
}
static void Put(byte[] dst, int a, double r, double g, double b, double alpha)
{
    dst[a] = Byte(b);
    dst[a + 1] = Byte(g);
    dst[a + 2] = Byte(r);
    dst[a + 3] = Byte(alpha);
}
for (int k = 0; k < palette.Length; k++)
{
    var (ink, metal, gloss, type) = palette[k];
    int cols=0,rows=0;
    float[] relief=Array.Empty<float>();
    if(k is 10 or 11) {
        string part=k==10 ? "sleeve" : "thigh";
        using var field=new BinaryReader(typeof(Program).Assembly.GetManifestResourceStream(part+".relief")!);
        cols=field.ReadInt32(); rows=field.ReadInt32();
        relief=new float[checked(cols*rows)];
        for(int i=0;i<relief.Length;i++)relief[i]=field.ReadSingle();
    }
    double Depth(int x,int y) {
        double i=((x+.5)/tile-.11)/.78*cols;
        double j=Clamp((.89-(y+.5)/tile)/.78,0,1)*(rows-1);
        int start=(int)Floor(i), row=Min(rows-2,(int)j);
        double h=i-start,t=j-row;
        int left=(start+cols)%cols,right=(left+1)%cols;
        double Line(int n)=>relief[n*cols+left]*(1-h)+relief[n*cols+right]*h;
        return Line(row)*(1-t)+Line(row+1)*t;
    }
    var scuff=new double[tile*tile];
    if(type=="ceramic"||type=="steel"){
        for(int i=0;i<350;i++){
            double x0=(.5+.49*Noise(i,4,k))*tile, y0=(.5+.49*Noise(i,5,k))*tile,
                angle=Noise(i,8,k)*PI;
            int len=5+(int)(42*Pow(Abs(Noise(i,7,k)),3));
            for(int j=0;j<len;j++){
                int ix=(int)(x0+j*Cos(angle)),iy=(int)(y0+j*Sin(angle)+Noise(i,j,k)*.31);
                if(ix>=0 && ix<tile && iy>=0 && iy<tile)
                    scuff[iy*tile+ix]=.81*Sin(PI*j/len)*(.84+.6*Noise(i+12,j,k+151));
            }
        }
    }
    double Height(int x, int y)
    {
        double n = Noise(x, y, k), coarse = Noise(x >> 2, y >> 2, k);
        if (k is 10 or 11) {
            // The thread direction rolls with the surface. Keep microrelief
            // and the broad, geometric fold separate at grazing angles.
            double q=Depth(x,y), bias=.56*q+.17*Sin(y*.058);
            return .062*Cos(x*1.35+bias)*Cos(y*1.19-bias)
                +.037*Cos((x-y)*.77+bias)+.057*n+.021*Cos((x+2*y)*.39)
                +.132*q+.026*Sin(.36*y+x*.13+2.6*q);
        }
        // Alternating thread crowns, ribbed strap fibres, horizontal machining and fine cast grain.
        return type switch
        {
            "fabric" => .079 * Cos(x * 1.31) * Cos(y * 1.31) + .046 * Cos((x - y) * .81) + .059 * n + .028 * Cos((x+2*y)*.39),
            "webbing" => .112 * Cos(y * 1.23) + .051 * Sin((2*x + y) * .78) + .059 * n + .031 * Cos((x-y*.38)*.36),
            "steel" => .043 * Noise(x >> 5, y, k) + .018 * n,
            "ceramic" => .029 * n + .011 * coarse + .007 * Noise(x>>4,y,k),
            "leather" => .083 * n + .072 * coarse + .043 * Sin(x*.79+1.5*Cos(y*.6)+coarse) * Cos(y*.51+Sin(.93*x)),
            "rubber" => .061 * n + .035 * coarse,
            _ => 0
        };
    }
    for (int y = 0; y < tile; y++)
        for (int x = 0; x < tile; x++)
        {
            int a = 4 * ((k / 4 * tile + y) * size + k % 4 * tile + x);
            double h = Height(x, y), grain = Noise(x, y, k);
            double var = 0;
            foreach (int pitch in new[]{ 6, 19, 41, 81 })
            {
                double a1 = x % pitch / (double)pitch, b1 = y % pitch / (double)pitch;
                int u = x / pitch, v = y / pitch;
                double Sample(int di,int dj) => Noise(u+di,v+dj,k+pitch);
                var += (1-a1)*((1-b1)*Sample(0,0)+b1*Sample(0,1))+a1*((1-b1)*Sample(1,0)+b1*Sample(1,1));
            }
            double dx = Height(x - 1, y) - Height(x + 1, y), dy = Height(x, y - 1) - Height(x, y + 1);
            double norm = 127.5 / Sqrt(1 + dx * dx + dy * dy);
            double brightness = 1 + h * .84 + (type == "glass" ? 0 : .044 * grain);
            brightness+=scuff[y*tile+x];
            if (type!="glass") brightness += (type=="ceramic" ? .049 : .063) * var;
            if (type=="ceramic" && grain>.995 && var>.73) brightness+=.88;
            if(type=="fabric" && (x%43==2 || y%43==2)) brightness+=.064;
            double polish=0;
            if(k is 10 or 11){
                // Local fibre compaction in the troughs. Sheen increases gradually
                // towards the convex portions of each garment.
                double arc=Depth(x,y);
                double valley=Max(-arc,0),crown=Max(arc,0);
                brightness*=(k==10?.66:.84)-.74*valley+(k==10?1.18:.57)*crown;
                polish=Clamp(14*crown-18*valley,-17,18);
            }
            if(k==9){
                double u=((x+.5)/tile-.5)*42,v=((y+.5)/tile-.5)*42;
                double r=Sqrt(u*u+v*v);
                brightness=.21+.61*Exp(-Pow((r-12.31)/3.12,2));
                brightness+=.29*Cos(Atan2(v,u)*16)*Exp(-Pow((r-12.1)/2.41,2));
                foreach(double rim in new[]{6.2,9.3,12.7,14.7})
                    brightness+=.35*Exp(-Pow((r-rim)/.16,2));
                brightness+=1.74*Exp(-Pow((u+6-.28*v)/2.31,2)-Pow((v-6)/3.74,2));
                brightness+=.80*Exp(-Pow((u+3.1)/.85,2)-Pow((v-3.8)/.74,2));
            }
            if(type=="ceramic" && k!=12){
                // Shallow burnishing at the end of each planar projection. Smoothness
                // is stored in the packed surface, so moving lights pick up this edge.
                double s=Max(Abs(x-255.5),Abs(y-255.5))/202.24;
                double rim=Exp(-Pow((s-.982)*44,2));
                double honed=.35*Noise(x>>4,y,k+93)+.28*Sin(y*1.52+x*.033)+.37*var;
                polish=Clamp(8*honed+rim*30-3*var,-17,39);
                brightness+=rim*(.23+.085*var)+.012*honed;
            }
            if(k==12){
                // Common parameterisation for the three plates and the opposite arm.
                // Hardened bevel and dry ceramic face. No direction or scene data.
                double turn=((x+.5)/tile-.5)*12/.78;
                double f=Clamp((.89-(y+.5)/tile)/.78,0,1);
                double ridge=Exp(-Pow((turn-1.2+.15*f)/.285,2));
                double cut=Exp(-Pow((f-.986)/.012,2));
                double wear=Clamp(ridge+cut,0,1);
                metal=Byte(52+130*wear);
                brightness*=1.02+(1.04+.72*Exp(-Pow((f-.51)/.17,2)))*wear+.08*var;
                polish=Clamp(100*wear-7*var, -14,134);
            }
            if(k==8){
                // Concentric iris printed below the outer curved shield in millimetres.
                // UV follows the visor, including across sharp normal boundaries.
                double u=((x+.5)/tile-.5)*111, v=((y+.5)/tile-.5)*88;
                double px=(u-3.6)*1.13, py=v-5.6, r=Sqrt(px*px+py*py), theta=Atan2(py,px);
                double lobe=Exp(-Pow((v-u*.41-3)/15,2)-Pow((u-6)/23,2));
                brightness=.088+.67*lobe+.39*Exp(-Pow((u-17)/10,2)-Pow((v-12)/14,2));
                brightness*=.38+.62*Clamp((32-Abs(u))/11,0,1);
                if (r<10.5){
                    double iris=Clamp((r-5)/4,0,1);
                    double turn=theta*11+.49*r;
                    brightness=.19+.17*iris+.058*Cos(turn)+.037*Sin(theta*43)+.055*Cos(r*4.9);
                    if(r<5.35) brightness=.049+.12*Exp(-Pow((r-4.1)/.75,2))+.10*Max(0,Sin(theta-.5));
                }
                brightness+=(.62+.39*Sin(theta+.86))*Exp(-Pow((r-9.62)/.54,2));
                brightness+=.25*Exp(-Pow((r-7.86)/.40,2))+.32*Exp(-Pow((r-5.6)/.33,2));
                brightness+=1.65*Exp(-Pow((px+2.7)/1.44,2)-Pow((py-3.1)/.80,2));
                brightness+=.36*Exp(-Pow((px-3.8)/.57,2)-Pow((py+2.6)/.84,2));
                double beam=Exp(-Pow((u-10.2-.17*v)/2.47,2)-Pow((v-17)/7.86,2));
                brightness+=2.1*beam+.44*Exp(-Pow((u-8.2-.14*v)/1.13,2)-Pow((v-19)/6.7,2));
                brightness+=.22*Exp(-Pow((u+19-.18*v)/1.8,2)-Pow((v-1)/14,2));
                polish=6*beam-4*var;
            }
            if(type=="leather"){
                brightness+=.078*var+.05*grain;
                gloss=Byte(74+var*11+grain*7);
            }
            Put(diffuse, a, (ink >> 16) * brightness, ((ink >> 8) & 255) * brightness, (ink & 255) * brightness, 255);
            Put(normals, a, 127.5 + norm * dx, 127.5 + norm * dy, 127.5 + norm, 255);
            Put(surface, a, metal, 0, 0, gloss + polish + (type=="glass" ? 0 : var*8 + scuff[y*tile+x]*29) + 29 * h + (type == "glass" ? 0 : 9 * grain));
        }
}
foreach (var (key, bytes) in new[] { ("albedo", diffuse), ("normal", normals), ("finish", surface) })
{
    using var file = new BinaryWriter(File.Create(Path.Combine(dir, "noc-" + key + ".tga")));
    file.Write(new byte[] { 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
    file.Write((ushort)size);
    file.Write((ushort)size);
    file.Write((byte)32);
    file.Write((byte)8);
    file.Write(bytes);
    Console.WriteLine($"{key} {size}x{size}, {bytes.Length} bytes");
}
