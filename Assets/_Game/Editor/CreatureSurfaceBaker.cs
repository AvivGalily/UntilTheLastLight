using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    // The rest-space coordinates travel with the original weights and morphs.
    // Supplying these at import also keeps the player meshes non-readable.
    sealed class CreatureSurfaceBaker : AssetPostprocessor
    {
        public override uint GetVersion()=>4;
        void OnPostprocessModel(GameObject root)
        {
            if(!assetPath.StartsWith("Assets/_Game/Art/Meshes/"))return;
            string file=Path.GetFileNameWithoutExtension(assetPath);
            if(file=="player_body_01")
            {
                foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var mesh=r.sharedMesh;var rest=mesh.vertices;
                    // The body is a single mesh at the FBX root. Its own
                    // transform converts the Blender axes and file units.
                    var basis=r.transform.localToWorldMatrix;
                    var bounds=new Bounds(Vector3.zero,Vector3.zero);
                    for(int i=0;i<rest.Length;i++){rest[i]=basis.MultiplyPoint3x4(rest[i]);bounds.Encapsulate(rest[i]);}
                    if(bounds.size.y<1.6f||bounds.size.y>1.8f||bounds.size.x<.48f)
                        throw new InvalidDataException("Unexpected player bind coordinates "+bounds);
                    // At the hip the fingers and trouser seams are within
                    // millimetres of each other. Identify the hands using the
                    // actual skin submesh, which extends from fingertip to face.
                    var skin=new bool[rest.Length];
                    int sections=0;
                    for(int part=0;part<mesh.subMeshCount;part++)
                    {
                        var indices=mesh.GetIndices(part);
                        float low=2,high=0;
                        foreach(int j in indices){low=Mathf.Min(low,rest[j].y);high=Mathf.Max(high,rest[j].y);}
                        if(low<.68f||low>.74f||high<1.6f)continue;
                        foreach(int j in indices)skin[j]=true;
                        sections++;
                    }
                    if(sections!=1)throw new InvalidDataException("Missing player hand submesh");
                    var bodyUV=new List<Vector4>(rest.Length);
                    for(int j=0;j<rest.Length;j++)
                    {
                        var b=rest[j];
                        float outer=Mathf.Abs(b.x);
                        float weight=b.y<.913f?(skin[j]?1:0):
                            Mathf.SmoothStep(0,1,Mathf.InverseLerp(.171f,.206f,outer))*
                            Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.418f,1.29f,b.y));
                        bodyUV.Add(new Vector4(b.x,b.y,b.z,weight));
                    }
                    mesh.SetUVs(2,bodyUV);
                    Debug.Log($"SHADOW REST {mesh.name} min={bounds.min:F3} max={bounds.max:F3}");
                }
                return;
            }
            if(file!="walker_01"&&file!="zombie_wolf_01"&&file!="cinder_head_01"&&file!="research_abomination_01")return;
            foreach(var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m=renderer.sharedMesh;
                var points=m.vertices;var normals=m.normals;
                if(normals.Length!=points.Length)continue;
                Matrix4x4 toRig=root.transform.worldToLocalMatrix*renderer.localToWorldMatrix;
                for(int i=0;i<points.Length;i++)points[i]=toRig.MultiplyPoint3x4(points[i]);
                // Voxelize the triangles once. A short cone of rays above each
                // surface estimates occlusion in sockets, folds and tooth roots.
                const float cell=.012f;
                var bounds=new Bounds(points[0],Vector3.zero);
                foreach(var p in points)bounds.Encapsulate(p);
                Vector3 offset=bounds.min-Vector3.one*cell;
                var size=Vector3Int.CeilToInt(bounds.size/cell)+Vector3Int.one*3;
                if(size.x*size.y*(long)size.z>48000000)throw new InvalidDataException(file+" rig units");
                var occupied=new byte[size.x*size.y*size.z];
                int Index(Vector3 p)
                {
                    var q=Vector3Int.FloorToInt((p-offset)/cell);
                    if((uint)q.x>=size.x||(uint)q.y>=size.y||(uint)q.z>=size.z)return 0;
                    return q.x+size.x*(q.y+size.y*q.z);
                }
                var faces=m.triangles;
                for(int i=0;i<faces.Length;i+=3)
                {
                    Vector3 a=points[faces[i]],u=points[faces[i+1]]-a,v=points[faces[i+2]]-a;
                    int steps=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(u.magnitude,v.magnitude)/(cell*.74f)),1,40);
                    for(int r=0;r<=steps;r++)
                    for(int c=0;c<=steps-r;c++)occupied[Index(a+(r*u+c*v)/steps)]=1;
                }
                var output=new List<Vector4>(points.Length);
                const int rays=16;
                var dirs=new Vector3[rays];
                for(int j=0;j<rays;j++)
                {
                    float angle=2.39996f*j,y=Mathf.Sqrt((j+.5f)/rays),x=Mathf.Sqrt(1-y*y);
                    dirs[j]=new Vector3(x*Mathf.Cos(angle),x*Mathf.Sin(angle),y);
                }
                for(int i=0;i<points.Length;i++)
                {
                    var p=points[i];var n=toRig.MultiplyVector(normals[i]).normalized;
                    var rotation=Quaternion.FromToRotation(Vector3.forward,n);
                    float occlusion=0;
                    foreach(var dir in dirs)
                    {
                        var ray=rotation*dir*cell;
                        var start=p+n*cell*.75f;
                        for(int step=2;step<=13;step++)
                        {
                            if(occupied[Index(start+step*ray)]==0)continue;
                            occlusion+=(15-step)/13f;break;
                        }
                    }
                    output.Add(new Vector4(p.x,p.y,p.z,1-occlusion/rays));
                }
                m.SetUVs(2,output);
                Debug.Log($"CREATURE SURFACE {file} vertices={m.vertexCount} min={bounds.min:F3} max={bounds.max:F3}");
            }
        }
    }
}
