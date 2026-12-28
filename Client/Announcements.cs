using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.Game.Spawning;
using HarmonyLib;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;
using IOPath = System.IO.Path;
using Rand = System.Random;
namespace Nocturne
{
    public partial class Plugin
    {
        string Media(string file) => IOPath.Combine(IOPath.GetDirectoryName(Info.Location), "Assets", file);
        void Configure()
        {
            const string section = "NOC";
            squad = Config.Bind(section, "Squad", true, "Включить отряд. Отключение отменяет будущий выход. Активная группа и перекрытие сохраняются до конца боя.");
            revenge = Config.Bind(section, "Sweep", true, "Зачистка после четырёх личных убийств NOC.");
            announcement = Config.Bind(section, "PA", true, "Три гудка и объявление N.O.C. Без субтитров.");
            chance = Config.Bind(section, "Spawn chance", 100f, new ConfigDescription("Процент обычных рейдов с N.O.C. На рейды мести не влияет.", new AcceptableValueRange<float>(0, 100)));
            lockExits = Config.Bind(section, "Lock exits", true, "Оставить один выход и переходы до гибели группы.");
            regroup = Config.Bind(section, "Regroup", true, "Бойцы вне боя подтягиваются к старшему.");
            spatial = Config.Bind(section, "PA spatial", true, "Пространственное отражение от громкоговорителя.");
            early = Config.Bind(section, "Sweep earliest", 300, new ConfigDescription("Секунды от начала", new AcceptableValueRange<int>(10, 3600)));
            late = Config.Bind(section, "Sweep latest", 480, new ConfigDescription("Секунды от начала", new AcceptableValueRange<int>(10, 3600)));
            lead = Config.Bind(section, "Warning lead", 12f, new ConfigDescription("Сколько секунд до выхода", new AcceptableValueRange<float>(2, 90)));
            loudness = Config.Bind(section, "PA volume", .65f, new ConfigDescription("Громкость", new AcceptableValueRange<float>(0, 1)));
            foreach (var pair in Operation.Normal)
                times[pair.Key] = Config.Bind("NOC minutes", pair.Key, (float)pair.Value, new ConfigDescription("С начала рейда. Ноль отключает обычный выход.", new AcceptableValueRange<float>(0, 180)));
            pa = CreateSpeaker();
            RestoreAnnouncements();
            var speaker = new GameObject("NOC / PA reflection");
            speaker.transform.SetParent(transform, false);
            horn = speaker.AddComponent<AudioSource>();
            horn.playOnAwake = false;
            horn.priority = 48;
            horn.spatialBlend = 1;
            horn.dopplerLevel = 0;
            horn.minDistance = 40;
            horn.maxDistance = 2000;
            horn.rolloffMode = AudioRolloffMode.Linear;
            speaker.AddComponent<AudioHighPassFilter>().cutoffFrequency = 320;
            speaker.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3900;
        }
        // A Unity audio reset or scene unload can invalidate a previously created clip.
        void RestoreAnnouncements()
        {
            if (!broadcast) broadcast=Join(ReadWav("noc-alert.wav"),ReadWav("noc-pa.wav"));
            if (!sweepVoice[0]) sweepVoice[0]=Join(ReadWav("noc-alert.wav"),ReadWav("noc-sweep.wav"));
            for (int i=1;i<=3;i++)
            {
                if (sweepVoice[i]) continue;
                var custom=ReadWav("noc-sweep-"+i+".wav");
                if (custom) sweepVoice[i]=Join(ReadWav("noc-alert.wav"),custom);
            }
        }
        // Build once before the raid. The gap belongs to the audio clock, independent of FPS.
        AudioClip Join(AudioClip cue, AudioClip voice)
        {
            if (!cue)
                return voice;
            if (!voice)
                return cue;
            try
            {
                if (cue.frequency != voice.frequency || cue.channels != voice.channels)
                    throw new InvalidDataException("Use identical sample rate and channel count for both PA files");
                int gap = Mathf.RoundToInt(cue.frequency * .16f);
                int samples = cue.samples + gap + voice.samples;
                var a = new float[cue.samples * cue.channels];
                var b = new float[voice.samples * voice.channels];
                if (!cue.GetData(a, 0) || !voice.GetData(b, 0))
                    throw new InvalidDataException("Audio data unavailable");
                var joined = new float[samples * cue.channels];
                Array.Copy(a, joined, a.Length);
                Array.Copy(b, 0, joined, (cue.samples + gap) * cue.channels, b.Length);
                var mix = AudioClip.Create("N.O.C. PA", samples, cue.channels, cue.frequency, false);
                if (!mix.SetData(joined, 0))
                {
                    Destroy(mix);
                    throw new InvalidDataException("Could not fill PA clip");
                }
                Destroy(cue);
                Destroy(voice);
                Logger.LogInfo($"NOC PA ready / {samples} samples @ {mix.frequency} Hz");
                return mix;
            }
            catch (Exception e)
            {
                Logger.LogWarning("NOC PA / " + e.Message);
                Destroy(cue);
                return voice;
            }
        }
        AudioClip ReadWav(string name)
        {
            try
            {
                string file = Media(name);
                if (!File.Exists(file))
                    return null;
                if (new FileInfo(file).Length > 12 * 1024 * 1024)
                    throw new IOException("Oversized PA clip");
                using (var f = new BinaryReader(File.OpenRead(file)))
                {
                    string Tag() => new string(f.ReadChars(4));
                    if (Tag() != "RIFF")
                        throw new InvalidDataException();
                    f.ReadUInt32();
                    if (Tag() != "WAVE")
                        throw new InvalidDataException();
                    int channels = 0, rate = 0;
                    while (f.BaseStream.Position + 8 <= f.BaseStream.Length)
                    {
                        string tag = Tag();
                        var size = f.ReadUInt32();
                        long end = f.BaseStream.Position + size;
                        if (end > f.BaseStream.Length)
                            throw new InvalidDataException();
                        if (tag == "fmt ")
                        {
                            if (f.ReadUInt16() != 1)
                                throw new InvalidDataException("Requires PCM");
                            channels = f.ReadUInt16();
                            rate = f.ReadInt32();
                            f.ReadInt32();
                            f.ReadUInt16();
                            if (f.ReadUInt16() != 16 || channels < 1 || channels > 2 || rate < 8000 || rate > 96000)
                                throw new InvalidDataException("Requires 16 bit PCM");
                        }
                        else if (tag == "data" && channels > 0)
                        {
                            int count = (int)size / 2;
                            if (count == 0 || count > rate * channels * 45 || count % channels != 0)
                                throw new InvalidDataException();
                            var raw = new float[count];
                            for (int i = 0; i < count; i++)
                                raw[i] = f.ReadInt16() / 32768f;
                            var clip = AudioClip.Create(name, count / channels, channels, rate, false);
                            if (!clip.SetData(raw, 0))
                            {
                                Destroy(clip);
                                throw new InvalidDataException("PA samples rejected");
                            }
                            return clip;
                        }
                        f.BaseStream.Position = end + (size & 1);
                    }
                }
            }
            catch (Exception e) { Logger.LogWarning(name + " " + e.Message); }
            return null;
        }
    }
}
