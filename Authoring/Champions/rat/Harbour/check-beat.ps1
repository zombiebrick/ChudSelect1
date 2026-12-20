# Evaluate the actual impact clock in the host tick domain.
$ErrorActionPreference='Stop'
$clock=Get-Content Assets/ChudSelect/Champions/rat/DanielBeat.cs -Raw
$clock=$clock.Replace('namespace ChudSelect','namespace BeatTest').Replace('using static UnityEngine.Mathf;','using static TestMath;')
Add-Type -TypeDefinition ($clock+@"
public static class TestMath {
  public static float Clamp(float x,float a,float b)=>System.Math.Clamp(x,a,b);
  public static float InverseLerp(float a,float b,float x)=>Clamp((x-a)/(b-a),0,1);
  public static float Lerp(float a,float b,float f)=>a+(b-a)*f;
  public static float SmoothStep(float a,float b,float f)=>Lerp(a,b,f*f*(3-2*f));
}
namespace BeatTest {
 public class RatCombat {public float Attack; public int BitePending,ChompTarget;}
 public class BeatProof {
    public static void Check(int target){
      var k=new RatCombat { Attack=.295f, ChompTarget=-1 };
      float previous=0;
      for(int i=0;i<=18;i++){
        k.BitePending=System.Math.Max(9-i,0);
        if(i==9) k.ChompTarget=target;
        float age=DanielBeat.Age(k), compression=DanielBeat.Compression(k);
        void Assert(bool ok){if(!ok) throw new System.Exception("tick "+i+" target "+target+" age "+age);}
        Assert(age+.00001f>=previous);
        if(target<0 || i<9) Assert(compression==0 && System.Math.Abs(age-(.295f-k.Attack))<.00001f);
        if(target>=0 && i>=9 && i<12) Assert(System.Math.Abs(age-.15f)<.00001f && compression>.999f);
        if(i==18)Assert(compression==0 && age==.295f);
        previous=age;
        k.Attack=System.Math.Max(0,k.Attack-1f/60);
      }
    }
 }
}
"@)
[BeatTest.BeatProof]::Check(-1)
[BeatTest.BeatProof]::Check(0)
"Confirmed and missed bite clocks passed"
