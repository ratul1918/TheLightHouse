using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    // Forced alignment times are in centiseconds. Interpolate around boundaries so short
    // closures stay distinct even when a vowel follows immediately.
    internal sealed class PhonemeTrack
    {
        internal readonly struct Pose
        {
            internal readonly float open,round,wide,press,bite,teeth,lift,forward;
            internal Pose(float open, float round=0,float wide=0,float press=0,float bite=0,
                float teeth=0,float lift=0,float forward=0)
            {
                this.open=open; this.round=round; this.wide=wide; this.press=press; this.bite=bite;
                this.teeth=teeth; this.lift=lift; this.forward=forward;
            }
            internal static Pose Blend(Pose a,Pose b,float t) => new(
                Mathf.Lerp(a.open,b.open,t),Mathf.Lerp(a.round,b.round,t),Mathf.Lerp(a.wide,b.wide,t),
                Mathf.Lerp(a.press,b.press,t),Mathf.Lerp(a.bite,b.bite,t),Mathf.Lerp(a.teeth,b.teeth,t),
                Mathf.Lerp(a.lift,b.lift,t),Mathf.Lerp(a.forward,b.forward,t));
        }

        static Dictionary<string,PhonemeTrack> tracks;
        readonly (float time,Pose pose)[] keys;

        PhonemeTrack(string[] fields)
        {
            var frames=new List<(float,Pose)>();
            for(int i=1;i<fields.Length;i++)
            {
                var pair=fields[i].Split(':');
                float start=int.Parse(pair[0]);
                string phone=pair[1];
                frames.Add((start,Shape(phone)));
                // Keep the stressed opening, then glide to the final vowel before the next consonant.
                string end=phone switch { "AY" or "EY"=>"IH", "OW" or "AW"=>"UW", _=>null };
                if(end==null || i+1>=fields.Length) continue;
                float duration=int.Parse(fields[i+1].Split(':')[0])-start;
                if(duration>=11) frames.Add((start+duration*.65f,Shape(end)));
            }
            keys=frames.ToArray();
        }

        internal static PhonemeTrack Find(string id)
        {
            if(tracks==null)
            {
                tracks=new();
                var source=Resources.Load<TextAsset>("ActorPhones");
                if(source)
                    foreach(var line in source.text.Split('\n',StringSplitOptions.RemoveEmptyEntries))
                    {
                        var fields=line.Trim().Split(' ');
                        if(fields.Length>1) tracks[fields[0]]=new PhonemeTrack(fields);
                    }
            }
            return tracks.TryGetValue(id,out var track) ? track : null;
        }

        internal Pose At(float seconds)
        {
            // Lips prepare a little ahead of the acoustic boundary.
            float t=seconds*100+1.8f;
            Pose last=default;
            for(int i=0;i<keys.Length;i++)
            {
                float width=i+1<keys.Length ? Mathf.Min(4f,(keys[i+1].time-keys[i].time)*.45f) : 4;
                if(i>0) width=Mathf.Min(width,(keys[i].time-keys[i-1].time)*.45f);
                if(t<keys[i].time-width) return last;
                if(t<keys[i].time+width)
                    return Pose.Blend(last,keys[i].pose,Mathf.SmoothStep(0,1,Mathf.InverseLerp(keys[i].time-width,keys[i].time+width,t)));
                last=keys[i].pose;
            }
            return last;
        }

        static Pose Shape(string p) => p switch
        {
            "P" or "B" or "M" => new(0,press:1),
            "F" or "V" => new(.21f,bite:1,teeth:.69f),
            "AA" or "AH" or "AY" => new(.88f,wide:.12f),
            "AE" or "AW" => new(.81f,wide:.60f),
            "EH" or "EY" => new(.5f,wide:.64f),
            "IH" or "IY" or "Y" => new(.34f,wide:.84f,teeth:.25f),
            "AO" or "OW" => new(.68f,.82f),
            "W" or "UW" or "UH" => new(.36f,1),
            "ER" or "R" => new(.32f,.48f),
            "SH" or "CH" or "JH" or "ZH" => new(.27f,.59f),
            "S" or "Z" => new(.23f,wide:.5f,teeth:.52f),
            "L" => new(.44f,wide:.27f,lift:1),
            "T" or "D" or "N" => new(.31f,wide:.16f,teeth:.16f,lift:.92f),
            "DH" or "TH" => new(.39f,wide:.23f,lift:.56f,forward:.96f),
            "SIL" or "SPN" => default,
            _ => new(.26f)
        };
    }
}
