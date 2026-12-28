using System;
using UnityEngine;
namespace Nocturne
{
    public partial class Plugin
    {
        sealed class AlertPlayback
        {
            public int attempts, cursor;
            public float began, moved, lastCheck, length;
            public bool checking;
            public string status;
        }
        // Keep the main 2D voice off the shared plugin object. The secondary source
        // is only an echo at the insertion point and may be culled at a distance.
        AudioSource CreateSpeaker()
        {
            var speaker=new GameObject("NOC / PA direct");
            speaker.transform.SetParent(transform,false);
            var source=speaker.AddComponent<AudioSource>();
            source.playOnAwake=false;
            return source;
        }
        void AlertNote(Deployment d,string status,bool finish=false,string info="")
        {
            d.audio.status=status;
            if (finish) d.audio.checking=false;
            var text="PA "+status+" / group "+d.wave+" / "+(d.manual?"manual":"timer")+info;
            Trace(d,text);
            Logger.LogInfo("NOC / "+d.map+" / "+text);
        }
        void BeginAlert(Deployment d,float now)
        {
            var a=d.audio;
            a.attempts++;
            a.checking=true;
            a.began=a.moved=a.lastCheck=now;
            a.cursor=0;
            a.length=d.voice.length;
            d.lastAlert=Math.Max(d.lastAlert,now+Math.Max(lead.Value,d.voice.length+.4f));
            try
            {
                if (a.attempts>1 || !pa || !pa.gameObject.activeInHierarchy)
                {
                    if (pa)
                    {
                        pa.Stop();
                        Destroy(pa.gameObject);
                    }
                    pa=CreateSpeaker();
                }
                pa.enabled=true;
                pa.loop=false;
                pa.mute=false;
                pa.priority=4;
                pa.pitch=1;
                pa.spatialBlend=0;
                pa.dopplerLevel=0;
                pa.bypassEffects=true;
                pa.bypassReverbZones=true;
                pa.volume=loudness.Value;
                pa.clip=d.voice;
                pa.Play();
                Trace(d,"ALERT");
                AlertNote(d,a.attempts==1?"START":"RETRY",false,
                    $" / volume {pa.volume:F2} / listener {AudioListener.volume:F2} / {d.voice.length:F2}s");
            }
            catch(Exception e)
            {
                Logger.LogWarning("NOC PA source failed / "+e.Message);
                AlertNote(d,"SOURCE ERROR");
                return;
            }
            if (horn) Guard(() =>
            {
                horn.Stop();
                if (!spatial.Value) return;
                horn.transform.position=d.anchor+Vector3.up*3;
                horn.volume=loudness.Value*.22f;
                horn.clip=d.voice;
                horn.PlayDelayed(.086f);
            });
        }
        void MonitorAlert(Deployment d,float now)
        {
            var a=d.audio;
            if (!a.checking) return;
            float dt=Math.Max(0,now-a.lastCheck);
            a.lastCheck=now;
            if (!announcement.Value || loudness.Value<=0)
            {
                if (pa) pa.Stop();
                if (horn) horn.Stop();
                AlertNote(d,announcement.Value?"MUTED":"OFF",true);
                return;
            }
            // Respect game pause without using up the warning or forcing listener volume.
            if (AudioListener.pause)
            {
                a.began+=dt;
                a.moved+=dt;
                d.lastAlert+=dt;
                return;
            }
            bool playing=pa && pa.enabled && !pa.mute && pa.clip==d.voice && pa.isPlaying;
            bool real=playing && !pa.isVirtual;
            int samples=real ? pa.timeSamples : 0;
            if (samples>a.cursor)
            {
                if (a.cursor==0) AlertNote(d,"PLAYING",false," / sample "+samples);
                a.cursor=samples;
                a.moved=now;
            }
            // Unity resets timeSamples to zero at natural end. A long frame can skip
            // the entire clip, so avoid replaying a completed announcement.
            if (now-a.began >= a.length-.12f && (!playing || a.cursor>0))
            {
                AlertNote(d,a.cursor>0?"PLAYED":"UNVERIFIED",true," / last sample "+a.cursor);
                return;
            }
            if (now-a.moved<.9f) return;
            string reason=!playing?"stopped":!real?"virtual":"stalled";
            Logger.LogWarning("NOC PA / "+reason+" / try "+a.attempts+" / sample "+a.cursor);
            if (a.attempts==1)
            {
                if (!d.voice)
                {
                    Guard(RestoreAnnouncements);
                    d.voice=ForRaid(d.state);
                }
                if (d.voice)
                {
                    BeginAlert(d,now);
                    return;
                }
            }
            AlertNote(d,"FAILED",true," / "+reason);
        }
    }
}
