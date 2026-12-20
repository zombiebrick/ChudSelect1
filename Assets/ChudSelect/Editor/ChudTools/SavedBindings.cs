using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ChudSelect.Editor
{
    // Compare the serialized references on disk, without opening or modifying a Unity scene.
    internal static class SavedBindings
    {
        const string Root="Assets/ChudSelect/";
        const string Id=@"(-?[1-9]\d*)";
        const string Reference=@"\{fileID: "+Id+@", guid: ([a-f0-9]{32}),\s+type: (\d+)\}";

        static Match Read(string source,string pattern,string field)
        {
            var match=Regex.Match(source,pattern,RegexOptions.Multiline);
            if(!match.Success)throw new InvalidDataException("missing or invalid "+field);
            return match;
        }

        static string GuidOf(string path)
        {
            return Read(File.ReadAllText(Root+path+".meta"),@"^guid: ([a-f0-9]{32})",path).Groups[1].Value;
        }

        static string[] List(string data,string key)
        {
            var list=Read(data,"^  "+key+@":\n((?:  - [^\n]+\n?)+)",key).Groups[1].Value;
            return list.TrimEnd().Split('\n').Select(line=>line.Substring(4).Trim()).ToArray();
        }

        static void Validate(string data,string key,string guid)
        {
            if(Read(data,"^  "+key+": "+Reference,key).Groups[2].Value!=guid)
                throw new InvalidDataException(key+" does not reference Daniel.fbx");
        }

        public static string Run()
        {
            try
            {
                string fbx=GuidOf("Art/Rat/Daniel.fbx");
                var stage=File.ReadAllText(Root+"Frontend/Stage/Resources/StageDaniel.asset").Replace("\r","");
                var objects=File.ReadAllText(Root+"Scenes/RatTraining.unity").Replace("\r","")
                    .Split(new[]{"--- !u!"},StringSplitOptions.None);
                string script=GuidOf("Runtime/TrainingPlayer.cs");
                var pilot=objects.Single(o=>o.Contains("m_Script: {fileID: 11500000, guid: "+script+","));
                string animator=Read(pilot,@"^  model: \{fileID: "+Id+@"\}","TrainingPlayer.model").Groups[1].Value;
                var model=objects.Single(o=>o.StartsWith("95 &"+animator+" stripped\n"));
                string instance=Read(model,@"^  m_PrefabInstance: \{fileID: "+Id+@"\}","Animator prefab").Groups[1].Value;
                var prefab=objects.Single(o=>o.StartsWith("1001 &"+instance+"\n"));
                Validate(prefab,"m_SourcePrefab",fbx);
                Validate(model,"m_CorrespondingSourceObject",fbx);
                Validate(stage,"model",fbx);

                var clips=List(pilot,"clips");
                var actions=List(stage,"actions");
                if(clips.Length<9 || clips.Length!=actions.Length || clips.Distinct().Count()!=clips.Length)
                    throw new InvalidDataException("missing or duplicate clips, scene="+clips.Length+" stage="+actions.Length);
                for(int i=0;i<clips.Length;i++)
                    if(Read(clips[i],"^"+Reference+"$","clip "+i).Groups[2].Value!=fbx || clips[i]!=actions[i])
                        throw new InvalidDataException("clip sub-asset mismatch at "+i);

                var coat=List(stage,"coat");
                if(coat.Length!=11)throw new InvalidDataException("stage coat needs 11 materials");
                var seen=new bool[coat.Length];
                string renderer=null;
                foreach(string item in prefab.Split(new[]{"    - target: "},StringSplitOptions.None).Skip(1))
                {
                    if(!item.Contains("propertyPath: m_Materials.Array.data["))continue;
                    var target=Read(item,"^"+Reference,"coat renderer");
                    if(renderer==null)renderer=target.Groups[1].Value;
                    if(target.Groups[1].Value!=renderer || target.Groups[2].Value!=fbx)
                        throw new InvalidDataException("coat overrides target different renderers");
                    int slot=int.Parse(Read(item,@"propertyPath: m_Materials\.Array\.data\[(\d+)\]","coat index").Groups[1].Value);
                    var material=Read(item,"objectReference: ("+Reference+")","coat slot "+slot).Groups[1].Value;
                    if(slot>=coat.Length || seen[slot] || material!=coat[slot])
                        throw new InvalidDataException("coat mismatch or duplicate slot "+slot);
                    seen[slot]=true;
                }
                if(seen.Contains(false))throw new InvalidDataException("missing coat override "+Array.IndexOf(seen,false));
                return "PASS saved Daniel RatTraining / StageDaniel FBX GUID, "+clips.Length+" clip references and "+coat.Length+" coat slots\n";
            }
            catch(Exception e){return "FAIL saved Daniel RatTraining / StageDaniel bindings: "+e.Message+"\n";}
        }
    }
}
