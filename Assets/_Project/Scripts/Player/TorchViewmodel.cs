using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheLightHouse
{
    [DefaultExecutionOrder(150)]
    public sealed class TorchViewmodel : MonoBehaviour
    {
        [SerializeField] private Vector3 gripPosition = new Vector3(.22f, -.19f, .43f);
        [SerializeField] private Vector3 gripAngles = new Vector3(-8f, -12f, -12f);
        [SerializeField] private Vector3 pocketOffset = new Vector3(.08f, -.38f, -.12f);
        [SerializeField] private Vector3 pocketAngles = new Vector3(45f, 10f, -25f);
        [SerializeField] private float followSpeed = 14f;
        [SerializeField] private float swayScale = .025f;
        [SerializeField] private float swayLimit = 3f;
        [SerializeField] private float bobAmount = .0025f;
        [SerializeField] private float bobSpeed = 2f;
        [SerializeField] private float clearance = .65f;
        [SerializeField] private float probeRadius = .16f;
        [SerializeField, Range(0f, 1f)] private float concealAtObstruction = .6f;
        [SerializeField] private LayerMask obstructionMask = ~0;
        [SerializeField, Range(.6f, 1f)] float handleScale = .75f;
        [SerializeField, Range(-180f, 180f)] float lanyardRoll = 95f;
        [SerializeField] Vector3 lensSeat = new(.134f, -.103f, .44f);
        [SerializeField] Vector3 lensAngles = new(-2.2f, -3f, -89f);
        [SerializeField] Vector3 relaxedCarry = new(.022f,-.015f,0);
        private bool _posed;
        private Transform _view;
        private Transform _grip;
        private Quaternion _lastRotation;
        [SerializeField, Range(0,.35f)] float posedInertia = .15f;
        private Vector2 _sway;
        private float _obstruction;
        private float _phase;
        private Camera _worldCamera;
        private Camera _overlayCamera;
        internal Camera HandCamera => _overlayCamera;
        private int _worldMask;
        private readonly RaycastHit[] _wallHits = new RaycastHit[16];
        private DanielViewmodel _daniel;
        private Transform _casing, _mainGrip, _lens, _beam;
        private GameObject _fallbackHand;
        public float DrawAmount { get; set; }

        public void Initialize(Transform oldArm)
        {
            _view = GetComponentInParent<Camera>().transform;
            _lastRotation = _view.rotation;
            _daniel = _view.GetComponentInChildren<DanielViewmodel>();
            if (_daniel && !_daniel.IsReady) _daniel = null;
            var model = GetComponentInChildren<FlashlightController>(true);
            if (!model || !oldArm) return;
            var torch = model.transform;
            var skin = FindMaterial(oldArm, "Hand_R_Palm_Mesh");
            var wool = FindMaterial(oldArm, "Heavy_Mariner_Wool_Sleeve");
            var cuff = FindMaterial(oldArm, "Oilskin_Jacket_Cuff");
            _grip = new GameObject("RightHand_Torch_Grip").transform;
            _grip.SetParent(_view, false);
            torch.SetParent(_grip, false);
            torch.localPosition = Vector3.zero;
            torch.localRotation = Quaternion.identity;
            torch.localScale = Vector3.one;
            oldArm.gameObject.SetActive(false);
            var oldCasing = torch.Find("Flashlight_1940s_Ribbed_Mesh");
            if (oldCasing) oldCasing.gameObject.SetActive(false);
            if (!_daniel)
            {
                _fallbackHand = new GameObject("Torch fallback grip");
                _fallbackHand.transform.SetParent(_grip, false);
                TorchGripMesh.Build(_fallbackHand.transform, skin, wool, cuff);
            }

            _posed = _daniel && _daniel.PosedTorch;
            if (_posed)
            {
                _casing = Instantiate(_daniel.PosedTorch, _grip, false).transform;
                _lens = _casing.Find("Lens");
                _casing.gameObject.SetActive(false);
            }
            var source = _posed ? null : Resources.Load<GameObject>("TorchVisual/MaritimeTorch");
            if (source)
            {
                _casing = Instantiate(source, torch, false).transform;
                foreach (var part in _casing.GetComponentsInChildren<Transform>(true))
                {
                    if (part.name == "MainGrip") _mainGrip = part;
                    if (part.name == "Lens") _lens = part;
                }
                var finish = Resources.Load<Material>("TorchVisual/MaritimeTorchFinish");
                foreach (var renderer in _casing.GetComponentsInChildren<Renderer>())
                    if (finish) renderer.sharedMaterial = finish;
                if (_mainGrip && _lens)
                {
                    Vector3 barrel = _casing.InverseTransformDirection(_lens.position - _mainGrip.position);
                    Quaternion alignment = Quaternion.FromToRotation(barrel, Vector3.forward);
                    if (_daniel)
                    {
                        // The imported torch runs along local Y. Keep its length and lens anchor intact.
                        _casing.localScale = Vector3.Scale(_casing.localScale, new Vector3(handleScale, 1, handleScale));
                        alignment = Quaternion.AngleAxis(lanyardRoll, Vector3.forward) * alignment;
                        _daniel.AttachProp(_casing, _mainGrip, false, alignment);
                    }
                    else DanielViewmodel.AlignProp(_casing, _mainGrip, alignment);
                }
                _casing.gameObject.SetActive(false);
            }
            var socket = torch.Find("Flashlight_Lens_Socket");
            if (!socket)
            {
                var socketGo = new GameObject("Flashlight_Lens_Socket");
                socketGo.transform.SetParent(torch, false);
                socket = socketGo.transform;
            }
            _beam = socket;
            socket.SetParent(torch, false);
            socket.localPosition = new Vector3(0f, 0f, 0.075f);
            socket.localRotation = Quaternion.identity;

            var lights = torch.GetComponentsInChildren<Light>(true);
            var spot = System.Array.Find(lights, l => l.type == LightType.Spot);
            var fill = System.Array.Find(lights, l => l.type == LightType.Point);
            if (spot)
            {
                spot.transform.SetParent(socket, false);
                spot.transform.localPosition = Vector3.zero;
                spot.transform.localRotation = Quaternion.identity;
                spot.shadowNearPlane = 0.05f;
                spot.renderingLayerMask = 1;
            }
            if (fill)
            {
                fill.transform.SetParent(socket, false);
                fill.transform.localPosition = Vector3.zero;
                fill.transform.localRotation = Quaternion.identity;
                fill.intensity = 0f;
                fill.enabled = false;
            }

            int vmLayer = LayerMask.NameToLayer("Viewmodel");
            if (vmLayer < 0) vmLayer = 2;
            SetupOverlay(_view.GetComponent<Camera>(), vmLayer);
            ConfigureViewmodelHierarchy(_grip, vmLayer, _posed ? 3u : 2u);
            if (spot) spot.cullingMask &= ~(1 << vmLayer);
            if (fill) fill.cullingMask &= ~(1 << vmLayer);

            foreach (var aim in GetComponentsInChildren<FlashlightLensAim>(true))
                aim.enabled = false;
            foreach (var aim in torch.GetComponentsInParent<FlashlightLensAim>(true))
                aim.enabled = false;
            // Keep the compatibility controller under its owning state component.
            _grip.SetParent(transform, true);
        }

        private static void ConfigureViewmodelHierarchy(Transform root, int layer, uint renderingLayerMask)
        {
            if (!root) return;
            root.gameObject.layer = layer;
            foreach (var collider in root.GetComponents<Collider>()) collider.enabled = false;
            var rend = root.GetComponent<Renderer>();
            if (rend)
            {
                rend.renderingLayerMask = renderingLayerMask;
            }
            for (int i = 0; i < root.childCount; i++)
            {
                ConfigureViewmodelHierarchy(root.GetChild(i), layer, renderingLayerMask);
            }
        }

        private static Material FindMaterial(Transform root, string name)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                if (renderer.name == name) return renderer.sharedMaterial;
            return null;
        }

        private void SetupOverlay(Camera world, int layer)
        {
            if (!world || !world.TryGetComponent<UniversalAdditionalCameraData>(out var data) ||
                data.renderType != CameraRenderType.Base || data.cameraStack == null) return;
            var overlay = new GameObject("First Person Overlay", typeof(Camera), typeof(UniversalAdditionalCameraData));
            overlay.transform.SetParent(world.transform, false);
            _worldCamera = world;
            _overlayCamera = overlay.GetComponent<Camera>();
            _overlayCamera.CopyFrom(world);
            _overlayCamera.cullingMask = 1 << layer;
            _overlayCamera.nearClipPlane = world.nearClipPlane;
            _overlayCamera.farClipPlane = 5f;
            var overlayData = overlay.GetComponent<UniversalAdditionalCameraData>();
            overlayData.renderType = CameraRenderType.Overlay;
            overlayData.renderPostProcessing = false;
            overlayData.renderShadows = false;
            data.cameraStack.Add(_overlayCamera);
            _worldMask = world.cullingMask;
            world.cullingMask &= ~(1 << layer);
        }

        private void OnDestroy()
        {
            if (!_worldCamera || !_overlayCamera) return;
            _worldCamera.GetUniversalAdditionalCameraData().cameraStack?.Remove(_overlayCamera);
            _worldCamera.cullingMask = _worldMask;
            Destroy(_overlayCamera.gameObject);
        }

        private void Update()
        {
            if (!_grip || !_view) return;
            float dt = Time.deltaTime;
            var delta = Quaternion.Inverse(_lastRotation) * _view.rotation;
            _lastRotation = _view.rotation;
            var target = new Vector2(Mathf.DeltaAngle(0f, delta.eulerAngles.x),
                -Mathf.DeltaAngle(0f, delta.eulerAngles.y)) * (swayScale / Mathf.Max(dt, .001f));
            target = Vector2.ClampMagnitude(target, swayLimit);
            _sway = Vector2.Lerp(_sway, target, 1f - Mathf.Exp(-followSpeed * dt));
            float nearest = clearance;
            int mask = obstructionMask.value & CollisionLayers.PlayerClearanceMask;
            int count = Physics.SphereCastNonAlloc(_view.position, probeRadius, _view.forward,
                _wallHits, clearance, mask, QueryTriggerInteraction.Ignore);
            var hits = _wallHits;
            if (count == hits.Length)
            {
                hits = Physics.SphereCastAll(_view.position, probeRadius, _view.forward, clearance, mask,
                    QueryTriggerInteraction.Ignore);
                count = hits.Length;
            }
            for (int i = 0; i < count; i++)
                if (!hits[i].transform.IsChildOf(_view.root)) nearest = Mathf.Min(nearest, hits[i].distance);
            float blocked = 1f - Mathf.Clamp01(nearest / clearance);
            // Retract immediately on contact; recover gently when stepping away.
            _obstruction = blocked > _obstruction ? blocked : Mathf.Lerp(_obstruction, blocked, 1f - Mathf.Exp(-followSpeed * dt));
            float lowered = Mathf.Max(1f - DrawAmount, _obstruction);
            _phase += dt * bobSpeed;
            if (_posed) lowered = Mathf.Max(1f - DrawAmount, Mathf.SmoothStep(0, 1, _obstruction / Mathf.Max(.001f, concealAtObstruction)));
            var position = (_posed ? lensSeat + relaxedCarry + new Vector3(.029f,-.023f,.022f) : gripPosition) + pocketOffset * lowered;
            if (!_posed) position.y += Mathf.Sin(_phase) * bobAmount * (1f - lowered);
            if(_posed && !(CinematicView.Current && CinematicView.Current.Reduced))
            {
                float carry=(1-lowered)*DrawAmount;
                position+=new Vector3(-_sway.y*.0014f,Mathf.Sin(_phase*.79f)*.0019f,0)*carry;
            }
            _grip.position = _view.TransformPoint(position);
            _grip.rotation = _view.rotation * Quaternion.Euler((_posed ? lensAngles : gripAngles) + pocketAngles * lowered
                + new Vector3(_sway.x, _sway.y, 0f) * (_posed ? (CinematicView.Current && CinematicView.Current.Reduced ? 0f : posedInertia*.63f*(1-lowered)) : 1f));
            if (_daniel) _daniel.TorchPose(DrawAmount, _obstruction);
        }

        private void LateUpdate()
        {
            if (!_grip || !_view) return;
            if (_overlayCamera) _overlayCamera.fieldOfView = _worldCamera.fieldOfView;
            bool drawn = DrawAmount > .02f && _obstruction < concealAtObstruction;
            if (_fallbackHand) _fallbackHand.SetActive(drawn);
            if (_casing) _casing.gameObject.SetActive(drawn && (!_daniel || _daniel.TorchVisible));
            if (_posed && _lens && _beam)
            {
                if (_casing.gameObject.activeInHierarchy)
                {
                    // Reuse Daniel’s stride, breathing and reduced-motion settings without deforming the grip.
                    _casing.position = _grip.position + _view.TransformVector(_daniel.transform.localPosition);
                    _beam.SetPositionAndRotation(_lens.position, _lens.rotation);
                }
                else
                    _beam.SetPositionAndRotation(_view.position, _view.rotation);
            }
            else if (_lens && _mainGrip && _beam)
            {
                if (_obstruction < concealAtObstruction)
                    _beam.SetPositionAndRotation(_lens.position,
                        Quaternion.LookRotation(_lens.position - _mainGrip.position, _view.up));
                else
                    _beam.SetPositionAndRotation(_view.position, _view.rotation);
            }
        }

        private void OnDisable()
        {
            if (_daniel) _daniel.TorchPose(0f, 0f);
            if (_casing) _casing.gameObject.SetActive(false);
            if (_fallbackHand) _fallbackHand.SetActive(false);
        }
    }
}
