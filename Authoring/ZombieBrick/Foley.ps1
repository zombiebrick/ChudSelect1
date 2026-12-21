# Render deterministic brick-on-brick foley offline. No audio-thread synthesis.
$ErrorActionPreference='Stop'
Add-Type -TypeDefinition @"
using System;
using System.IO;
using static System.Math;
public static class BrickSlide {
    public static void Bake(string path,int take) {
        const int hz=44100;
        int n=(int)(hz*(.38+.016*take));
        var rng=new Random(941+take);
        var samples=new double[n];
        double fine=0, body=0, grit=0, peak=0, rough=0;
        const double contact=.115;
        double drag=contact+.008+.003*take;
        double dc=0, chip=0, dust=0, low=0, prior=0;
        double theta=2*PI*(398+take*39)/hz;
        double f=1+.044*(take-1);
        for(int k=0;k<n;k++){
            double t=k/(double)hz,u=t/drag;
            double white=2*rng.NextDouble()-1;
            fine+=.68*(white-fine);
            body+=.17*(white-body);
            rough+=.044*(white-rough);
            grit*=.962;
            if(rng.NextDouble()<.024+.046*u)grit=rng.NextDouble();
            double pressure=Min(1,t*280)*Min(1,Max(0,(1-u)*5));
            double chatter=.67+.22*Sin(2*PI*(23*f*t+167*t*t))+.11*Sin(2*PI*97*f*t);
            double scrape=pressure*chatter*(.32+1.1*grit)*((.22+.26*u)*(fine-body)+1.48*(body-rough));
            // Drag excites a damped brick mode. The same grains drive both layers.
            double ring=1.978*Cos(theta)*low-.989*.989*prior+.012*scrape;
            prior=low;low=ring;
            double a=t-contact;
            double click=a<0?0:Exp(-85*a)*(.44*Sin(2*PI*259*f*a)+.25*Sin(2*PI*709*f*a)+.17*Sin(2*PI*1910*f*a))
                            +.43*Exp(-194*a)*fine;
            // Tiny displaced chips bounce asynchronously after the edge strikes.
            chip*=.991;
            if(a>0 && rng.NextDouble()<.006*Exp(-12*a))chip=.2+.8*rng.NextDouble();
            dust*=.996;
            if(a>0 && rng.NextDouble()<.023*Exp(-16*a))dust=rng.NextDouble();
            double tail=(.46*chip*(fine-body)+.36*dust*body)*Exp(-9*Max(0,a));
            double s=scrape+.15*ring+click+tail+.32*Exp(-84*t)*Sin(2*PI*(155+17*take)*t);
            dc+=.0045*(s-dc);
            s=Tanh(1.12*(s-dc))*Min(1,(n-1-k)/450.0);
            samples[k]=s;
            peak=Max(peak,Abs(s));
        }
        using(var w=new BinaryWriter(File.Create(path))){
            w.Write(0x46464952);w.Write(36+n*2);w.Write(0x45564157);w.Write(0x20746d66);
            w.Write(16);w.Write(65537);w.Write(hz);w.Write(hz*2);w.Write(1048578);
            w.Write(0x61746164);w.Write(n*2);
            foreach(var x in samples)w.Write((short)(x*25800/peak));
        }
    }
}
"@
foreach($take in 0..2){
 [BrickSlide]::Bake((Join-Path $PSScriptRoot "../../Assets/ChudSelect/Champions/zombiebrick/Resources/ZombieBrick/Slide$take.wav"),$take)
}
