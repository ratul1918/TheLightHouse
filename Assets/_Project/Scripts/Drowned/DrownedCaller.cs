using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    /// <summary>The one that comes when a false voice is answered. It walks the house like a man, takes hold of him twice if it can, and goes back.</summary>
    public sealed class DrownedCaller : MonoBehaviour
    {
        const float Reach = 1.7f;
        DrownedFigure figure;
        Transform target;
        Camera eye;
        float pace;
        Vector3 origin;
        float until, nextPath, nextVoice, unseen, reelsUntil;
        int holds;
        float side;
        const int Tries = 2;
        bool walking, leaving;
        internal DrownedFigure Figure => figure;
        internal bool Leaving => leaving;
        /// <summary>Somebody has stepped in front of it. It pushes toward the mark and no farther.</summary>
        internal bool Held { get; set; }
        internal Vector3 Mark { get; set; }
        internal bool Walk(float speed, bool reach) => figure.TraceCover(speed, reach);

        internal static DrownedCaller Raise(DrownedFigure source, Transform target, Camera eye, Vector2 range, float pace, float seconds)
        {
            if (!Doorstep(target.position, eye, range, out var from, out float side)) return null;
            var holder = new GameObject("Drowned who was answered");
            holder.SetActive(false);
            var copy = Instantiate(source, holder.transform);
            copy.name = "Answered";
            copy.Summoned = true;
            copy.gameObject.SetActive(true);
            var facing = Vector3.ProjectOnPlane(target.position - from, Vector3.up);
            copy.transform.SetPositionAndRotation(from, facing.sqrMagnitude > .01f ? Quaternion.LookRotation(facing) : Quaternion.identity);
            holder.SetActive(true);
            if (!copy.Presentation) { Destroy(holder); return null; }
            copy.SetPresentationAllowed(true);
            copy.SetFullDetail(true);
            var self = holder.AddComponent<DrownedCaller>();
            self.figure = copy;
            self.target = target;
            self.eye = eye;
            self.pace = pace;
            self.origin = from;
            self.side = side;
            self.until = Time.time + seconds;
            GameEvents.RaiseAudioCue(new("drowned.moan" + copy.Presentation.Voice, from + Vector3.up * 1.4f, 1));
            return self;
        }

        // The sides the last few came from, in degrees round him. The next one takes another.
        static readonly System.Collections.Generic.List<float> sides = new();
        const int Remembered = 4;
        const float closeIn = 4.2f, spread = 2.4f;

        /// <summary>Somewhere he can be reached from on foot, out of his sight, and not where the last ones came from.</summary>
        static bool Doorstep(Vector3 feet, Camera eye, Vector2 range, out Vector3 best, out float side)
        {
            best = default;
            side = 0;
            if (!NavMesh.SamplePosition(feet, out var here, 1.6f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            float behind = Side(-eye.transform.forward), score = float.NegativeInfinity;
            foreach (float drop in new[] { 0f, -2.2f, -4.4f, 2.2f })
                for (int turn = 0; turn < 12; turn++)
                    foreach (float ring in new[] { 4f, 7.5f, 11f, 15f })
                    {
                        if (ring > range.y) continue;
                        var at = feet + Quaternion.Euler(0, turn * 30, 0) * Vector3.forward * ring + Vector3.up * drop;
                        if (!NavMesh.SamplePosition(at, out var spot, 1.4f, NavMesh.AllAreas) || spot.position.y < -.3f || Visible(spot.position, eye) ||
                            !NavMesh.CalculatePath(spot.position, here.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                        float length = 0;
                        var corners = path.corners;
                        for (int i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
                        if (length < range.x || length > range.y) continue;
                        float from = Side(Near(corners) - here.position), apart = 180;
                        // The newest counts in full, older ones less, so a place with two ways in uses both in turn.
                        for (int i = 0; i < sides.Count; i++)
                            apart = Mathf.Min(apart, Mathf.Abs(Mathf.DeltaAngle(sides[i], from)) + 30 * (sides.Count - 1 - i));
                        float worth = Mathf.Min(apart, 120) - length * 1.5f + Random.value * 30
                            + (Mathf.Abs(Mathf.DeltaAngle(behind, from)) < 50 ? 20 : 0);
                        if (worth <= score) continue;
                        score = worth;
                        best = spot.position;
                        side = from;
                    }
            if (float.IsNegativeInfinity(score)) return false;
            sides.Add(side);
            if (sides.Count > Remembered) sides.RemoveAt(0);
            return true;
        }

        static float Side(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        // Where the walk comes within four metres of him, which is the side he will see it on.
        static Vector3 Near(Vector3[] corners)
        {
            float left = 4;
            for (int i = corners.Length - 1; i > 0; i--)
            {
                float leg = Vector3.Distance(corners[i], corners[i - 1]);
                if (leg >= left) return Vector3.Lerp(corners[i], corners[i - 1], left / leg);
                left -= leg;
            }
            return corners[0];
        }

        // Each keeps to its own side until it is close, so two never come in file.
        Vector3 Flank(float away)
        {
            var aim = target.position + Quaternion.Euler(0, side, 0) * Vector3.forward * Mathf.Min(spread, away - closeIn + .6f);
            return NavMesh.SamplePosition(aim, out var spot, .8f, NavMesh.AllAreas) &&
                !NavMesh.Raycast(spot.position, target.position, out _, NavMesh.AllAreas) ? spot.position : target.position;
        }

        static bool Visible(Vector3 feet, Camera eye)
        {
            var chest = feet + Vector3.up * 1.3f;
            var way = chest - eye.transform.position;
            return Vector3.Angle(eye.transform.forward, way) < 58 && !Physics.Linecast(eye.transform.position, chest,
                CollisionLayers.PlayerClearanceMask & ~LayerMask.GetMask("Drowned", "Player"), QueryTriggerInteraction.Ignore);
        }

        Door door;
        float doorAt;
        // It uses doors the way a man does, badly. A barred one holds it.
        bool Barred(Vector3 goal)
        {
            var way = Vector3.ProjectOnPlane(figure.Presentation.transform.forward, Vector3.up);
            if (!walking || !Physics.Raycast(figure.transform.position + Vector3.up, way, out var hit, .95f, CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore) ||
                hit.collider.GetComponentInParent<Door>() is not { IsOpen: false } shut) { door = null; return false; }
            if (door != shut) { door = shut; doorAt = Time.time + 1.1f; }
            if (Time.time < doorAt) return true;
            doorAt = Time.time + 1.6f;
            if (shut.IsLocked || !shut.TryOpen(figure.transform.position)) GameEvents.RaiseAudioCue(new("drowned.pound", hit.point, .8f));
            return true;
        }

        internal void Leave() { leaving = true; nextPath = 0; }

        void HoldOff()
        {
            if (Time.time >= nextPath)
            {
                nextPath = Time.time + .35f;
                walking = figure.StartCover(Mark) || walking;
            }
            if (walking) figure.TraceCover(pace, true);
        }

        void Update()
        {
            if (Time.deltaTime <= 0) return;
            if (!figure || !target) { Destroy(gameObject); return; }
            unseen = Visible(figure.transform.position, eye) ? 0 : unseen + Time.deltaTime;
            if (Held) { HoldOff(); return; }
            if (figure.Grasping) { walking = false; return; }
            // Missing him is no reason to stop. Being thrown off only holds it up.
            if (figure.Holds > holds) { holds = figure.Holds; reelsUntil = Time.time + 2; }
            if (Time.time < reelsUntil) return;
            if (holds >= Tries && !leaving) Leave();
            if (Time.time > until && !leaving) Leave();
            float away = Vector3.ProjectOnPlane(target.position - figure.transform.position, Vector3.up).magnitude;
            bool level = Mathf.Abs(target.position.y - figure.transform.position.y) < .55f;
            if (!leaving && away < Reach && level && !Physics.Linecast(figure.transform.position + Vector3.up * 1.25f, eye.transform.position - Vector3.up * .2f,
                CollisionLayers.PlayerClearanceMask & ~LayerMask.GetMask("Drowned", "Player", "Enemy", "Stalker"), QueryTriggerInteraction.Ignore))
            {
                // Hands are the business of DrownedGrasp. This only brings it close enough.
                if (walking) { figure.EndCover(); walking = false; }
                return;
            }
            if (Time.time >= nextPath)
            {
                nextPath = Time.time + (leaving ? 2 : .5f);
                walking = !leaving && away > closeIn && figure.StartCover(Flank(away)) || figure.StartCover(leaving ? origin : target.position) || walking;
            }
            if (Barred(leaving ? origin : target.position)) { figure.TraceCover(0, true); return; }
            bool arrived = walking && figure.TraceCover(pace, !leaving && away < 3.2f);
            if (Time.time > nextVoice && !leaving)
            {
                nextVoice = Time.time + Random.Range(3.5f, 6);
                GameEvents.RaiseAudioCue(new("drowned.moan" + figure.Presentation.Voice, figure.Presentation.FacePoint, .9f));
            }
            if (leaving && (arrived || unseen > 2.5f || !walking)) Destroy(gameObject);
        }
    }
}
