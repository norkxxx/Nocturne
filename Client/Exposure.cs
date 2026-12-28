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
        Camera owner;
        CommandBuffer bridge;
        RenderTexture mirror;
        bool unavailable;
        public void Request(Camera camera,Action<float> target)
        {
            owner=camera;
            sample=target;
        }

        // A direct backbuffer has no RenderTexture.active. Copy the camera colour
        // into a tiny, private target in a stable pass. Never blit into the scene.
        // Leave the pass installed until the camera or channel is released.
        bool Attach()
        {
            if(!owner || unavailable)return false;
            try
            {
                mirror=new RenderTexture(64,36,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                if(!mirror.Create())throw new InvalidOperationException("GPU meter surface");
                bridge=new CommandBuffer{name="NOCTURNE / Q4 luminance"};
                bridge.Blit(BuiltinRenderTextureType.CameraTarget,mirror);
                bridge.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
                owner.AddCommandBuffer(CameraEvent.AfterImageEffects,bridge);
                return true;
            }
            catch(Exception e)
            {
                unavailable=true;
                Debug.LogWarning("NOCTURNE / Q4 fixed gain: "+e.Message);
                Detach();
                return false;
            }
        }
        internal void Detach()
        {
            if(bridge!=null)
            {
                if(owner)owner.RemoveCommandBuffer(CameraEvent.AfterImageEffects,bridge);
                bridge.Release();
                bridge=null;
            }
            if(mirror){mirror.Release();UnityEngine.Object.Destroy(mirror);mirror=null;}
            owner=null;
        }
        void OnDisable()
        {
            Detach();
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
            var source=mirror ? mirror : old;
            if(!source || source.antiAliasing>1)
            {
                if(Attach())sample=done; // wait for the next complete render
                else done(-1);
                return;
            }
            try
            {
                tmp=RenderTexture.GetTemporary(64,36,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
                Graphics.Blit(source,tmp);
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
