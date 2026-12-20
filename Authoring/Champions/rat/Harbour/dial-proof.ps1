# Standalone layout proof from the actual slot and timing methods. No Unity process.
Add-Type -AssemblyName System.Drawing
$source = Get-Content Assets/ChudSelect/Champions/rat/DanielDial.cs -Raw
$methods = $source.Substring($source.IndexOf('static void Veil'))
$methods = $methods.Replace('new Color(.52f,.46f,.39f,.28f)','Color.FromArgb(71,132,117,99)').Replace('new Color(1,1,.93f,.34f)','Color.FromArgb(86,255,255,237)')
$reticle=Get-Content Assets/ChudSelect/Champions/rat/DanielReticle.cs -Raw
$reticle=$reticle.Substring($reticle.IndexOf('RatCombat observed;'))
$reticle=$reticle.Replace('new Color(', 'Tint(').Replace('var saved=GUI.matrix;', 'var saved=g.Save();').Replace('GUI.matrix=saved;', 'g.Restore(saved);').Replace('GUIUtility.RotateAroundPivot(angle,new Vector2(x,y));','g.TranslateTransform(x,y); g.RotateTransform(angle); g.TranslateTransform(-x,-y);')
$methods=$methods.Substring(0,$methods.LastIndexOf('    }'))
$cs=@"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using static System.Math;
namespace Proof {
public class RatHud {
    class RatNicotine { public const float LightDuration=1.8f,IgniteAt=1.32f,Window=.19f; }
    static Color Tint(float r,float g,float b,float a)=>Color.FromArgb((int)(255*a),(int)(255*r),(int)(255*g),(int)(255*b));
    class GUI {public static Color color=Color.White;}
    class Time {public static float time=1;}
    class Mark {public int Count=3;}
    class DanielBeat {public static float Compression(RatCombat k)=>0;}
    class State {public float Channel=0,Drag=0;}
    class RatCombat {
        public int Hits=0,LastDamage=278,ChompStacks=3,BitePending=0;
        public float Feedback=0,AutoDelay=0,Period=.295f,Q=0,Plunge=0,Dig=0,Miss=0;
        public bool Hyper=false;
        public const int BiteTicks=9;
        public string LastSkill="Chomp";
        public State N=new State();
        public Mark[] Cheese={new Mark()};
        public int[] Targets={0};
        public bool CanChomp(int index)=>true;
    }
    static float Ceil(float x)=>(float)Ceiling(x);
    static float Sqrt(float x)=>(float)Math.Sqrt(x);
    static float Clamp01(float x)=>Max(0,Min(1,x));
    static Color Ink=Color.FromArgb(243,24,17,15),Shade=Color.FromArgb(240,5,5,7),Mint=Color.FromArgb(171,255,207),
      Coral=Color.Coral,White=Color.FromArgb(255,242,208),Gold=Color.FromArgb(250,191,99),Muted=Color.Gray,Brass=Color.FromArgb(179,125,62);
    static Bitmap atlas;
    static Graphics g;
    static void Stamp(int id,float x,float y,float w,float h,Color c,float from=0,float to=1){
        using(var a=new ImageAttributes()){
            a.SetColorMatrix(new ColorMatrix(){Matrix00=c.R/255f,Matrix11=c.G/255f,Matrix22=c.B/255f,Matrix33=c.A/255f});
            g.DrawImage(atlas,Rectangle.Round(new RectangleF(x+w*from,y,w*(to-from),h)),(id%4+from)*128,(id/4)*128,(to-from)*128,128,GraphicsUnit.Pixel,a);
        }
    }
    static void Label(float x,float y,float w,string value,Color c,int size=13){
        using(var f=new Font("Arial",size,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(c))
        using(var fmt=new StringFormat(){Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
           g.DrawString(value,f,b,new RectangleF(x,y,w,24),fmt);
    }
    public void Render(string src,string dst){
        using(atlas=new Bitmap(src))
        using(var image=new Bitmap(1100,424))
        using(g=Graphics.FromImage(image)){
          g.Clear(Color.FromArgb(68,71,62)); g.ScaleTransform(2,2);
          DrawFlint(275,48,.61f);
          Veil(275,153,678,157);
          for(int i=-1;i<=1;i++) Stamp(7,275+i*112-9,117,18,14,Brass);
          Slot(0,107,124,"Q","CHOMP",0,"3 / 3 cheese",false,true);
          Slot(1,219,124,"E","SEWER DIVE",3.6f,"Ready");
          Slot(2,331,124,"C","SMALL CIG",0,"Light");
          Slot(3,443,124,"R","NICCY RUSH",0,"Channel");
          image.Save(dst,ImageFormat.Png);
          g.Clear(Color.FromArgb(68,71,62));
          g.FillRectangle(Brushes.Wheat,0,0,275,212);
          g.FillRectangle(Brushes.MidnightBlue,275,0,275,212);
          Reticle(new RatCombat(),140,47);
          BiteFlash(410,47,1,3);
          Reticle(new RatCombat{Q=3,Hits=1,Feedback=.43f},410,47);
          Reticle(new RatCombat{Q=3,Miss=.4f},140,148);
          Reticle(new RatCombat{Dig=1.4f},410,148);
          image.Save(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(dst),"Reticle.png"),ImageFormat.Png);
        }
    }
$methods
$reticle
"@
Add-Type -ReferencedAssemblies System.Drawing.Common,System.Drawing.Primitives,System.Private.Windows.Core,System.Private.Windows.GdiPlus,System.ComponentModel.Primitives -TypeDefinition $cs -ErrorAction Stop
[Proof.RatHud]::new().Render((Resolve-Path 'Assets/ChudSelect/Champions/rat/Resources/DanielHarbour/Insignia.png').Path,"$PSScriptRoot/Dial.png")
