# Sample actual pivot and impulse functions without starting Unity.
$ErrorActionPreference='Stop'
$file=Get-Content Assets/ChudSelect/Champions/rat/DanielPivot.cs -Raw
$pivot=$file.Substring($file.IndexOf('readonly float[] footYaw'))
$pivot=$pivot.Substring(0,$pivot.IndexOf('void AnimateBite'))
$file=Get-Content Assets/ChudSelect/Champions/rat/DanielCamera.cs -Raw
$decay=$file.Substring($file.IndexOf('float q=impactRate'))
$decay=$decay.Substring(0,$decay.IndexOf('boom=SmoothDamp'))
Add-Type -TypeDefinition @"
using System;
using static System.MathF;
public class PivotProof {
    float turn;
    static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);
    static float Clamp01(float x)=>Clamp(x,0,1);
    static float DeltaAngle(float a,float b)=>((b-a+540)%360)-180;
    static float Lerp(float a,float b,float u)=>a+(b-a)*Clamp01(u);
    static float SmoothStep(float a,float b,float u)=>Lerp(a,b,u*u*(3-2*u));
    $pivot
    public void Test(int fps){
        float dt=1f/fps;
        StepPivot(350,dt,true);
        float impact=0,impactRate=11,peak=0,yaw=350;
        int[] lifts=new int[2];
        for(int i=0;i<fps*3;i++){
            float t=i*dt;
            turn=t<1?1:t<2?-1:0;
            yaw=(yaw+turn*220*dt+360)%360;
            StepPivot(yaw,dt,false);
            if(footLift[0]*footLift[1]>0) throw new Exception("both airborne");
            for(int j=0;j<2;j++){
                if(Abs(DeltaAngle(yaw,footYaw[j]))>34.01f) throw new Exception("foot lag");
                if(footLift[j]>.03f)lifts[j]++;
            }
            $decay
            peak=Max(peak,impact);
        }
        if(stepping>=0 || pivoting || Min(lifts[0],lifts[1])<2 || peak>.23f || peak<.2f || Abs(impact)>.0001f)
            throw new Exception("settle");
        Console.WriteLine(fps+" fps both paws stepped and settled, maximum impulse "+peak);
    }
}
"@
foreach($fps in 30,60,120,144){[PivotProof]::new().Test($fps)}
