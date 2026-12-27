using System.Reflection;
using System.Security.Cryptography;

namespace Nocturne.Recovery;
// Verify only the fixed list of NOCTURNE files. Never follow paths supplied by the manifest.
internal static class Installation
{
    const string Plugin="BepInEx/plugins/Nocturne/", Server="SPT_Runtime/user/mods/Nocturne/";
    static readonly string[] Expected=[
        Plugin+"Nocturne.dll",Server+"Nocturne.Server.dll",
        Plugin+"Assets/nocturne.geo",Plugin+"Assets/noc-albedo.tga",Plugin+"Assets/noc-normal.tga",
        Plugin+"Assets/noc-finish.tga",Plugin+"Assets/black-clearance.png",Plugin+"Assets/NOC.png",
        Plugin+"Assets/noc-alert.wav",Plugin+"Assets/noc-pa.wav",Plugin+"Assets/noc-sweep.wav"
    ];
    internal static int Verify(string root)
    {
        string path=Path.Combine(root,"Tools/Nocturne/runtime.sha256");
        var expected=new Dictionary<string,string>(StringComparer.Ordinal);
        if (!File.Exists(path) || new FileInfo(path).Length>8192) {
            Console.Error.WriteLine("FAIL  Tools/Nocturne/runtime.sha256");return 1;
        }
        foreach(var line in File.ReadLines(path))
        {
            if(line.Length<=66 || line[64]!=' ' || line[65]!=' ' || !line[..64].All(Uri.IsHexDigit)
                || !Expected.Contains(line[66..]) || !expected.TryAdd(line[66..],line[..64]))
            {
                Console.Error.WriteLine("FAIL  Invalid release manifest / повреждён список файлов");return 1;
            }
        }
        int errors=0,custom=0;
        var version=typeof(Installation).Assembly.GetName().Version;
        Console.WriteLine($"NOCTURNE {version?.ToString(3)} / read-only check / проверка установки");
        foreach(var name in Expected)
        {
            string target=Path.Combine(root,name);
            string? why=null;
            try
            {
                if(!expected.ContainsKey(name)) why="MANIFEST";
                else if(!File.Exists(target)) why="MISSING";
                else if(name.EndsWith(".dll") && AssemblyName.GetAssemblyName(target).Version!=version) why="VERSION";
                else
                {
                    using var file=File.OpenRead(target);
                    if(!Convert.ToHexString(SHA256.HashData(file)).Equals(expected[name],StringComparison.OrdinalIgnoreCase))
                    {
                        if(name.EndsWith(".wav") && Voice(file))
                        {
                            custom++;
                            Console.WriteLine($"CUSTOM AUDIO  {name}");
                            continue;
                        }
                        why="CONTENT";
                    }
                }
            }
            catch(Exception e) when(e is IOException or BadImageFormatException or UnauthorizedAccessException)
            { why="UNREADABLE"; }
            if(why!=null){errors++;Console.WriteLine($"FAIL  {why}  {name}");}
            else Console.WriteLine("OK  "+name);
        }
        var options=new EnumerationOptions{RecurseSubdirectories=true,MaxRecursionDepth=12,IgnoreInaccessible=false,
            AttributesToSkip=FileAttributes.ReparsePoint,MatchCasing=MatchCasing.CaseInsensitive};
        foreach(var (folder,primary) in new[]{("BepInEx/plugins",Expected[0]),("SPT_Runtime/user/mods",Expected[1])})
        {
            string from=Path.Combine(root,folder);
            if(!Directory.Exists(from))continue;
            string full=Path.GetFullPath(Path.Combine(root,primary));
            foreach(string candidate in Directory.EnumerateFiles(from,Path.GetFileName(primary),options))
            {
                if(string.Equals(Path.GetFullPath(candidate),full,OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal))continue;
                Console.WriteLine("FAIL  DUPLICATE  "+Path.GetRelativePath(root,candidate));errors++;
            }
        }
        Console.WriteLine($"Checked {Expected.Length} files / errors {errors} / custom audio {custom}");
        Console.WriteLine(errors==0?"Проверка файлов пройдена. / File check passed.":"Проверь строки FAIL. / Review the FAIL lines.");
        return errors==0?0:1;
    }
    static bool Voice(Stream file)
    {
        if(file.Length<46||file.Length>24_000_000)return false;
        file.Position=0;
        using var r=new BinaryReader(file,System.Text.Encoding.ASCII,true);
        if(r.ReadUInt32()!=0x46464952||r.ReadUInt32()!=file.Length-8||r.ReadUInt32()!=0x45564157)return false;
        bool fmt=false,pcm=false;
        while(file.Position+8<=file.Length)
        {
            var id=r.ReadUInt32();var size=r.ReadUInt32();
            long end=file.Position+size+(size&1);
            if(end>file.Length)return false;
            if(id==0x20746d66&&size>=16)
                fmt=r.ReadUInt16()==1&&r.ReadUInt16()==1&&r.ReadUInt32()==24000&&r.ReadUInt32()==48000&&r.ReadUInt16()==2&&r.ReadUInt16()==16;
            if(id==0x61746164)pcm=size>=2&&(size&1)==0;
            file.Position=end;
        }
        return fmt && pcm;
    }
}
