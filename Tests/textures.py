"""Smoke-test the client TGA reader outside Unity, dotnet 10 and Python 3."""
from pathlib import Path
import tempfile,subprocess
root=Path(__file__).resolve().parents[1]
src=(root/'Client/Geometry.cs').read_text()
fn=src[src.index('        static Texture2D ReadTexture'):src.index('        static readonly Dictionary<string, Mesh>')]
stub="""using System;
using System.IO;
enum TextureFormat { RGBA32 }
enum FilterMode { Trilinear }
enum TextureWrapMode { Clamp }
static class U { public static void Destroy(object x){} }
class Texture2D {
 public string name; public FilterMode filterMode; public TextureWrapMode wrapMode; public int anisoLevel;
 public bool linear,uploaded; public byte[] rgba;
 public Texture2D(int x,int y,TextureFormat fmt,bool mip,bool lin){
   if(x!=4096 || y!=4096 || !mip || fmt!=TextureFormat.RGBA32) throw new Exception();
   linear=lin;
 }
 public void SetPixelData<T>(T[] pixels,int level,int start){
   if(level!=0 || start!=0) throw new Exception();
   var data=(byte[])(object)pixels;
   if(data.Length!=4*4096*4096)throw new Exception("Size");
   rgba=data;
 }
 public void Apply(bool regen,bool drop){ uploaded=regen&&drop; }
}
class Loader {
 static Stream Resource(int k,string key)=>throw new Exception();
"""+fn+"""
 static void Main(string[] args) {
    var dir=args[0];
    foreach (string key in new[]{"albedo","normal","finish"}){
       var t=ReadTexture(dir,key,key!="albedo");
       if(t.linear!=(key!="albedo") || !t.uploaded || t.anisoLevel!=4)throw new Exception(key);
       var b=File.ReadAllBytes(Path.Combine(dir,"noc-"+key+".tga"));
       for(int i=0;i<t.rgba.Length;i++)
          if(t.rgba[i]!=b[18+((i%2==0)?i^2:i)]) throw new Exception("Channel order");
    }
    var buf=File.ReadAllBytes(Path.Combine(dir,"noc-normal.tga"));
    string test="noc-check.tga";
    void Reject(){
       try{ReadTexture(".","check",true);}catch(InvalidDataException){return;}
       throw new Exception("Malformed map accepted");
    }
    foreach(int i in new[]{0,1,2,12,13,14,15,16,17}){
       buf[i]^=1; File.WriteAllBytes(test,buf);Reject();buf[i]^=1;
    }
    File.WriteAllBytes(test,buf[..^1]); Reject();
    Console.WriteLine("Client TGA reader: all 201,326,592 RGBA bytes verified and ten malformed maps rejected. Mock texture upload.");
 }
}
"""
with tempfile.TemporaryDirectory() as temp:
 p=Path(temp)
 (p/'Reader.csproj').write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework><OutputType>Exe</OutputType><NuGetAudit>false</NuGetAudit></PropertyGroup></Project>')
 (p/'Reader.cs').write_text(stub)
 subprocess.run(['dotnet','run','-c','Release','--',str(root/'Assets')],cwd=temp,check=True)
