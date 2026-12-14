using UnityEngine;
namespace Game.Editor
{
    public static partial class CemeteryArt
    {
        static void Rivet(Geometry g,Vector3 p)=>g.Ellipsoid(p,new Vector3(.006f,.006f,.004f),10,6);
        static void Cuirass(Geometry g)
        {
            Vector3 Front(float u,float v)
            {
                float a=Mathf.Lerp(-1.18f,1.18f,u),w=Mathf.Lerp(.177f,.258f,Mathf.Sqrt(v));
                return new Vector3(Mathf.Sin(a)*w,Mathf.Lerp(1.12f,1.52f,v)-Mathf.Pow(v,8)*.075f*Mathf.Pow(1-Mathf.Abs(u*2-1),2),.085f+Mathf.Cos(a)*.102f+.014f*(1-Mathf.Abs(u*2-1)));
            }
            Vector3 Back(float u,float v){var p=Front(u,v);p.z=-.06f-(p.z-.085f)*.65f;return p;}
            g.Shell(18,10,Front,Vector3.back*.014f);g.Shell(18,10,Back,Vector3.forward*.012f,true);
            var rim=new Vector3[19];for(int i=0;i<rim.Length;i++)rim[i]=Front(i/18f,1);g.Tube(rim,System.Array.ConvertAll(rim,_=>.008f),8);
            g.Line(Front(.5f,.06f)+Vector3.forward*.006f,Front(.5f,.78f)+Vector3.forward*.006f,.009f,8);
            foreach(float u in new[]{.08f,.92f})foreach(float v in new[]{.12f,.48f,.86f})Rivet(g,Front(u,v)+Vector3.forward*.006f);
            for(int band=0;band<3;band++)
            {
                int row=band;
                g.Shell(14,2,(u,v)=>{float a=Mathf.Lerp(-1.22f,1.22f,u);return new Vector3(Mathf.Sin(a)*(.20f+row*.012f),1.10f-row*.057f+v*.065f,.07f+Mathf.Cos(a)*(.105f+row*.01f));},Vector3.back*.012f);
            }
        }
        static void Pauldron(Geometry g,Vector3 shoulder,int side)
        {
            for(int band=0;band<3;band++)
            {
                int row=band;
                Vector3 Surface(float u,float v)
                {
                    float a=Mathf.Lerp(-1.33f,1.33f,u);
                    return shoulder+new Vector3(side*(.015f+Mathf.Cos(a)*(.105f-row*.009f)),.065f-row*.049f-v*.07f,.12f*Mathf.Sin(a));
                }
                g.Shell(12,3,Surface,Vector3.left*side*.012f,side<0);
                foreach(float u in new[]{.08f,.92f})Rivet(g,Surface(u,.45f)+Vector3.right*side*.006f);
            }
        }
        static void Vambrace(Geometry g,Vector3 elbow,Vector3 wrist)
        {
            Vector3 Surface(float u,float v)
            {
                float a=Mathf.Lerp(-1.35f,1.35f,u);var p=Vector3.Lerp(wrist,elbow,.16f+v*.7f);
                return p+new Vector3(Mathf.Sin(a)*Mathf.Lerp(.041f,.055f,v),0,.026f+Mathf.Cos(a)*.043f);
            }
            g.Shell(12,6,Surface,Vector3.back*.011f);foreach(float v in new[]{.12f,.88f})foreach(float u in new[]{.09f,.91f})Rivet(g,Surface(u,v)+Vector3.forward*.004f);
        }
        static void Greave(Geometry g,Vector3 knee,Vector3 ankle)
        {
            Vector3 Surface(float u,float v)
            {
                float a=Mathf.Lerp(-1.35f,1.35f,u);var p=Vector3.Lerp(ankle,knee,.05f+v*.91f);
                return p+new Vector3(Mathf.Sin(a)*Mathf.Lerp(.045f,.067f,v),0,.025f+Mathf.Cos(a)*.042f+.012f*(1-Mathf.Abs(u*2-1)));
            }
            g.Shell(14,8,Surface,Vector3.back*.013f);foreach(float v in new[]{.1f,.9f})foreach(float u in new[]{.08f,.92f})Rivet(g,Surface(u,v)+Vector3.forward*.006f);
        }
    }
}
