# Exercise the runtime shuffle against the actual clip names without Unity.
$ErrorActionPreference='Stop'
$src=Get-Content Assets/ChudSelect/Runtime/RatAudio.cs -Raw
$fields=[regex]::Match($src,'(?s)readonly string\[\] steel.*?int available;').Value
$edge=[regex]::Match($src,'(?s)void Edge\(int index\).*?\n        }').Value
$effects=[regex]::Match($src,'(?s)static readonly string\[\] effects.*?};').Value
Add-Type -TypeDefinition @"
using System;
using System.IO;
using System.Collections.Generic;
public class TakeTest {
    $fields
    $effects
    $edge
    Random random=new Random(754);
    HashSet<string> bag=new HashSet<string>();
    string last;
    void Play(string key,float level,float pitch,float delay,float pan) {
        if(key==last || !bag.Add(key)) throw new Exception("repeat "+key);
        if(!File.Exists("Assets/ChudSelect/Champions/rat/Resources/DanielFoley/"+key+".wav"))throw new Exception(key);
        last=key;
    }
    public void Test(){
        foreach(string s in effects)
            if(s.StartsWith("call_") || Directory.GetFiles("Assets/ChudSelect/Resources/RatAudio",s+".*").Length<1)
                throw new Exception(s);
        for(int i=0;i<10000;i++){
            if(i%10==0)bag.Clear();
            Edge(i);
        }
    }
}
"@
[TakeTest]::new().Test()
"Passed 10000 draws and legacy effects lookup"
