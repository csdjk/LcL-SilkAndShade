using System.Collections.Generic;
using UnityEngine;

internal sealed partial class YaeLegMesh
{
    // Each course follows one complete turn of the yarn. Its height keeps
    // decreasing around the heel and along the sole, even as world Y rises.
    List<Vector4> knit;
    int legSign;
    internal int Courses {get; private set;}

    void Course(float height,float radius)
    {
        Courses++;
        for(int i=0;i<Sides;i++)
        {
            float a=i*(2*Mathf.PI/Sides);
            knit.Add(new Vector4(legSign*(.031f+.047f*height-radius*Mathf.Cos(a)),
                height,-.013f+.05f*height+radius*Mathf.Sin(a),legSign));
        }
    }

    void StartCourses(int side,float hip,float knee)
    {
        legSign=side;
        knit=new List<Vector4>();
        for(int start=0;start<points.Count;start+=Sides)
        {
            float y=points[start].y;
            float h=y>=knee ? Mathf.Lerp(.484f,Hem,(y-knee)/(hip-knee))
                : Mathf.Lerp(.142f,.484f,(y-105)/(knee-105));
            Course(h,(points[start+Sides/2].x-points[start].x)*.00043f);
        }
    }

    void HeelCourses()
    {
        // Both surfaces share a chart down to the last section in Foot().
        foreach(float h in new[]{.133f,.125f,.117f,.110f,.103f,.096f,.089f,.082f,.075f,
                                  .069f,.063f,.057f,.051f,.046f,.041f,.036f,.031f,.026f})
            Course(h,.021f);
    }

    void ToePocket()
    {
        void Row(float reach,float width,float center,float thickness,float h)
        {
            int start=points.Count;
            for(int i=0;i<Sides;i++)
            {
                float a=i*(2*Mathf.PI/Sides);
                float u=-Mathf.Cos(a), v=Mathf.Sin(a);
                float x=width*u;
                // Start with a smooth envelope. The final surface is fitted
                // to the skin after subdivision in YaeStockings.
                float tip=122.15f-.00935f*(x+21)*(x+21)-6*Peak(x+30,7)+.9f*Peak(x-27,10);
                float z=Mathf.Lerp(86+4*v-3*u,tip,reach);
                float mid=center-1.2f*u;
                float pad=thickness*(1-.154f*u)+reach*(1.3f*Peak(x+22,10)-.6f*Peak(x-7,17)+.5f*Peak(x-26,7));
                float y=mid+Mathf.Sign(v)*Mathf.Pow(Mathf.Abs(v),.48f)*pad;
                Point(new Vector3(x,y,z));
            }
            Join(start);
            last=start;
            Course(h,.023f);
        }
        // Lower the crown towards the nail line independently of the sole.
        Row(.26f,28.9f,9.43f,8.94f,.020f);
        Row(.54f,29.1f,8.80f,7.58f,.014f);
        Row(.79f,28.8f,7.30f,6.55f,.009f);
        Row(.95f,27.75f,7.22f,5.38f,.005f);
        Row(1,24.35f,7.55f,3.0f,.002f);
        // Pair the dorsal and plantar edges across the curved toe seam.
        int ridge=points.Count;
        for(int j=1;j<Sides/2;j++)
        {
            int a=last+j, d=last+Sides-j;
            int mid=Point((points[a]+points[d])*.5f+Vector3.forward*.9f);
            var coord=(knit[a]+knit[d])*.5f;
            coord.y=.0001f;
            knit.Add(coord);
            if(j==1) quads.Add((last,d,ridge,a));
            if(j==Sides/2-1) quads.Add((a,mid,d,a+1));
            else
            {
                quads.Add((a,mid,mid+1,a+1));
                quads.Add((mid,d,d-1,mid+1));
            }
        }
    }
}
