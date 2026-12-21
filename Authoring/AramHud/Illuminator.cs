using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using static System.Math;

// Coordinates are logical pixels. All engraved motifs are drawn in local space.
public class Illuminator
{
    Graphics g;
    Random rng=new Random(331);
    string hero;
    Color shade,skin,mid,hi,gem,aura;
    static Color C(string s) {return Color.FromArgb(unchecked((int)0xff000000)|Convert.ToInt32(s,16));}
    static Color A(int a,Color c){return Color.FromArgb(a,c);}
    Color ink=C("0d0d11"),bronze=C("684322"),gold=C("c9934e"),cream=C("ffe2a0");
    static PointF[] P(params float[] a) {
        var ar=new PointF[a.Length/2];
        for(int i=0;i<ar.Length;i++)ar[i]=new PointF(a[i*2],a[i*2+1]);
        return ar;
    }
    void Line(Color c,float w,params float[] a) {using(var p=new Pen(c,w))g.DrawLines(p,P(a));}
    void Arc(Color c,float w,params float[] a) {using(var p=new Pen(c,w))g.DrawBeziers(p,P(a));}
    void Shape(Color c,params float[] a){using(var b=new SolidBrush(c))g.FillPolygon(b,P(a));}
    void Oval(float x,float y,float r,float h,Color c) {using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-h,2*r,2*h);}
    void Halo(float x,float y,float r,Color c){for(int i=11;i>0;i--)Oval(x,y,r*i/11,r*i/11,A(9,c));}
    void Circle(float x,float y,float r,Color c,float w) {using(var p=new Pen(c,w))g.DrawEllipse(p,x-r,y-r,r*2,r*2);}
    void Place(float x,float y,float a,float scale,Action draw) {
        var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(a);g.ScaleTransform(scale,scale);draw();g.Restore(state);
    }
    void Jewel(){
        Halo(0,0,15,gem);
        Shape(ink,-7,0,0,-7,7,0,0,7); Shape(gold,-6,0,0,-6,6,0,0,6);
        Shape(shade,-4.6f,0,0,-4.6f,4.6f,0,0,4.6f); Shape(gem,-3.7f,0,0,-3.7f,3.7f,0,0,3.7f);
        Shape(aura,-3.7f,0,0,-3.7f,0,0);Shape(A(118,ink),0,0,3.7f,0,0,3.7f);
        Line(cream,.8f,-6,0,0,-6,5,-1);
        Oval(-1,-1,.93f,.93f,Color.White);
    }
    void Leaf(){
        float[] blade={0,0,4,-3,9,-4,8,-3,16,-4,15,-3,24,-1,29,-2,24,2,17,5,18,3,13,5,7,4,8,3};
        using(var p=new Pen(ink,1.6f))g.DrawPolygon(p,P(blade));
        Shape(mid,blade);Shape(hi,0,0,9,-4,8,-3,16,-4,15,-3,24,-1,29,-2,17,0,11,-.7f);
        Line(A(160,cream),.7f,1,0,12,-1,19,0,27,-1.5f);
        Line(A(125,shade),.65f,5,0,12,-3);Line(A(125,shade),.65f,10,0,15,3);
        Line(A(165,aura),.7f,2,-2,9,-4,8,-3,15,-4);
    }
    void Thorn(){
        Shape(ink,0,0,5,-4,12,-17,9,-6,5,0,3,3);
        Shape(gold,0,0,6,-4,11,-14,8,-5,4,2);
        Shape(cream,0,0,6,-4,11,-14,7,-3);
    }
    void Smoke(){
        Arc(A(105,hi),3,0,0,11,-3,19,4,21,-3,25,-8,14,-7,9,-4,3,-1,-4,-2,-8,-5);
        Arc(A(202,aura),.9f,0,0,11,-3,19,4,21,-3,25,-8,14,-7,9,-4,3,-1,-4,-2,-8,-5);
        Arc(A(187,hi),1,12,0,22,1,24,-6,35,-3);
    }
    void Cigarette(){
        Shape(ink,-1,-4,36,-4,38,-.5f,35,4,-1,4);
        Shape(C("bda480"),0,-3,35,-3,35,3,0,3);
        Shape(C("f6ebbe"),0,-3,35,-3,35,.5f,0,.5f);
        Shape(C("b86a27"),0,-3,11,-3,11,3,0,3);
        Line(cream,.8f,0,-2,11,-2);Line(gold,1,13,-3,13,3);
        Line(ink,2.2f,34,-3,34,3);Oval(36,0,2,3,gem);Halo(36,0,9,gem);
        Oval(36,-1,1,1,cream);
    }
    void Flame(){
        Shape(ink,-1,0,4,-5,12,-5,9,-8,20,-4,29,-6,25,-1,15,3,5,4);
        Shape(mid,0,0,5,-4,14,-4,12,-6,20,-3,27,-5,23,-1,14,2,6,3);
        Shape(gem,0,0,5,-3,14,-1,19,-2,14,1,6,2);
        Shape(cream,0,0,5,-2,10,0,15,0,7,1);
    }
    void Grate(){
        Shape(ink,0,2,8,-5,27,-5,19,3); Shape(mid,2,1,9,-4,25,-4,18,2);
        Line(hi,.7f,2,1,9,-4,25,-4);
        for(int j=0;j<4;j++)Line(ink,1.6f,10+j*3.8f,-3,6+j*3.8f,1);
    }
    void Page(){
        Shape(ink,0,1,11,-6,21,-6,29,-9,20,1,8,3);
        Shape(hi,1,1,11,-5,21,-5,26,-7,19,0,8,2);
        Line(cream,.75f,1,1,11,-5,21,-5,26,-7);
        Line(mid,1,6,0,13,-3,21,-3);Line(mid,.8f,7,1,14,-1,19,-1);
    }
    void Blade(){
        Shape(ink,-2,0,7,-6,14,-3,30,0,14,3,7,6);
        Shape(mid,0,0,7,-5,14,-2,28,0,14,2,7,5);
        Shape(hi,0,0,7,-5,14,-2,28,0);
        Line(cream,.7f,0,0,7,-5,14,-2,26,0);
        Line(gold,1,7,-3,7,3);
    }
    void Lily(){
        Place(0,0,0,1,Blade);
        Place(3,1,-28,.57f,Blade); Place(3,-1,28,.57f,Blade);
        Place(4,0,0,.81f,Jewel);
    }
    void Edge(){
        if(hero=="pickle"){
            for(int i=0;i<9;i++) {
                float x=118+i*17;
                Place(x,9+i%2*2,i%2==0?-9:8,1.1f-.059f*i,Leaf);
            }
            for(int i=0;i<8;i++)Place(708-i*16,10,i%2==0?192:173,1.13f-.063f*i,Leaf);
            Arc(gold,1.4f,133,12,202,0,211,16,260,6,279,2,286,11,302,7);
            Arc(hi,.9f,302,7,319,5,326,5,347,10);
            for(int j=0;j<5;j++)Place(458+j*11,10,j%2==0?-16:14,.72f,Leaf);
            Place(194,10,0,.74f,Thorn);
            Place(644,10,0,.69f,Thorn);
        }else if(hero=="rat"){
            Place(131,9,-3,1.1f,Cigarette);
            Place(174,8,2,.93f,Smoke);
            Place(204,8,0,.74f,Smoke);
            Place(664,8,179,1,Cigarette);
            Place(621,7,180,.71f,Smoke);
            for(int j=0;j<7;j++) {
                float x=247+j*35;
                Line(bronze,2,x,6,x+14,12);
                Line(gold,.65f,x,5,x+14,11);
            }
            for(int i=0;i<5;i++)Place(486+i*12,9,0,.47f,Thorn);
        }else if(hero=="burger"){
            for(int j=0;j<5;j++)Place(130+j*21,10,0,.88f,Grate);
            for(int j=0;j<4;j++)Place(611+j*20,10,0,.88f,Grate);
            for(int j=0;j<4;j++)Place(237+j*17,10,0,1-j*.12f,Flame);
            for(int j=0;j<3;j++)Place(501-j*17,8,180,1-j*.12f,Flame);
            for(int j=0;j<8;j++)Line(gem,1,310+j*16,8,322+j*16,8);
        }else if(hero=="crab"){
            for(int j=0;j<7;j++)Place(122+j*12,11,0,1-j*.035f,Page);
            for(int j=0;j<5;j++)Place(625+j*13,11,0,.9f,Page);
            Arc(gold,1,210,9,245,-6,258,21,282,8,323,-7,347,17,392,7,418,2,451,5,505,10);
            for(int j=0;j<10;j++){
                float x=239+j*27;
                Place(x,8,0,.45f,Jewel);
                Line(hi,.9f,x+9,6,x+13,11,x+16,5);
            }
        }else{
            for(int j=0;j<4;j++)Place(135+j*25,9,0,1,Blade);
            for(int j=0;j<3;j++)Place(618+j*26,9,0,1,Blade);
            for(int j=0;j<12;j++){
                float x=243+j*21;
                Shape(mid,x,12,x+11,3,x+22,12);
                Line(gold,.9f,x,11,x+11,3,x+22,11);
                Oval(x+11,8,1.5f,1.5f,ink);
            }
            Place(479,9,0,.79f,Lily);
        }
        for(int i=0;i<3;i++) {
            Place(109+i*14,10,0,.68f-i*.11f,Jewel);
            Place(512+i*13,8,0,.97f-i*.21f,Jewel);
        }
        Place(700,11,0,.83f,Jewel);
        for(int i=0;i<48;i++){
            float x=rng.Next(116,700);
            Oval(x,rng.Next(3,13),.59f,.52f,A(rng.Next(60,230),aura));
        }
    }
    void Emboss(){
        var region=g.Save();
        g.SetClip(new RectangleF(134,15,565,105));
        Color p=A(18,hi),q=A(11,gem);
        for(int x=122;x<755;x+=36)for(int y=15;y<160;y+=34) {
            if(hero=="pickle"){
                Arc(p,.76f,x,y,x+36,y,x,y+34,x+36,y+34);
                Arc(q,.65f,x,y,x,y+34,x+36,y,x+36,y+34);
            }else if(hero=="rat"){
                Arc(p,.74f,x,y,x+49,y,x-12,y+34,x+36,y+34);
                Arc(q,.58f,x,y+3,x+49,y+3,x-12,y+37,x+36,y+37);
            }else if(hero=="burger"){
                for(int a=0;a<4;a++)Line(p,.85f,x+a*9,y,x+a*9-36,y+34);
                Line(q,1,x,y,x+36,y+34);
            }else if(hero=="crab"){
                Circle(x,y,17,p,.8f);Circle(x,y,15,q,.5f);
                Line(q,.9f,x-15,y,x+10,y-12,x+6,y+13,x-15,y);
            }else{
                Line(p,.7f,x,y,x+18,y+17,x+36,y,x+18,y-17,x,y);
                Line(q,.96f,x+18,y-6,x+18,y+6);Line(q,.93f,x+14,y-2,x+22,y-2);
            }
        }
        g.Restore(region);
    }
    void Paint(){
        float[] path={73,12,118,5,178,9,275,7,440,7,503,5,512,10,522,5,689,5,708,18,708,118,690,131,522,131,512,126,500,131,201,128,118,131,73,124};
        Shape(ink,path);
        using(var b=new LinearGradientBrush(new Rectangle(0,6,720,124),skin,shade,90f))
            g.FillPolygon(b,P(path));
        Emboss();
        using(var p=new Pen(ink,6))g.DrawPolygon(p,P(path));
        using(var p=new Pen(bronze,4))g.DrawPolygon(p,P(path));
        using(var p=new Pen(gold,1.2f))g.DrawPolygon(p,P(path));
        for(int i=0;i<2;i++){
            var s=g.Save();
            if(i==1){g.TranslateTransform(0,136);g.ScaleTransform(1,-1);}
            Line(hi,1.1f,110,13,499,13,511,19,521,12,697,12,702,19);
            Line(A(150,ink),1.8f,119,15,500,15);
            Line(cream,.64f,160,12,292,12,340,11,433,12);
            Edge();
            g.Restore(s);
        }
        Line(ink,7,512,12,512,125);Line(bronze,5,512,12,512,125);
        Line(gold,1.2f,510,12,510,124);Line(hi,.9f,514,12,514,124);
        for(int j=0;j<3;j++)Place(512,24+j*44,0,j==1?.8f:.49f,Jewel);
        Line(ink,8,704,15,704,121);
        Line(mid,6,704,15,704,121);Line(cream,1,702,15,702,121);
        for(int i=0;i<2;i++){
            var s=g.Save();if(i==1){g.TranslateTransform(0,136);g.ScaleTransform(1,-1);}
            for(int j=0;j<3;j++){
                Action orn=Leaf;
                if(hero=="burger")orn=Flame;
                if(hero=="kaiser")orn=Blade;
                if(hero=="rat")orn=Smoke;
                if(hero=="crab")orn=Page;
                Place(704,11+17*j,81,.87f,orn);
            }
            g.Restore(s);
        }
        Place(705,68,0,1.47f,Jewel);
        Circle(76,68,60,ink,11);
        Circle(76,68,60,mid,8);Circle(76,68,63,gold,1.5f);Circle(76,68,58,cream,1);
        for(int k=0;k<56;k++){
            float a=(float)(k*2*PI/56);
            float dx=(float)Cos(a),dy=(float)Sin(a);
            Line(k%2==0?gold:shade,1.5f,76+59*dx,68+59*dy,76+62*dx,68+62*dy);
        }
        for(int i=0;i<2;i++){
            var s=g.Save();if(i==1){g.TranslateTransform(0,136);g.ScaleTransform(1,-1);}
            for(int j=0;j<5;j++){
                float a=(float)((187+j*13)*PI/180);
                Action motif=Leaf;
                if(hero=="rat")motif=j<2?(Action)Smoke:Leaf;
                if(hero=="burger")motif=Flame;
                if(hero=="crab")motif=Page;
                if(hero=="kaiser")motif=Blade;
                Place(76+62*(float)Cos(a),68+62*(float)Sin(a),-101+j*14,1.02f-j*.064f,motif);
            }
            if(hero=="pickle"){Place(16,62,-107,1.4f,Leaf);Place(31,24,-2,.95f,Leaf);}
            if(hero=="burger"){Place(12,61,-85,1.2f,Grate);Place(20,42,-48,1.23f,Flame);}
            if(hero=="rat")Place(13,60,-68,.89f,Cigarette);
            if(hero=="kaiser")Place(20,52,-62,1.29f,Lily);
            if(hero=="crab"){Place(16,60,-64,1.27f,Page);Place(22,37,-40,1,Jewel);}
            Place(40,17,0,.91f,Jewel);
            Place(112,17,0,.97f,Jewel);
            g.Restore(s);
        }
        Place(13,68,0,1.56f,Jewel);
        Place(76,7,0,.92f,Jewel);Place(76,129,0,.92f,Jewel);
        g.CompositingMode=CompositingMode.SourceCopy;
        Oval(76,68,56,56,Color.Transparent);
    }
    static int Clamp(int x){return Min(255,Max(0,x));}
    void Grain(Bitmap m){
        var d=m.LockBits(new Rectangle(0,0,m.Width,m.Height),ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
        byte[] b=new byte[d.Stride*m.Height];Marshal.Copy(d.Scan0,b,0,b.Length);
        for(int y=0;y<m.Height;y++)for(int x=0;x<m.Width;x++){
            int i=y*d.Stride+x*4;
            if(b[i+3]==0)continue;
            double grain=rng.NextDouble()+rng.NextDouble()-1;
            int n=(int)(grain*(6+b[i+1]*.117)+1.6*Sin(x*.025+y*.06)*Sin(y*.121));
            for(int k=0;k<3;k++)b[i+k]=(byte)Clamp(b[i+k]+n);
        }
        Marshal.Copy(b,0,d.Scan0,b.Length);m.UnlockBits(d);
    }
    public static void Run(string root,string only=null) {
        var path=Path.GetFullPath(Path.Combine(root,"../../Assets/ChudSelect/Frontend/Resources/Aram/Hud"));
        Directory.CreateDirectory(path);
        string[] palettes={
            "pickle 091615 142c23 306443 85b94e 95ed69 dcff9e",
            "rat 180f10 33211c 8c502b d7a164 fa4c22 fdd099",
            "burger 160f14 2e1c1b 973521 d15121 ff9e2e fff89d",
            "crab 090e1d 18213d 44519c 98bff2 61efef f2fff4",
            "kaiser 110e1a 2a1e32 66547a c4b6cf c370ff fbe3ff",
            "zombiebrick 170f1d 321e32 954267 ff94ba 6df4cd fff0bc"};
        using(var sheet=new Bitmap(740,4+146*palettes.Length))
        using(var screen=Graphics.FromImage(sheet)){
            screen.Clear(C("404744"));
            int j=0;
            foreach(var line in palettes){
                var p=line.Split(' ');
                if(only!=null && p[0]!=only)continue;
                var a=new Illuminator {hero=p[0],shade=C(p[1]),skin=C(p[2]),mid=C(p[3]),hi=C(p[4]),gem=C(p[5]),aura=C(p[6])};
                using(var big=new Bitmap(2880,544))
                using(var draft=Graphics.FromImage(big))
                using(var dest=new Bitmap(1440,272))
                using(var final=Graphics.FromImage(dest)){
                    a.g=draft;draft.SmoothingMode=SmoothingMode.AntiAlias;draft.ScaleTransform(4,4);a.Paint();
                    final.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    final.DrawImage(big,0,0,1440,272);
                    a.Grain(dest);
                    if(dest.GetPixel(152,136).A!=0 || dest.GetPixel(598,136).A!=255)throw new Exception("Invalid matte");
                    dest.Save(Path.Combine(path,p[0]+".png"),ImageFormat.Png);
                    screen.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    screen.DrawImage(dest,10,7+146*j++,720,136);
                }
            }
            if(only==null)sheet.Save(Path.Combine(root,"Preview.png"),ImageFormat.Png);
        }
    }
}
