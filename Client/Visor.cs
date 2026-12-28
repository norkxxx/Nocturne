using System;
using System.Collections.Generic;
using EFT;
using UnityEngine;
using U = UnityEngine.Object;

namespace Nocturne
{
    // One linear, mipmapped texture for the pair. Only visor triangles use
    // this material. The armour atlas, lamps and Q4 optics remain independent.
    internal static partial class Gallery
    {
        static readonly Material[] sights=new Material[4];
        static readonly Texture2D[] reticles=new Texture2D[4];
        static void ClearVisor()
        {
            for(int i=0;i<4;i++)
            {
                if(sights[i]) U.Destroy(sights[i]);
                if(reticles[i]) U.Destroy(reticles[i]);
                sights[i]=null;
                reticles[i]=null;
            }
        }
        static void PrepareVisor(Shader shader)
        {
            if (shader.name != "Standard") return;
            try
            {
              for(int iLevel=0;iLevel<4;iLevel++)
              {
                var visor = sights[iLevel] = new Material(shader) { name="NOC / optical insert" };
                if (!visor.HasProperty("_EmissionMap") || !visor.HasProperty("_EmissionColor"))
                {
                    ClearVisor();
                    return;
                }
                int size=512>>iLevel;
                var pixels=new byte[size*size*4];
                // Same mm coordinates as the unrolled insert in PrismStudio.
                double Glow(double x) => Math.Exp(-x*x);
                byte Encode(double x) => (byte)Math.Max(0, Math.Min(255, Math.Round(x*255)));
                for(int j=0; j<size; j++)
                for(int i=0; i<size; i++)
                {
                    int k=4*(j*size+i);
                    double x=(((i+.5)/size-.5)*111-3.6)*1.13;
                    double y=((j+.5)/size-.5)*88-1.8;
                    double r2=x*x+y*y;
                    double e=0;
                    if(r2<625)
                    {
                        double r=Math.Sqrt(r2), a=Math.Atan2(y,x);
                        double depth=Math.Cos(10*a)>-.84 ? 1 : .24;
                        double blades=.5+.5*Math.Cos(19*a+.53*r);
                        e=.23*(Glow((r-8.97)/2.11)+.41*Glow((r-9.1)/5.4))
                         +depth*(2.5*Glow((r-9.4)/.46)+.92*Glow((r-5.5)/.18))
                         +(Math.Cos(48*a)>.62 ? 1.72*Glow((r-7.85)/.73) : 0)
                         +.47*blades*Glow((r-5.9)/1.31)
                         +1.46*Glow((x+.17*y+2.61)/.91)*Glow((y-2.4)/1.31);
                    }
                    pixels[k]=Encode(.003+e/3);
                    pixels[k+1]=Encode(.006+.213*e/3);
                    pixels[k+2]=Encode(.009+.023*e/3);
                    pixels[k+3]=255;
                }
                var reticle=reticles[iLevel]=new Texture2D(size,size,TextureFormat.RGBA32,true,true)
                    {name="NOC / aperture",filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Clamp};
                reticle.SetPixelData<byte>(pixels,0,0);
                reticle.Apply(true,true);
                visor.mainTexture=reticle;
                visor.SetFloat("_Metallic",.51f);
                visor.SetFloat("_Glossiness",.78f);
                visor.SetTexture("_EmissionMap",reticle);
                visor.SetColor("_EmissionColor",new Color(2.4f,2.4f,2.4f,1f));
                visor.EnableKeyword("_EMISSION");
              }
            }
            catch(Exception e)
            {
                ClearVisor();
                Debug.LogWarning("NOC / using passive visor " + e.Message);
            }
        }
        static void SplitVisor(Mesh mesh,Vector3[] points,Vector2[] uv,int[] indices)
        {
            var a=new List<int>(); var b=new List<int>(); var shell=new List<int>();
            bool Glass(int i) => uv[i].x<.25f && uv[i].y>=.5f && uv[i].y<.75f;
            for(int i=0; i<indices.Length; i+=3)
            {
                int p=indices[i],q=indices[i+1],r=indices[i+2];
                if(Glass(p)!=Glass(q) || Glass(p)!=Glass(r)) return;
                var dest=!Glass(p)?shell:points[p].x<0?a:b;
                dest.Add(p); dest.Add(q); dest.Add(r);
            }
            if(a.Count==0 || b.Count==0 || shell.Count==0) return;
            for(int i=0; i<uv.Length; i++)
                if(Glass(i)) uv[i]=new Vector2(4*uv[i].x,4*uv[i].y-2);
            mesh.uv=uv;
            mesh.subMeshCount=3;
            mesh.SetTriangles(shell,0,false);
            mesh.SetTriangles(a,1,false);
            mesh.SetTriangles(b,2,false);
        }
    }

