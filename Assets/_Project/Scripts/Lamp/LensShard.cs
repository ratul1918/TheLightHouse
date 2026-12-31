using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TheLightHouse
{
    /// <summary>
    /// A splinter of the lens, found in the storm. Held up, it shows the drowned that the eye passes over.
    /// It can throw the lamp's own light back once, and the lamp pays for it.
    /// </summary>
    public sealed class LensShard : MonoBehaviour
    {
        internal const string Key = "lens/shard", Taught = "lens/taught";
        internal static LensShard Current { get; private set; }
        internal static float Pace => Current && Current.raise > .3f ? Current.settings.walkSpeed : 1;

        internal static void Begin(GameObject host, int act)
        {
            var found = act >= 3 ? Resources.Load<LensSettings>("LensShard") : null;
            if (!found || !found.glass || DeviceShowcase.Active) return;
            var lens = host.AddComponent<LensShard>();
            lens.settings = found;
            lens.act = act;
        }

        LensSettings settings;
        int act;
        SaveSystem save;
        FirstPersonController player;
        PlayerHealthState health;
        DrownedManager shore;
        LampController lamp;
        Camera eye, second;
        RenderTexture picture;
        Material glass;
        Transform piece, hand;
        DanielHandPoses hands;
        Light burst;
        InputAction hold, flash;
        readonly List<Renderer> unseen = new();
        readonly List<Watcher> watchers = new();
        float raise, ready, flashedAt = float.NegativeInfinity;
        bool owned, hiddenDrawn = true;
        Text hint;
        CanvasGroup hintGroup;

        static readonly int Through = Shader.PropertyToID("_Through"), Centre = Shader.PropertyToID("_Centre"),
            FlashId = Shader.PropertyToID("_Flash"), Sight = Shader.PropertyToID("_Sight");

        internal bool Owned => owned;
        internal float Raised => raise;
        internal float CooldownLeft => Mathf.Max(0, ready - Time.time);
        internal int Watching => watchers.Count;

        sealed class Watcher
        {
            internal DrownedFigure figure;
            internal float watched, gone = -1;
            internal bool breathed;
        }

        void Start()
        {
            Current = this;
            save = FindAnyObjectByType<SaveSystem>();
            player = FindAnyObjectByType<FirstPersonController>();
            shore = FindAnyObjectByType<DrownedManager>();
            lamp = FindAnyObjectByType<LampController>();
            if (!player) { enabled = false; return; }
            health = player.GetComponent<PlayerHealthState>();
            eye = player.GetComponentInChildren<Camera>();
            var map = player.ChartInput?.actionMap;
            hold = map?.FindAction("LensShard");
            flash = map?.FindAction("LensFlash");
            hold?.Enable();
            flash?.Enable();
            owned = save && save.KnowsChartEntry(Key);
            if (!owned) LensPickup.Lay(transform, settings);
            RenderPipelineManager.beginCameraRendering += Before;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= Before;
            if (Current == this) Current = null;
            if (picture) { picture.Release(); Destroy(picture); }
            if (glass) Destroy(glass);
            if (second) Destroy(second.gameObject);
            if (piece) Destroy(piece.gameObject);
        }

        // They are drawn for the glass and for nothing else.
        void Before(ScriptableRenderContext context, Camera camera)
        {
            bool show = second && camera == second;
            if (show == hiddenDrawn && unseen.Count > 0) return;
            hiddenDrawn = show;
            for (int i = unseen.Count - 1; i >= 0; i--)
                if (unseen[i]) unseen[i].forceRenderingOff = !show;
                else unseen.RemoveAt(i);
        }

        internal void Take()
        {
            owned = true;
            if (save) save.DiscoverChartEntry(Key);
            GameEvents.RaiseAudioCue(new("item.photo", eye.transform.position, .5f));
            GameEvents.RequestDialogue(new DialogueLine("Daniel", "A piece of the great lens. It is colder than the room.") { duration = 3.6f });
            IslandChart.Report($"Lens shard   ·   Hold [{Name(hold, "V")}] and look through it", false);
        }

        static string Name(InputAction action, string fallback) =>
            action?.GetBindingDisplayString(0, InputBinding.DisplayStringOptions.DontIncludeInteractions) is { Length: > 0 } text ? text : fallback;

        bool Free => player.MovementEnabled && !player.InteractionBlocked && !health.IsCaught && !health.IsHidden && !health.Suspended &&
            !MiniGameScreen.IsOpen && !DevicePopup.IsOpen && !LogbookReaderUI.Reading && !(player.Escape && player.Escape.Active) &&
            !(DrownedGrasp.Current && DrownedGrasp.Current.Holding);

        void Update()
        {
            if (Time.timeScale <= 0 || !owned) return;
            bool up = hold != null && hold.IsPressed() && Free;
            raise = Mathf.MoveTowards(raise, up ? 1 : 0, Time.deltaTime / settings.raiseSeconds);
            if (up && !piece) Make();
            if (!piece) return;
            bool shown = raise > .001f;
            if (piece.gameObject.activeSelf != shown)
            {
                piece.gameObject.SetActive(shown);
                if (hand) hand.gameObject.SetActive(shown);
            }
            second.enabled = shown;
            hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, raise > .8f ? 1 : 0, Time.deltaTime * 4);
            float since = Time.time - flashedAt;
            burst.intensity = since < .5f ? 1500 * Mathf.Exp(-since * 11) : 0;
            burst.enabled = burst.intensity > .1f;
            if (!shown) return;
            Watch();
            hint.text = CooldownLeft > 0 ? $"The glass is clearing  ·  {Mathf.CeilToInt(CooldownLeft)}" :
                Starved ? $"The lamp has nothing to spare  ·  {lamp.Charge * 100:0}%" : $"[{Name(flash, "LMB")}] Flash";
            if (raise > .8f && flash != null && flash.WasPressedThisFrame()) Flash();
        }

        bool Drawing => lamp && lamp.ChargeMode;
        bool Starved => Drawing && lamp.Charge <= settings.chargeFloor + .005f;

        /// <summary>Everything drowned that the light reaches stands still for a while. What was hidden does not come back.</summary>
        internal bool Flash()
        {
            if (Time.time < ready) return false;
            if (Starved) { GameEvents.RaiseAudioCue(new("device.dial", eye.transform.position, .5f)); return false; }
            ready = Time.time + settings.cooldown;
            flashedAt = Time.time;
            if (Drawing) lamp.Spend(settings.chargeCost, settings.chargeFloor);
            GameEvents.RaiseAudioCue(new("device.ignite", eye.transform.position + eye.transform.forward, .9f));
            player.GetComponent<CameraEffects>()?.Hit(Vector3.back, .2f);
            if (shore)
            {
                foreach (var figure in shore.FinaleRoster) if (figure && figure.isActiveAndEnabled && Lit(figure)) figure.Stun(settings.stunSeconds);
                if (shore.Summoned && Lit(shore.Summoned)) shore.Summoned.Stun(settings.stunSeconds);
            }
            foreach (var other in watchers)
                if (other.figure && other.gone < 0 && Lit(other.figure))
                {
                    other.gone = Time.time + settings.stunSeconds;
                    other.figure.Stun(settings.stunSeconds);
                    GameEvents.RaiseAudioCue(new("drowned.click" + other.figure.Presentation.Voice, other.figure.Presentation.FacePoint, .7f));
                }
            return true;
        }

        bool Lit(DrownedFigure figure)
        {
            var chest = figure.transform.position + Vector3.up * 1.25f;
            var way = chest - eye.transform.position;
            if (way.magnitude > settings.flashReach || Vector3.Angle(eye.transform.forward, way) > settings.flashAngle) return false;
            foreach (var hit in Physics.RaycastAll(eye.transform.position, way.normalized, way.magnitude, CollisionLayers.PlayerClearanceMask & ~LayerMask.GetMask("Drowned", "Player"), QueryTriggerInteraction.Ignore))
                if (!hit.collider.CompareTag("Window") && !hit.transform.IsChildOf(figure.transform)) return false;
            return true;
        }

        void Watch()
        {
            for (int i = watchers.Count - 1; i >= 0; i--)
            {
                var other = watchers[i];
                if (!other.figure) { watchers.RemoveAt(i); continue; }
                if (other.gone > 0)
                {
                    if (Time.time > other.gone) { Destroy(other.figure.transform.parent.gameObject); watchers.RemoveAt(i); }
                    continue;
                }
                if (raise < .8f || !Lit(other.figure)) { other.watched = 0; continue; }
                other.watched += Time.deltaTime;
                // It has noticed that it is seen.
                if (other.watched > 1.1f)
                    other.figure.Presentation.MovePassage(eye.transform.position - other.figure.transform.position, Vector3.zero, 0, false, false);
                if (other.watched > 1.6f && !other.breathed)
                {
                    other.breathed = true;
                    GameEvents.RaiseAudioCue(new("drowned.moan" + other.figure.Presentation.Voice, other.figure.Presentation.FacePoint, .55f));
                }
            }
        }

        void LateUpdate()
        {
            if (!piece || !piece.gameObject.activeSelf) return;
            float ease = Mathf.SmoothStep(0, 1, raise);
            var view = eye.transform;
            float sway = Mathf.Sin(Time.time * 1.3f) * .0022f;
            var rest = Vector3.Lerp(new(-.34f, -.42f, .30f), new(-.03f, -.022f + sway, .325f), ease);
            piece.SetPositionAndRotation(view.TransformPoint(rest), view.rotation * Quaternion.Euler(Mathf.Lerp(50, 0, ease), Mathf.Lerp(-35, 0, ease), Mathf.Lerp(38, -7 + sway * 300, ease)));
            if (hand) hands.Offer(hand, view, piece.TransformPoint(LensGlass.Grip));
            var centre = eye.WorldToViewportPoint(piece.position);
            glass.SetVector(Centre, centre);
            glass.SetFloat(FlashId, Mathf.Exp(-(Time.time - flashedAt) * 5) * (Time.time - flashedAt < 2 ? 1 : 0));
            glass.SetFloat(Sight, 1);
            second.transform.SetPositionAndRotation(view.position, view.rotation);
            second.fieldOfView = eye.fieldOfView;
            second.nearClipPlane = eye.nearClipPlane;
        }

        void Make()
        {
            int wide = Mathf.Max(320, Mathf.RoundToInt(Screen.width * settings.pictureScale)), tall = Mathf.Max(180, Mathf.RoundToInt(Screen.height * settings.pictureScale));
            picture = new RenderTexture(wide, tall, 24, RenderTextureFormat.DefaultHDR) { name = "Through the shard" };
            second = new GameObject("Through the shard").AddComponent<Camera>();
            second.transform.SetParent(transform, false);
            second.CopyFrom(eye);
            second.targetTexture = picture;
            second.depth = eye.depth - 2;
            second.cullingMask &= ~LayerMask.GetMask("Viewmodel", "UI");
            var extra = second.GetUniversalAdditionalCameraData();
            var own = eye.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = false;
            extra.volumeLayerMask = own.volumeLayerMask;
            extra.renderShadows = true;
            extra.antialiasing = AntialiasingMode.None;

            glass = new Material(settings.glass);
            glass.SetTexture(Through, picture);
            piece = new GameObject("Lens shard", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            piece.gameObject.layer = LayerMask.NameToLayer("Viewmodel");
            piece.SetParent(eye.transform, false);
            piece.GetComponent<MeshFilter>().sharedMesh = LensGlass.Mesh;
            var r = piece.GetComponent<MeshRenderer>();
            r.sharedMaterial = glass;
            r.shadowCastingMode = ShadowCastingMode.Off;
            burst = new GameObject("Shard light").AddComponent<Light>();
            burst.transform.SetParent(eye.transform, false);
            burst.transform.localPosition = new(0, 0, .5f);
            burst.type = LightType.Spot;
            burst.spotAngle = settings.flashAngle * 2 + 20;
            burst.range = settings.flashReach + 6;
            burst.color = new(1, .92f, .76f);
            burst.shadows = LightShadows.None;
            burst.enabled = false;
            hands = player.GetComponentInChildren<DanielHandPoses>(true);
            if (hands)
            {
                hand = hands.Lend(eye.transform);
                // Held off to the side of the torch, so it takes less of the light.
                var dim = new MaterialPropertyBlock();
                foreach (var part in hand.GetComponentsInChildren<Renderer>(true))
                {
                    part.GetPropertyBlock(dim);
                    dim.SetColor("_BaseColor", settings.handShade);
                    part.SetPropertyBlock(dim);
                }
            }

            var canvas = DeviceSkin.Canvas(transform, "Lens shard hint", 34);
            foreach (var ray in canvas.GetComponents<GraphicRaycaster>()) ray.enabled = false;
            hintGroup = canvas.gameObject.AddComponent<CanvasGroup>();
            hintGroup.alpha = 0;
            hintGroup.blocksRaycasts = hintGroup.interactable = false;
            hint = DeviceSkin.Label(DeviceSkin.Rect(canvas, "Hint", new(.3f, .255f), new(.7f, .295f)), "", 20, DeviceSkin.Bone);
            hint.alignment = TextAnchor.MiddleCenter;
            People();
        }

        // Made the first time the glass is raised, so an act costs nothing until then.
        void People()
        {
            if (!shore || shore.FinaleRoster == null) return;
            var bodies = System.Array.FindAll(shore.FinaleRoster, f => f && f.Presentation);
            if (bodies.Length == 0) return;
            int next = act;
            foreach (var place in settings.watchers)
            {
                if (place.act != act || !NavMesh.SamplePosition(place.at, out var spot, 1.2f, NavMesh.AllAreas)) continue;
                var holder = new GameObject("Seen only through the glass");
                holder.transform.SetParent(transform, false);
                holder.SetActive(false);
                var copy = Instantiate(bodies[next++ * 3 % bodies.Length], holder.transform);
                copy.name = "Unseen";
                copy.Summoned = true;
                copy.gameObject.SetActive(true);
                var from = spot.position;
                copy.transform.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.ProjectOnPlane(player.transform.position - from, Vector3.up) + Vector3.forward * .01f));
                holder.SetActive(true);
                if (!copy.Presentation) { Destroy(holder); continue; }
                copy.SetPresentationAllowed(true);
                copy.SetFullDetail(true);
                copy.StandAside();
                foreach (var body in holder.GetComponentsInChildren<Collider>()) body.enabled = false;
                foreach (var r in holder.GetComponentsInChildren<Renderer>(true)) { r.forceRenderingOff = true; unseen.Add(r); }
                watchers.Add(new Watcher { figure = copy });
            }
            hiddenDrawn = false;
        }
    }

    /// <summary>The piece where it fell.</summary>
    internal sealed class LensPickup : MonoBehaviour, IWorldPickup
    {
        Light glint;
        bool taken;
        public string Prompt => "Take the lens shard";
        public bool RequiresHold => false;
        public bool CanReach => isActiveAndEnabled && !taken;
        public void StopInteract() { }
        public void Interact()
        {
            if (taken || !LensShard.Current) return;
            taken = true;
            LensShard.Current.Take();
            Destroy(gameObject);
        }

        void Update()
        {
            float beat = Mathf.Max(0, Mathf.Sin(Time.time * 1.1f));
            glint.intensity = .55f + 1.3f * beat * beat * beat;
        }

        internal static void Lay(Transform parent, LensSettings settings)
        {
            if (!Physics.Raycast(settings.lies, Vector3.down, out var rest, 2, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return;
            var go = new GameObject("Lens shard", typeof(MeshFilter), typeof(MeshRenderer), typeof(SphereCollider));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(rest.point + Vector3.up * .035f, Quaternion.Euler(82, 25, 0));
            go.GetComponent<MeshFilter>().sharedMesh = LensGlass.Mesh;
            var shine = new Material(settings.glass) { name = "Lens shard at rest" };
            shine.SetTexture("_Through", Texture2D.grayTexture);
            shine.SetColor("_Tint", new(.42f, .56f, .56f, 1));
            shine.SetFloat("_Sight", .5f);
            go.GetComponent<MeshRenderer>().sharedMaterial = shine;
            var reach = go.GetComponent<SphereCollider>();
            reach.radius = .2f;
            reach.isTrigger = true;
            var own = go.AddComponent<LensPickup>();
            own.glint = new GameObject("Glint").AddComponent<Light>();
            own.glint.transform.SetParent(go.transform, false);
            own.glint.transform.position = go.transform.position + Vector3.up * .22f;
            own.glint.type = LightType.Point;
            own.glint.range = 1.4f;
            own.glint.color = new(.80f, .96f, 1);
            own.glint.shadows = LightShadows.None;
        }
    }

    internal static class LensGlass
    {
        /// <summary>Where the finger and thumb close on it.</summary>
        internal static readonly Vector3 Grip = new(-.098f, -.058f, 0);
        static Mesh mesh;
        static readonly Vector2[] Rim =
        {
            new(-.118f, -.048f), new(-.127f, .022f), new(-.092f, .066f), new(-.021f, .083f), new(.064f, .071f), new(.139f, .034f), new(.118f, -.011f), new(.071f, -.060f), new(.018f, -.049f), new(-.043f, -.079f)
        };

        // A flat face, a ground bevel and a thin edge. Faces -Z, toward the eye.
        internal static Mesh Mesh
        {
            get
            {
                if (mesh) return mesh;
                var points = new List<Vector3>();
                var normals = new List<Vector3>();
                var faces = new List<int>();
                int n = Rim.Length;
                Vector3 In(int i, float scale, float z) { var p = Rim[i % n]; return new(p.x * scale, p.y * scale, z); }
                void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc)
                {
                    int k = points.Count;
                    points.AddRange(new[] { a, b, c });
                    normals.AddRange(new[] { na.normalized, nb.normalized, nc.normalized });
                    faces.AddRange(Vector3.Dot(Vector3.Cross(b - a, c - a), na + nb + nc) > 0 ? new[] { k, k + 1, k + 2 } : new[] { k, k + 2, k + 1 });
                }
                foreach (int side in new[] { -1, 1 })
                {
                    var face = new Vector3(0, 0, side);
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 a = In(i, .86f, side * .006f), b = In(i + 1, .86f, side * .006f), c = In(i + 1, 1, side * .0015f), d = In(i, 1, side * .0015f);
                        Tri(new(0, 0, side * .0062f), a, b, face, face, face);
                        var across = (Vector3)(Rim[i] + Rim[(i + 1) % n]).normalized;
                        var bevel = across * .62f + face * .78f;
                        Tri(a, b, c, bevel, bevel, bevel);
                        Tri(a, c, d, bevel, bevel, bevel);
                        if (side > 0)
                        {
                            Vector3 e = In(i, 1, -.0015f), f = In(i + 1, 1, -.0015f);
                            Tri(d, c, f, across, across, across);
                            Tri(d, f, e, across, across, across);
                        }
                    }
                }
                mesh = new Mesh { name = "Lens shard" };
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetTriangles(faces, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
