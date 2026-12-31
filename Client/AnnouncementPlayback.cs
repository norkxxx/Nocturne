using EFT;
using EFT.UI;
using EFT.Communications;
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
        AudioClip liveClip;
        Deployment paTest;
        AudioSource CreateSpeaker()
        {
            var speaker=new GameObject("NOC / PA direct");
            speaker.transform.SetParent(transform,false);
            var source=speaker.AddComponent<AudioSource>();
            source.playOnAwake=false;
            return source;
        }
        void StopWarning()
        {
            if (pa) { pa.Stop(); pa.clip=null; }
            if (horn) { horn.Stop(); horn.clip=null; }
            if (liveClip) Destroy(liveClip);
            liveClip=null;
        }
        void AlertNote(Deployment d,string status,bool finish=false,string info="")
        {
            d.audio.status=status;
            if (finish) d.audio.checking=false;
            var text="PA "+status+" / group "+d.wave+" / "+(d==paTest?"test":d.manual?"manual":"timer")+info;
            Trace(d,text);
            Logger.LogInfo("NOC / "+d.map+" / "+text);
            if (finish && d==mission && (status=="FAILED" || status=="NO CLIP" || status=="UNVERIFIED"))
                Guard(()=>NotificationManager.DisplayWarningNotification(
                    TextNoc("N.O.C. — вызов отряда","N.O.C. — squad requested"),EFT.Communications.ENotificationDurationType.Long));
        }
        // Test uses the exact same playback path without touching the active wave.
        string TestWarning()
        {
            if (mission?.audio.checking==true || (pa && pa.isPlaying) || paTest!=null)
                return TextNoc("Оповещение уже звучит","PA already active");
            if (!announcement.Value) return "PA OFF";
            if (loudness.Value<=0) return "PA MUTED";
            if (AudioListener.pause) return "PA / listener paused";
            paTest=new Deployment { map="test",wave=0,voice=broadcast,start=Time.time };
            StartWarning(paTest,0);
            return $"PA TEST / {paTest.audio.status} / {paTest.audio.length:F2}s / volume {loudness.Value:F2} / listener {AudioListener.volume:F2}";
        }
        void StopTest()
        {
            if (paTest==null) return;
            paTest.stop.Dispose();
            paTest=null;
            StopWarning();
        }
        void TickTest()
        {
            if (paTest==null) return;
            MonitorAlert(paTest,Time.time-paTest.start);
            if (!paTest.audio.checking) StopTest();
        }
        void StartWarning(Deployment d,float now)
        {
            if (d!=paTest) StopTest();
            if (d.voice==null)
            {
                Guard(RestoreAnnouncements);
                d.voice=d==paTest?broadcast:ForRaid(d.state);
            }
            if (d.voice==null)
            {
                d.lastAlert=Math.Max(d.lastAlert,now+lead.Value);
                AlertNote(d,"NO CLIP",true);
                return;
            }
            BeginAlert(d,now);
        }
        void BeginAlert(Deployment d,float now)
        {
            var a=d.audio;
            a.attempts++;
            a.checking=true;
            a.began=a.moved=a.lastCheck=now;
            a.cursor=0;
            a.length=d.voice.Duration;
            d.lastAlert=Math.Max(d.lastAlert,now+Math.Max(lead.Value,a.length+.4f));
            try
            {
                StopAudition();
                StopWarning();
                if (a.attempts>1 || !pa || !pa.gameObject.activeInHierarchy)
                {
                    if (pa) Destroy(pa.gameObject);
                    pa=CreateSpeaker();
                }
                liveClip=d.voice.CreateClip();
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
                pa.clip=liveClip;
                pa.Play();
                Trace(d,"ALERT");
                AlertNote(d,a.attempts==1?"START":"RETRY",false,
                    $" / volume {pa.volume:F2} / listener {AudioListener.volume:F2} / {liveClip.length:F3}s / {liveClip.samples} samples");
            }
            catch(Exception e)
            {
                Logger.LogWarning("NOC PA source failed / "+e.Message);
                AlertNote(d,"SOURCE ERROR");
                return;
            }
            if (horn && spatial.Value && d.anchorSet) Guard(() =>
            {
                horn.transform.position=d.anchor+Vector3.up*3;
                horn.volume=loudness.Value*.22f;
                horn.clip=liveClip;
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
                StopWarning();
                AlertNote(d,announcement.Value?"MUTED":"OFF",true);
                return;
            }
            if (AudioListener.pause)
            {
                a.began+=dt;
                a.moved+=dt;
                d.lastAlert+=dt;
                return;
            }
            bool valid=d.voice.Valid(liveClip);
            bool playing=valid && pa && pa.enabled && !pa.mute && pa.clip==liveClip && pa.isPlaying;
            bool real=playing && !pa.isVirtual;
            int samples=real ? pa.timeSamples : 0;
            if (samples>a.cursor)
            {
                if (a.cursor==0) AlertNote(d,"PLAYING",false," / sample "+samples);
                a.cursor=samples;
                a.moved=now;
            }
            // A native object can remain alive with zero samples. It must never
            // satisfy the end-of-playback condition, even on the first frame.
            if (valid && now-a.began>=a.length-.12f && (!playing || a.cursor>0))
            {
                AlertNote(d,a.cursor>0?"PLAYED":"UNVERIFIED",true," / last sample "+a.cursor);
                return;
            }
            if (now-a.moved<.9f) return;
            var reason=!valid?"invalid clip":!playing?"stopped":!real?"virtual":"stalled";
            Logger.LogWarning("NOC PA / "+reason+" / try "+a.attempts+" / sample "+a.cursor);
            if (a.attempts==1) BeginAlert(d,now);
            else
            {
                StopWarning();
                AlertNote(d,"FAILED",true," / "+reason);
            }
        }
    }
}