    internal sealed class VisorDrive
    {
        sealed class Eye
        {
            public Transform Joint;
            public Quaternion Zero;
            public float X,Y;
            public void Bind(Transform t,Transform shell)
            {
                Joint=t;
                Zero=Quaternion.Inverse(t.rotation)*shell.rotation;
            }
        }
        readonly Eye left=new Eye(), right=new Eye();
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        readonly Transform shell;
        readonly MeshRenderer glass;
        Player owner;
        float last;
        internal VisorDrive(Transform root, Transform head, PlayerBody body)
        {
            shell=root;
            glass=root.GetComponent<MeshRenderer>();
            owner=body.GetComponentInParent<Player>();
            foreach(var joint in head.GetComponentsInChildren<Transform>(true))
            {
                // Refuse cameras, eye wear sockets, occlusion probes and eyelids.
                switch((joint.name??"").Replace(" ","").Replace("_","").Replace(".","").ToLowerInvariant())
                {
                    case "lefteye": case "eyel": case "leye": case "basehumanleye":
                    case "basehumanlefteye": case "biplefteye": case "basehumaneyel":
                        if(!left.Joint) left.Bind(joint,root);
                        break;
                    case "righteye": case "eyer": case "reye": case "basehumanreye":
                    case "basehumanrighteye": case "biprighteye": case "basehumaneyer":
                        if(!right.Joint) right.Bind(joint,root);
                        break;
                }
            }
            last=Time.unscaledTime;
        }
        internal void Tick()
        {
            if(!glass || !glass.isVisible || !shell) return;
            float now=Time.unscaledTime;
            if(now-last<.016f && now>=last) return;
            float mix=1-(float)Math.Exp(-Mathf.Clamp(now-last,0,.1f)*24);
            last=now;
            Vector3 look=Vector3.forward;
            if(owner)
            {
                try { look=shell.InverseTransformDirection(owner.LookDirection); }
                catch(Exception) { owner=null; }
            }
            Move(left,1,-1,look,mix);
            Move(right,2,1,look,mix);
        }
        void Move(Eye eye,int slot,float side,Vector3 fallback,float blend)
        {
            Vector3 dir=fallback;
            if(eye.Joint)
            {
                var joint=shell.InverseTransformDirection(eye.Joint.rotation*eye.Zero*Vector3.forward);
                if(joint.z>.45f && joint.sqrMagnitude<1.1f)dir=joint;
            }
            if(!(dir.z>.1f && dir.sqrMagnitude<4))dir=Vector3.forward;
            // Each glass is independently unwrapped from the nose outwards.
            // Prevent the optic from slipping under the shallow end of the seal.
            float x=side*Mathf.Clamp(dir.x/dir.z*11,-5.4f,5.4f);
            float y=Mathf.Clamp(dir.y/dir.z*7,-2.5f,2.5f)+x*.34f;
            if(Mathf.Abs(x-eye.X)+Mathf.Abs(y-eye.Y)<.012f) return;
            eye.X+=blend*(x-eye.X); eye.Y+=blend*(y-eye.Y);
            block.SetVector("_MainTex_ST",new Vector4(1,1,-eye.X/111,-eye.Y/88));
            glass.SetPropertyBlock(block,slot);
        }
    }
}
