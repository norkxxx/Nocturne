using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
namespace Nocturne
{
    internal static class SweepFile
    {
        public static Operation Read(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return new Operation(0);
            if (new FileInfo(path).Length>32) throw new InvalidDataException("Sweep state");
            var parts=File.ReadAllText(path).Trim().Split('|');
            int size=3;
            if (parts.Length>2 || !int.TryParse(parts[0],out int left) ||
                parts.Length==2&&!int.TryParse(parts[1],out size) || size<1 || size>12 || left<0 || left>size)
                throw new InvalidDataException("Sweep state");
            return new Operation(left,size);
        }
        public static void Write(string path,int left,int size)
        {
            if (string.IsNullOrEmpty(path) || size<1 || size>12 || left<0 || left>size)
                throw new InvalidDataException("Sweep state");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+".tmp";
            try {
                var bytes = System.Text.Encoding.ASCII.GetBytes(left==0 || size==3?left.ToString():left+"|"+size);
                using (var stream = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None)) {
                    stream.Write(bytes,0,bytes.Length);
                    stream.Flush(true);
                }
                if (File.Exists(path)) File.Replace(tmp,path,null); else File.Move(tmp,path);
            } finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
    }
}
