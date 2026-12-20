$a='Authoring/Source/kaiser'
$u='Assets/ChudSelect/Champions/kaiser'
$src=Get-Content "$a/PreIronView.cs" -Raw
$src=$src.Substring(0,$src.IndexOf('        sealed class Rig'))+"    }`n}`n"
$src=$src.Replace("Rig warden,mog,ghost;","IronMotion warden,mog,ghost;`n        FaultStone fractures;")
$src=$src.Replace('new Rig(transform,"Kaiser/','new IronMotion(transform,"Kaiser/Iron')
$src=$src.Replace('            sounds=gameObject','            fractures=new FaultStone(transform,armor);
            sounds=gameObject').Replace('Destroy(armor);','fractures?.Dispose();Destroy(armor);')
$src=$src.Replace('            bool hot=','            if(cue==Cue.Impact||cue==Cue.Crush)fractures.Strike(World(p,Ground),(float)radius);
            bool hot=')
$src=$src.Replace('            clock+=dt;','            fractures.Tick(dt);
            clock+=dt;')
$src=$src.Replace('            float gesture=Sin(PI*cast);','')
$i=$src.IndexOf('            hero.Pose(')
$j=$src.IndexOf('            for(int i=0;i<flashes.Length;i++)',$i)
$src=$src.Substring(0,$i)+'            hero.Pose(at,World(Kit.Facing),scale,clock,delta,Kit,crowned?-1:TestFrame,pose,cast);
            if(crowned)mog.Regalia(power);
            bool active=Kit.GhostTime>0;
            ghost.Root.gameObject.SetActive(active);
            if(active)ghost.Pose(World(Kit.Ghost,Ground+.19f+.09f*Sin(clock*4)),World(Kit.GhostFacing),
                .78f,clock,Vector3.zero,Kit,-1,pose,cast,true);

'+$src.Substring($j)
$src=$src.Replace('3.8f*scale','4.14f*scale').Replace('3.6f*scale','4.01f*scale')
$src=$src.Replace("            float slam=Kit.Slam>0?1-(float)Kit.Slam/.92f:Kit.Combo==3?attack:1;","")
$src |Set-Content "$a/KaiserView.new.cs"
$verify='Authoring/Champions/kaiser/Verify.ps1'
$test=(Get-Content $verify -Raw).Replace('"$assets/KaiserView.cs"','"$assets/KaiserView.cs" "$assets/IronMotion.cs" "$assets/FaultStone.cs"')
$test.Replace('"$assets/KaiserView.cs" "$assets/IronMotion.cs" "$assets/FaultStone.cs"','"Authoring/Source/kaiser/KaiserView.new.cs" "Authoring/Source/kaiser/IronMotion.cs" "Authoring/Source/kaiser/FaultStone.cs"').Replace('$PSScriptRoot','Authoring/Champions/kaiser') | Set-Content "$a/Preview.ps1"
& "$a/Preview.ps1"

