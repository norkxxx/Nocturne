using System;
using System.IO;
using UnityEngine;

namespace Nocturne
{
    // The PCM buffer survives a Unity audio reset. A non-null native clip can have
    // zero samples after loading a raid, so create it only at playback time.
    internal sealed class PaRecording
    {
        internal readonly float[] pcm;
        internal readonly int channels, rate;
        internal int Samples => pcm.Length / channels;
        internal float Duration => Samples / (float)rate;
        internal PaRecording(float[] data, int channels, int rate)
        {
            this.pcm=data;
            this.channels=channels;
            this.rate=rate;
        }
        internal bool Valid(AudioClip clip) => clip && clip.samples==Samples &&
            clip.channels==channels && clip.frequency==rate && Math.Abs(clip.length-Duration)<.05f;

        internal AudioClip CreateClip()
        {
            var clip=AudioClip.Create("N.O.C. PA",Samples,channels,rate,false);
            try
            {
                if (!clip || !clip.SetData(pcm,0) || !Valid(clip))
                    throw new InvalidDataException("Unity rejected PA data or returned an invalid duration");
                return clip;
            }
            catch
            {
                if (clip) UnityEngine.Object.Destroy(clip);
                throw;
            }
        }
        internal static PaRecording Join(PaRecording signal, PaRecording speech)
        {
            if (signal==null) return speech;
            if (speech==null) return signal;
            if (signal.rate!=speech.rate || signal.channels!=speech.channels)
                throw new InvalidDataException("PA sample rate or channel mismatch");
            int gap=(int)Math.Round(signal.rate*.160)*signal.channels;
            var data=new float[signal.pcm.Length+gap+speech.pcm.Length];
            signal.pcm.CopyTo(data,0);
            speech.pcm.CopyTo(data,signal.pcm.Length+gap);
            return new PaRecording(data,signal.channels,signal.rate);
        }
        internal static PaRecording Read(Stream stream)
        {
            if (stream==null || stream.Length>12*1024*1024) throw new InvalidDataException("Missing or oversized PA file");
            using (var f=new BinaryReader(stream,System.Text.Encoding.ASCII,true))
            {
                if (f.ReadUInt32()!=0x46464952 || f.ReadUInt32()!=stream.Length-8 || f.ReadUInt32()!=0x45564157)
                    throw new InvalidDataException("Expected RIFF/WAVE");
                int channels=0,rate=0;
                while (stream.Position+8<=stream.Length)
                {
                    var id=f.ReadUInt32();
                    var size=f.ReadUInt32();
                    long end=stream.Position+size+(size&1);
                    if (end>stream.Length) throw new InvalidDataException("Truncated WAV");
                    if (id==0x20746d66)
                    {
                        if (size<16 || f.ReadUInt16()!=1) throw new InvalidDataException("Requires PCM");
                        channels=f.ReadUInt16();
                        rate=f.ReadInt32();
                        if (channels<1 || channels>2 || rate<8000 || rate>96000 ||
                            f.ReadInt32()!=2*rate*channels || f.ReadUInt16()!=2*channels || f.ReadUInt16()!=16)
                            throw new InvalidDataException("Requires 16-bit PCM");
                    }
                    else if (id==0x61746164 && channels>0)
                    {
                        if (size<2 || size%(2*channels)!=0 || size>90*rate*channels)
                            throw new InvalidDataException("Invalid PA sample count");
                        var data=new float[size/2];
                        bool audible=false;
                        for (int i=0;i<data.Length;i++)
                        {
                            data[i]=f.ReadInt16()/32768f;
                            audible |= Math.Abs(data[i])>.0001f;
                        }
                        if (!audible) throw new InvalidDataException("Silent PA file");
                        return new PaRecording(data,channels,rate);
                    }
                    stream.Position=end;
                }
                throw new InvalidDataException("Missing PCM data");
            }
        }
    }

    public partial class Plugin
    {
        PaRecording ReadPa(string name, bool optional=false, bool embedded=false)
        {
            if (!embedded)
            {
                try
                {
                    string path=Media(name);
                    if (File.Exists(path))
                        using (var f=File.OpenRead(path)) return PaRecording.Read(f);
                }
                catch(Exception e) { Logger.LogWarning("NOC PA / "+name+" / "+e.Message); }
            }
            if (optional) return null;
            Logger.LogWarning("NOC PA / embedded "+name);
            using (var f=typeof(Plugin).Assembly.GetManifestResourceStream("Nocturne."+name))
                return PaRecording.Read(f);
        }
        void RestoreAnnouncements()
        {
            var cue=ReadPa("noc-alert.wav");
            PaRecording Pair(string name,bool optional=false)
            {
                var voice=ReadPa(name,optional);
                if (voice==null) return null;
                try { return PaRecording.Join(cue,voice); }
                catch(InvalidDataException e)
                {
                    Logger.LogWarning("NOC PA / "+name+" / "+e.Message);
                    if (optional) return null;
                    return PaRecording.Join(ReadPa("noc-alert.wav",embedded:true),ReadPa(name,embedded:true));
                }
            }
            broadcast=Pair("noc-pa.wav");
            sweepVoice[0]=Pair("noc-sweep.wav");
            for (int i=1;i<=3;i++) sweepVoice[i]=Pair("noc-sweep-"+i+".wav",true);
            Logger.LogInfo($"NOC PA ready / PCM / normal {broadcast.Duration:F3}s / sweep {sweepVoice[0].Duration:F3}s");
        }
    }
}
