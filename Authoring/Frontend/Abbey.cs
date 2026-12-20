using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class Abbey
{
    const string Dir="Assets/ChudSelect/Frontend/Resources/Menu/";
    static readonly Color G=Color.FromArgb(228,189,106), Light=Color.FromArgb(255,240,179);
    static readonly Pen gold=new Pen(G,1.15f), thin=new Pen(G,.72f), bright=new Pen(Light,1.2f);
    static void Plate(string name,int w,int h,Action<Graphics> paint)
    {
        using(var b=new Bitmap(w*3,h*3))
        using(var g=Graphics.FromImage(b))
        {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(3,3);
            paint(g);
            b.Save(Dir+name+".png",ImageFormat.Png);
        }
    }
    static void Curl(Graphics g)
    {
        g.DrawBezier(gold,4,35,21,35,33,18,25,16);
        g.DrawBezier(thin,25,16,18,14,18,25,25,28);
        g.DrawBezier(thin,25,28,47,37,44,14,34,22);
        g.DrawArc(gold,32,21,6,6,220,-290);
        g.DrawBezier(gold,18,35,29,33,38,43,50,35);
        g.DrawBezier(thin,24,35,28,29,40,29,50,35);
    }
    static void Button(bool hot)
    {
        Plate(hot?"Seal":"Slate",420,70,g=>{
            PointF[] pts={new PointF(2,35),new PointF(21,13),new PointF(31,13),new PointF(39,4),new PointF(381,4),new PointF(389,13),new PointF(399,13),new PointF(418,35),new PointF(399,57),new PointF(389,57),new PointF(381,66),new PointF(39,66),new PointF(31,57),new PointF(21,57)};
            var path=new GraphicsPath();path.AddPolygon(pts);
            var gradient=new PathGradientBrush(path){CenterColor=hot?Color.FromArgb(152,76,21):Color.FromArgb(39,34,29),SurroundColors=new[]{hot?Color.FromArgb(50,16,8):Color.FromArgb(8,8,11)}};
            g.FillPath(gradient,path);g.DrawPath(gold,path);
            foreach(int sx in new[]{1,-1})foreach(int sy in new[]{1,-1})
            {
                var st=g.Save();g.TranslateTransform(sx<0?420:0,sy<0?70:0);g.ScaleTransform(sx,sy);
                Curl(g);g.DrawLine(thin,46,7,166,7);
                g.DrawBezier(thin,46,7,28,7,46,20,53,10);
                g.Restore(st);
            }
            g.DrawLine(bright,166,4,254,4);
        });
    }
    static void Title()
    {
        Plate("Scripture",500,250,g=>{
            var f=new FontFamily("Georgia");
            for(int i=0;i<2;i++)
            {
                var p=new GraphicsPath();
                p.AddString(i==0?"CHUD":"SELECT",f,1,100,Point.Empty,StringFormat.GenericTypographic);
                var r=p.GetBounds();float width=i==0?374:458,y=i==0?17:134;
                var m=new Matrix();m.Translate(250-width/2,y);m.Scale(width/r.Width,(i==0?105:92)/r.Height);m.Translate(-r.X,-r.Y);p.Transform(m);
                var save=g.Save();g.TranslateTransform(0,5);g.DrawPath(new Pen(Color.Black,5){LineJoin=LineJoin.Round},p);
                g.FillPath(Brushes.SaddleBrown,p);g.Restore(save);
                var b=new LinearGradientBrush(p.GetBounds(),G,Light,90f);
                b.InterpolationColors=new ColorBlend{Colors=new[]{Light,Color.FromArgb(240,200,128),Color.FromArgb(156,92,33),Color.FromArgb(249,217,141),Color.FromArgb(195,134,66)},Positions=new[]{0f,.33f,.55f,.75f,1f}};
                g.FillPath(b,p);g.DrawPath(bright,p);
            }
        });
    }
    public static void Main()
    {
        Directory.CreateDirectory(Dir);Button(false);Button(true);Title();
        Plate("Rose",540,540,g=>{
            g.TranslateTransform(270,270);
            foreach(int r in new[]{72,78,189,196,234,246,252})g.DrawEllipse(gold,-r,-r,2*r,2*r);
            for(int i=0;i<16;i++)
            {
                var petal=new GraphicsPath();
                petal.AddBezier(0,-79,-42,-113,-23,-165,0,-188);
                petal.AddBezier(0,-188,23,-165,42,-113,0,-79);
                var b=new LinearGradientBrush(petal.GetBounds(),i%2==0?Color.FromArgb(112,33,24):Color.FromArgb(18,90,101),Color.FromArgb(16,12,20),90f);
                g.FillPath(b,petal);g.DrawPath(gold,petal);
                g.DrawEllipse(thin,-18,-233,36,36);
                for(int j=0;j<4;j++){g.DrawEllipse(thin,-6,-229,12,13);g.TranslateTransform(0,-215);g.RotateTransform(90);g.TranslateTransform(0,215);}
                g.DrawLine(bright,0,-235,0,-265);
                g.RotateTransform(22.5f);
            }
            Point[] cross={new Point(-9,-51),new Point(9,-51),new Point(5,-23),new Point(37,-28),new Point(37,-7),new Point(5,-12),new Point(10,53),new Point(-10,53),new Point(-5,-12),new Point(-37,-7),new Point(-37,-28),new Point(-5,-23)};
            g.FillPolygon(new SolidBrush(G),cross);g.DrawPolygon(bright,cross);
        });
    }
}
