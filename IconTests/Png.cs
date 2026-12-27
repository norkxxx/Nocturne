// Minimal non-interlaced RGBA decoder for the release assets. No image library needed.
using System.Buffers.Binary;
using System.IO.Compression;
using UnityEngine;
namespace Nocturne;
internal static class Png
{
    static int Number(byte[] b,int at)=>BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(at,4));
    public static Color32[] Read(byte[] data,out int w,out int h)
    {
        w=Number(data,16); h=Number(data,20);
        if(data[24]!=8||data[25]!=6||data[28]!=0||w<1||w>2048||h<1||h>2048)
            throw new InvalidDataException("Expected 8 bit RGBA");
        using var buffer=new MemoryStream();
        for(int i=8;i+12<=data.Length;)
        {
            int length=Number(data,i);
            if(length<0||length>data.Length-i-12)throw new InvalidDataException();
            if(Number(data,i+4)==0x49444154)buffer.Write(data,i+8,length);
            i+=length+12;
        }
        buffer.Position=0;
        using var stream=new ZLibStream(buffer,CompressionMode.Decompress);
        var rgba=new Color32[w*h];var a=new byte[4*w+4];var b=new byte[a.Length];
        static int Predictor(int type,int left,int up,int diag)
        {
            int p=left+up-diag,dx=Math.Abs(p-left),dy=Math.Abs(p-up),dz=Math.Abs(p-diag);
            return type switch{0=>0,1=>left,2=>up,3=>(left+up)/2,4=>dx<=dy&&dx<=dz?left:dy<=dz?up:diag,_=>throw new InvalidDataException()};
        }
        for(int y=0;y<h;y++)
        {
            int type=stream.ReadByte();
            stream.ReadExactly(a.AsSpan(4));
            for(int i=4;i<a.Length;i++)a[i]=unchecked((byte)(a[i]+Predictor(type,a[i-4],b[i],b[i-4])));
            for(int x=0;x<w;x++){
                int k=4*x+4;
                rgba[(h-1-y)*w+x]=new(a[k],a[k+1],a[k+2],a[k+3]);
            }
            (a,b)=(b,a);
        }
        if(stream.ReadByte()!=-1)throw new InvalidDataException();
        return rgba;
    }
}
