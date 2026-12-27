using UnityEngine;
using static UnityEngine.Mathf;

public partial class RainGame {
    Texture2D schoolDrawings;
    void DrawSchoolDrawings(Rect area){
        if(!schoolDrawings)schoolDrawings=MakeSchoolDrawings();
        Box(area,"FFFFFF",1,schoolDrawings);
    }

    static Texture2D MakeSchoolDrawings(){
        const int w=369,h=160;
        var pixels=new Color32[w*2*h];
        for(int i=0;i<pixels.Length;i++)pixels[i]=new Color32(255,244,218,0);
        var rng=new System.Random(246);
        float Jitter()=>((float)rng.NextDouble()-.5f);
        // Short, slightly unsteady wax strokes. Work in page coordinates.
        void Stroke(Color32 c,float width,params float[] points){
            for(int i=2;i<points.Length;i+=2){
                float a=points[i-2],b=points[i-1],dx=points[i]-a,dy=points[i+1]-b;
                int steps=Max(1,CeilToInt(Sqrt(dx*dx+dy*dy)));
                for(int j=0;j<=steps;j++){
                    float t=(float)j/steps;
                    int x=RoundToInt(a+t*dx+Jitter()),y=RoundToInt(b+t*dy+Jitter());
                    float r=width*.5f+Jitter()*.85f;
                    for(int v=CeilToInt(-r);v<=r;v++)for(int u=CeilToInt(-r);u<=r;u++){
                        if(u*u+v*v>r*r || x+u<0 || x+u>=2*w || y+v<0 || y+v>=h)continue;
                        c.a=(byte)(202+102*Jitter());
                        pixels[(h-1-y-v)*2*w+x+u]=c;
                    }
                }
            }
        }
        void Oval(Color32 c,float x,float y,float rx,float ry){
            for(float j=-ry;j<=ry;j+=2){
                float span=rx*Sqrt(Max(0,1-j*j/(ry*ry)));
                Stroke(c,3.6f,x-span,y+j,x+span,y+j+Jitter()*3);
            }
        }
        Color32 sky=Hex("73AAC3"),blue=Hex("43859C"),gold=Hex("F3AC32"),
            red=Hex("B84629"),brown=Hex("703E2C"),sand=Hex("F4CF77");
        // The school paper's two consecutive strips.
        Stroke(sky,2,10,143,9,12,116,10,357,12,359,148,195,146,9,148,10,143);
        Oval(gold,52,43,15,15);
        for(int i=0;i<10;i++){
            float a=i*PI/5,x=Cos(a),y=Sin(a);
            Stroke(gold,3,52+20*x,43+20*y,52+29*x,43+29*y);
        }
        Stroke(sky,3,239,43,238,38,243,33,253,33,259,24,270,22,279,25,283,33,
            292,31,301,36,302,42,274,44,239,43);
        Stroke(blue,2.6f,91,38,99,42,104,48,109,42,117,40);
        for(int i=0;i<4;i++){
            int y=89+7*i;
            Stroke(i%2==0?sky:blue,4,251+i*7,y+3,286,y,308,y+2,348,y);
        }
        Stroke(Hex("BB8B4E"),3,18,119,74,116,158,119,211,117,256,109,296,111,350,126);
        for(int x=24;x<340;x+=16){
            float y=132+Jitter()*12;
            Stroke(sand,3,x,y,x+10,y-2);
        }
        // Tail, neck and face.
        Stroke(brown,17,93,108,160,109,190,108,196,90);
        Stroke(sand,12,89,107,160,109,190,108,196,90);
        Oval(brown,195,85,20,18);
        Oval(sand,195,85,17,15);
        Stroke(brown,3,187,72,181,52,175,45);
        Stroke(brown,3,201,70,209,52,217,46);
        Oval(brown,175,45,4,4);
        Oval(brown,217,46,4,4);
        Oval(brown,193,81,2,2);
        Oval(brown,206,81,2,2);
        Stroke(brown,2.7f,194,88,198,92,203,92,207,88);
        Stroke(Hex("E88762"),4,184,87,188,86);
        // Orange shell with a continuous red spiral.
        Oval(red,139,80,40,36);
        Oval(Hex("ED8A48"),139,80,36,32);
        float px=138,py=80;
        for(float a=0;a<4.6f*PI;a+=.18f){
            float x=138+2.45f*a*Cos(a),y=80+2.2f*a*Sin(a);
            Stroke(red,4,px,py,x,y);px=x;py=y;
        }
        // Duplicate the actual pigment, including the grain. Only the sprig moves.
        for(int y=0;y<h;y++)System.Array.Copy(pixels,2*w*y,pixels,2*w*y+w,w);
        void Sprig(int x){
            rng=new System.Random(9);
            Color32 grass=Hex("357448");
            Stroke(grass,5,x,135,x-5,123,x-15,116);
            Stroke(grass,5,x,135,x+1,119,x+5,109);
            Stroke(Hex("659441"),5,x,135,x+7,124,x+15,120);
        }
        Sprig(236);Sprig(w+194);
        var tex=new Texture2D(2*w,h,TextureFormat.RGBA32,false){
            name="蜗牛去看海",wrapMode=TextureWrapMode.Clamp
        };
        tex.SetPixels32(pixels);tex.Apply(false,true);
        return tex;
    }
}
