using System;
using UnityEngine;
using UnityEngine.Rendering;
namespace Nocturne
{
    // Attach only while measuring an active local Q4. One readback in flight.
    public sealed class Exposure : MonoBehaviour
    {
        Action<float> sample;
        readonly int[] histogram=new int[32];
        public void Request(Action<float> target)
        {
            sample=target;
        }
        void OnDisable()
        {
            var action=sample;
            sample=null;
            action?.Invoke(-1);
        }
        // Never join Unity's image-effect chain. Adding/removing a pass on
        // sample frames changes the final render target's Y orientation.
        void OnPostRender()
        {
            var done=sample;
            sample=null;
            if (done==null) return;
            RenderTexture tmp=null;
            var old=RenderTexture.active;
            // Direct backbuffer or unresolved MSAA: stay at manual brightness.
            if(!old || old.antiAliasing>1){done(-1);return;}
            try
            {
                tmp=RenderTexture.GetTemporary(32,18,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                Graphics.Blit(old,tmp);
                var hold=tmp;
                AsyncGPUReadback.Request(hold,0,TextureFormat.RGBA32, request =>
                {
                    float value=-1;
                    try
                    {
                        if (!request.hasError && this)
                        {
                            Array.Clear(histogram,0,histogram.Length);
                            var data=request.GetData<Color32>();
                            float sum=0;
                            for(int i=0;i<data.Length;i++)
                            {
                                Color32 c=data[i];
                                float l=(c.r*.2126f+c.g*.7152f+c.b*.0722f)/255;
                                ++histogram[Math.Min(31,(int)(32*l))];
                                sum+=l;
                            }
                            value=Q4Signal.Meter(histogram,data.Length,sum);
                        }
                    }
                    catch (Exception) { value=-1; }
                    finally { RenderTexture.ReleaseTemporary(hold); }
                    done(value);
                });
                tmp=null; // the callback owns it
            }
            catch(Exception) { done(-1); }
            finally
            {
                if(tmp) RenderTexture.ReleaseTemporary(tmp);
                RenderTexture.active=old;
            }
        }
    }
}
