using System;
using UnityEngine;

namespace TheLightHouse
{
    [Serializable]
    public sealed class KeeperProfile
    {
        public int jacket, sweater, trousers, boots, difficulty = 1;
        internal static readonly string[] Colors = { "Original", "Atlantic", "Pine", "Oxblood", "Ochre", "Slate" };
        internal static readonly Color32[] Swatches =
        {
            new(139,118,90,255), new(58,115,163,255), new(64,126,100,255),
            new(163,69,57,255), new(218,159,66,255), new(112,119,137,255)
        };
        static readonly Color[] Dye =
        {
            Color.white,new(.43f,1.12f,2.55f),new(.48f,1.46f,1.04f),
            new(1.94f,.44f,.43f),new(2.65f,1.42f,.41f),new(.53f,.66f,.94f)
        };

        internal static KeeperProfile Current { get; private set; } = new();
        internal static bool Guest { get; private set; }
        internal static string Account { get; private set; }
        internal static bool Ready => Guest || !string.IsNullOrEmpty(Account);
        static string Key => Guest ? "keeper.guest" : "keeper.user."+Account;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset()
        {
            Current = new();
            Account = null;
            Guest = false;
        }

        internal static void Enter(string account, KeeperProfile remote)
        {
            Guest = string.IsNullOrEmpty(account);
            Account = account;
            var cached = PlayerPrefs.GetString(Key,"");
            var profile = remote;
            if (profile == null && !string.IsNullOrEmpty(cached))
                try { profile = JsonUtility.FromJson<KeeperProfile>(cached); } catch (ArgumentException) { }
            Commit(profile ?? new());
            GameEvents.RaiseKeeperProfileSelected();
        }

        internal static void Commit(KeeperProfile profile)
        {
            for (int i=0;i<4;i++) profile.Set(i,Mathf.Clamp(profile.Get(i),0,Colors.Length-1));
            profile.difficulty = Mathf.Clamp(profile.difficulty,0,2);
            Current = profile;
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(profile));
            PlayerPrefs.Save();
        }

        internal KeeperProfile Copy() => (KeeperProfile)MemberwiseClone();
        internal int Get(int i) => i switch { 0=>jacket, 1=>sweater, 2=>trousers, _=>boots };
        internal void Set(int i,int value)
        {
            switch (i)
            {
                case 0: jacket=value; break;
                case 1: sweater=value; break;
                case 2: trousers=value; break;
                case 3: boots=value; break;
            }
        }

        internal Color Tint(string region) => Dye[region switch
        {
            "Jacket"=>jacket, "Sweater"=>sweater, "Trousers"=>trousers, "Boots"=>boots, _=>0
        }];

        internal static void ApplySleeves(SkinnedMeshRenderer skin)
        {
            if (!skin || Current.jacket==0) return;
            var mesh = Resources.Load<Mesh>("KeeperSleeves");
            if (!mesh || skin.sharedMesh.vertexCount!=mesh.vertexCount) return;
            var material=skin.sharedMaterial;
            skin.sharedMesh=mesh;
            skin.sharedMaterials=new[]{material,material};
            var dye=new MaterialPropertyBlock();
            dye.SetColor("_BaseColor",Current.Tint("Jacket"));
            skin.SetPropertyBlock(dye,1);
        }
    }
}
