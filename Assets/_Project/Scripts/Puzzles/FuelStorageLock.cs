using UnityEngine;

namespace TheLightHouse
{
    public sealed class FuelStorageLock : MonoBehaviour, IPhysicalControls
    {
        const string SaveKey = "reserve-lock";
        [SerializeField] string solution = "1746";
        [SerializeField] ReserveFuel reserve;
        [SerializeField] Transform shackle, lid;
        [SerializeField] Transform[] wheels;
        [SerializeField] TextMesh[] readout;
        [SerializeField] TextMesh serviceTag;
        readonly int[] digits = new int[4];
        bool unlocked;
        float deniedUntil;
        Vector3 closedShackle;
        Quaternion closedLid;

        internal int Digit(int wheel) => digits[wheel];
        internal bool Denied => !unlocked && Time.time < deniedUntil;
        public bool Unlocked => unlocked;
        internal bool TagRead { get; private set; }
        internal string TagText => TagRead ? $"Reserve storage   ·   {solution}" : "Inspect the service tag beside the shackle";
        internal string Tag => solution;
        internal void ReadTag()
        {
            if (TagRead || unlocked) return;
            TagRead = true;
            FindAnyObjectByType<SaveSystem>()?.WritePhysicalState(SaveKey + "-tag", "1");
        }
        internal bool MatchesCombination => !unlocked && Code == solution;
        public bool CanOperate(int control) => !unlocked && control is >= 0 and <= 4;

        void Awake()
        {
            if (shackle) closedShackle = shackle.localPosition;
            if (lid) closedLid = lid.localRotation;
            if (serviceTag) serviceTag.text = "RESERVE\n" + string.Join<char>(" ", solution);
        }

        void Start() => Restore();

        internal void Restore()
        {
            var save = FindAnyObjectByType<SaveSystem>();
            TagRead = save && save.ReadPhysicalState(SaveKey + "-tag") == "1";
            string value = save?.ReadPhysicalState(SaveKey);
            unlocked = value?.Length == 5 && value[4] == '1';
            for (int i = 0; i < 4; i++)
                digits[i] = value?.Length == 5 && value[i] >= '0' && value[i] <= '9' ? value[i] - '0' : 0;
            Refresh();
        }

        string Code => $"{digits[0]}{digits[1]}{digits[2]}{digits[3]}";
        void Refresh()
        {
            if (shackle) shackle.localPosition = closedShackle + (unlocked ? Vector3.up * .095f : Vector3.zero);
            if (lid) lid.localRotation = closedLid * Quaternion.Euler(unlocked ? -104 : 0, 0, 0);
            for (int i = 0; i < digits.Length; i++)
            {
                if (i < wheels.Length && wheels[i]) wheels[i].localRotation = Quaternion.Euler(digits[i] * 36, 0, 0);
                if (i < readout.Length && readout[i]) readout[i].text = digits[i].ToString();
            }
            if (reserve) reserve.RefreshAccess();
        }

        public string Describe(int control)
        {
            if (control == 5) return TagText;
            if (unlocked) return "Reserve storage unlocked";
            if (control < 4) return $"Turn wheel {control + 1} · {digits[control]}";
            return Time.time < deniedUntil ? "Shackle sticks · check the service tag" : "Try shackle · " + Code;
        }

        public void Operate(int control)
        {
            if (unlocked || control == 5) return;
            if (control < 4) digits[control] = (digits[control] + 1) % 10;
            else
            {
                if (Code != solution)
                {
                    deniedUntil = Time.time + 2f;
                    GameEvents.RaiseAudioCue(new("device.lock.denied", transform.position, .46f));
                    return;
                }
                unlocked = true;
            }
            Refresh();
            FindAnyObjectByType<SaveSystem>()?.WritePhysicalState(SaveKey, Code + (unlocked ? "1" : "0"));
            GameEvents.RaiseAudioCue(new(unlocked ? "device.lock.open" : "device.lock.wheel", transform.position, .45f));
        }

        public DanielCue Pose(int control) => control < 4 ? DanielCue.PadlockTurn : DanielCue.Reach;
    }
}
