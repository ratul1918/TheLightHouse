using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    internal sealed class PlayerControlLocks
    {
        private readonly Dictionary<Behaviour, Claim> claims = new();
        private readonly List<Behaviour> expired = new();

        public bool MovementLocked { get; private set; }
        public bool LookLocked { get; private set; }

        public void ClaimControls(Behaviour owner, bool look, float timeout)
        {
            if (!owner) return;
            claims[owner] = new Claim(look, timeout > 0f ? Time.time + timeout : float.PositiveInfinity);
            Refresh();
        }

        public void Release(Behaviour owner)
        {
            if (owner) claims.Remove(owner);
            Refresh();
        }

        public void Refresh(bool resetTransient = false)
        {
            MovementLocked = LookLocked = false;
            foreach (var pair in claims)
            {
                if (!pair.Key || !pair.Key.isActiveAndEnabled || pair.Value.ExpiresAt <= Time.time ||
                    (resetTransient && !float.IsPositiveInfinity(pair.Value.ExpiresAt)))
                {
                    expired.Add(pair.Key);
                    continue;
                }

                MovementLocked = true;
                LookLocked |= pair.Value.Look;
            }
            foreach (var owner in expired) claims.Remove(owner);
            expired.Clear();
        }

        internal bool AllowsInventoryAction(JournalUI journal)
        {
            Refresh();
            if (!claims.ContainsKey(journal)) return false;
            foreach (var owner in claims.Keys)
                if (owner != journal && owner is not PauseMenu) return false;
            return true;
        }

        internal bool AllowsOnly(Behaviour owner) => claims.Count == 0 || (claims.Count == 1 && claims.ContainsKey(owner));

        public void Clear()
        {
            claims.Clear();
            MovementLocked = LookLocked = false;
        }

        private readonly struct Claim
        {
            public readonly bool Look;
            public readonly float ExpiresAt;
            public Claim(bool look, float expiresAt) { Look = look; ExpiresAt = expiresAt; }
        }
    }
}
