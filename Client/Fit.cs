using EFT;
using EFT.InventoryLogic;
using UnityEngine;
using System;
using System.Collections.Generic;
namespace Nocturne
{
    // Bind to the articulated render skeleton. Hit capsules are a fallback for incomplete rigs.
    internal static class Fit
    {
        internal struct Pose
        {
            public Transform Spine, Pelvis, Head;
            public Vector3 Center, Belt;
            public Quaternion Rotation, HipRotation;
        }
        static Transform Choose(Transform primary, Transform alternate) => primary ? primary : alternate;
        internal static bool Frame(PlayerBody body, JointMap joints, out Pose pose)
        {
            // The inventory preview can have a skeleton without the in-raid hitboxes.
            var b = body.PlayerBones;
            pose = default;
            pose.Pelvis = Choose(b?.Pelvis?.Original, joints.Get("pelvis"));
            pose.Spine = Choose(b?.Spine3?.Original, Choose(joints.Get("spine3"), joints.Get("chest")));
            pose.Head = Choose(b?.Head?.Original, joints.Get("head"));
            var rib = Choose(b?.Ribcage?.Original, pose.Spine);
            var left = Choose(joints.Get("larm"), Choose(b?.LeftShoulder?.Original, joints.Get("lshoulder")));
            var right = Choose(joints.Get("rarm"), Choose(b?.RightShoulder?.Original, joints.Get("rshoulder")));
            if (!rib || !pose.Spine || !pose.Pelvis) return false;
            if (!left || !right || (left.position-right.position).sqrMagnitude < .002f)
            {
                left = b?.LeftShoulder?.Original;
                right = b?.RightShoulder?.Original;
            }
            if (!left || !right) return false;
            var up = (rib.position - pose.Pelvis.position).normalized;
            var across = right.position - left.position;
            var front = Vector3.Cross(across.normalized, up).normalized;
            if (front.sqrMagnitude < .9f || across.sqrMagnitude < .002f) return false;
            var shoulders=(right.position+left.position)*.5f;
            pose.Center = shoulders - up * .168f;
            pose.Rotation = Quaternion.LookRotation(front, up);
            // The belt, groin and rear panel share a pelvis-local origin. A
            // change in shoulder height or aim must not lift the belt.
            pose.HipRotation=pose.Rotation;
            pose.Belt=pose.Pelvis.position-up*.016f;
            var l=Choose(joints.Get("lthigh"),b?.LeftThigh1?.Original);
            var r=Choose(joints.Get("rthigh"),b?.RightThigh1?.Original);
            if(l && r){
                var hips=(l.position+r.position)*.5f;
                var heading=Vector3.Cross(r.position-l.position,up).normalized;
                if((hips-pose.Pelvis.position).sqrMagnitude<.045f && heading.sqrMagnitude>.9f){
                    pose.HipRotation=Quaternion.LookRotation(heading,up);
                    pose.Belt=hips+up*.022f;
                }
            }
            return true;
        }
        internal static int Limb(string key)
        {
            switch (key)
            {
                case "LeftUpperArm":
                    return 5;
                case "RightUpperArm":
                    return 6;
                case "LeftForearm":
                    return 8;
                case "RightForearm":
                    return 9;
                case "LeftThigh":
                    return 10;
                case "RightThigh":
                    return 11;
                case "LeftCalf":
                    return 12;
                case "RightCalf":
                    return 13;
                default:
                    return -1;
            }
        }
        // A bent elbow can put the hand closer to the torso than the elbow.
        // Resolve proximal end from the adjoining capsule when possible.
        internal static Vector3 Proximal(PlayerBody body, int zone, CapsuleCollider current, Vector3 fallback)
        {
            if (zone < 8 || zone == 10 || zone == 11) return fallback;
            int parent = zone < 10 ? zone - 3 : zone - 2;
            foreach (var b in body.PlayerBones.BodyPartColliders)
            {
                if (!b || !(b.Collider is CapsuleCollider c) || !c || Limb(b.BodyPartColliderType.ToString()) != parent)
                    continue;
                var axis = c.direction == 0 ? Vector3.right : c.direction == 1 ? Vector3.up : Vector3.forward;
                var centre = c.transform.TransformPoint(c.center);
                var extent = c.transform.TransformVector(axis * Mathf.Max(0, c.height * .5f - c.radius));
                var toChild = current.transform.TransformPoint(current.center) - centre;
                return Vector3.Dot(toChild, extent) > 0 ? centre + extent : centre - extent;
            }
            return fallback;
        }
        internal static readonly int[] Zones = {5,6,8,9,10,11,12,13};
        internal static bool Left(int zone) => zone == 5 || zone == 8 || zone == 10 || zone == 12;
        internal static string Label(int zone, bool guard) => guard
            ? (zone < 8 ? (Left(zone) ? "plaincap" : "pauldron") : zone < 10 ? "brace" : zone < 12 ? "tasset" : "greave")
            : (zone < 8 ? "sleeve" : zone < 10 ? "cuff" : zone < 12 ? "thigh" : "shin");
        internal static GameObject Piece(PlayerBody body, JointMap map, Pose frame, int zone, bool guard, int layer)
        {
            string side=Left(zone)?"l":"r";
            var start=map.Get(side+(zone<8?"arm":zone<10?"elbow":zone<12?"thigh":"calf"));
            var end=map.Get(side+(zone<8?"elbow":zone<10?"palm":zone<12?"calf":"foot"));
            var rotation=zone<10?frame.Rotation:frame.HipRotation;
            if(start && end){
                var delta=start.InverseTransformPoint(end.position);
                float span=delta.magnitude;
                if(span>.075f && span<.8f)
                    return Wrap(zone,start,delta*.5f,-delta.normalized,span,0,rotation,guard,layer);
            }
            var colliders = body.PlayerBones?.BodyPartColliders;
            if (colliders != null)
                foreach (var b in colliders)
                {
                    if (!b || !(b.Collider is CapsuleCollider c) || !c || Limb(b.BodyPartColliderType.ToString()) != zone ||
                        !(c.radius > .008f && c.radius < .25f && c.height > .045f && c.height < 1f)) continue;
                    var t = c.transform;
                    var axis = c.direction == 0 ? Vector3.right : c.direction == 1 ? Vector3.up : Vector3.forward;
                    if (Vector3.Dot(axis, t.InverseTransformPoint(Proximal(body, zone, c, frame.Center)) - c.center) < 0)
                        axis = -axis;
                    return Wrap(zone, t, c.center, axis, c.height, c.radius, rotation, guard, layer);
                }
            return null;
        }
        static GameObject Wrap(int zone, Transform t, Vector3 center, Vector3 axis, float height, float radius,
            Quaternion pose, bool guard, int layer)
        {
            bool left = Left(zone);
            // Match the four neutral axes used for the studio fitting. Preserve axial roll as the joint bends.
            float degrees = guard ? (zone < 8 ? 83 : zone < 10 ? 47 : zone < 12 ? 28 : 14) : 17;
            float turn = degrees * Mathf.Deg2Rad * (left ? -1 : 1);
            var front = t.InverseTransformDirection(pose * new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn)));
            var face = Vector3.ProjectOnPlane(front, axis);
            if (face.sqrMagnitude < .0001f)
                face = Vector3.ProjectOnPlane(t.InverseTransformDirection(pose * Vector3.up), axis);
            var rot = face.sqrMagnitude > .0001f ? Quaternion.LookRotation(face, axis) : Quaternion.FromToRotation(Vector3.up, axis);
            // Mesh coordinates are in metres, centred on the respective collider.
            float nominalHeight = zone < 8 ? .32f : zone < 10 ? .29f : zone < 12 ? .44f : .41f;
            float nominalRadius = zone < 8 ? .066f : zone < 10 ? .053f : zone < 12 ? .089f : .063f;
            float width = radius == 0 ? 1f : Mathf.Clamp(radius / nominalRadius, .89f, 1.13f);
            float length = Mathf.Clamp(height / nominalHeight, .86f, 1.15f);
            if(zone<8){
                // Seat the top lip over the deltoid. The local +Y axis points to the shoulder.
                width=Mathf.Max(width,guard?1.115f:1.04f);
                length=Mathf.Max(length,guard?1.035f:.98f);
                if(guard)center+=axis*(height*.09f);
            }else if(guard)width=Mathf.Max(width,1.035f);
            return Gallery.Add(Label(zone, guard), t, center, rot, new Vector3(left ? -width : width, length, width), layer);
        }
    }
}
