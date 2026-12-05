using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static TheLightHouse.DeviceSkin;

namespace TheLightHouse
{
    internal sealed class DeviceShowcase : MonoBehaviour
    {
        static DeviceShowcase host;
        static int sceneSequence;
        internal static bool Active => host && host.stage.IsValid();
        MainMenu menu;
        Canvas menuCanvas;
        Camera view;
        MenuCameraController menuCamera;
        Transform originalParent;
        Vector3 cameraPosition;
        Quaternion cameraRotation;
        CameraClearFlags clear;
        Color background;
        float fieldOfView;
        Scene stage;
        SaveSystem saves;
        bool savesWereEnabled;
        DevicePopup popup;
        DeviceShowcaseStation station;
        RectTransform library, explanation, result;
        Text explanationState;
        DevicePhase explainedPhase;
        GameObject captions;
        int selection;
        bool closing;

        internal static void InstallEntry(MainMenu menu, Text saveStatus)
        {
            var menuButton = menu.transform.Find("Left Horizontal Gradient Panel/NEW GAME");
            if (!menuButton) return;
            var clone = Instantiate(menuButton.gameObject, menuButton.parent);
            clone.name = "MINI-GAME SHOWCASE";
            var placement = clone.GetComponent<RectTransform>();
            if (menuButton.parent.Find("QUIT") is RectTransform quit)
            {
                placement.anchoredPosition = quit.anchoredPosition;
                quit.anchoredPosition += new Vector2(0,-52f);
                if (saveStatus) saveStatus.rectTransform.anchoredPosition += new Vector2(0,-52f);
            }
            else placement.anchoredPosition += new Vector2(0,-485f);
            clone.GetComponentInChildren<Text>().text = "MINI-GAME SHOWCASE";
            var button = clone.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => Open(menu));
        }

        static void Open(MainMenu menu)
        {
            if (host || SceneManager.GetActiveScene().name != "MainMenu") return;
            host = new GameObject("Mini-game showcase").AddComponent<DeviceShowcase>();
            host.menu = menu;
            host.menuCanvas = menu.GetComponent<Canvas>();
            if (host.menuCanvas) host.menuCanvas.enabled = false;
            host.view = Camera.main ? Camera.main : FindAnyObjectByType<Camera>();
            host.BuildLibrary();
        }

        void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (stage.IsValid()) BackToLibrary();
            else ReturnToMenu();
        }

        void BuildLibrary()
        {
            library = DeviceSkin.Canvas(transform, "Showcase selection", 85);
            Plate(Rect(library, "Selection scrim", Vector2.zero, Vector2.one), new Color(0,0,0,.66f), true);
            var body = Panel(Rect(library, "Showcase board", new(.5f,.5f), new(.5f,.5f), new(-599,-324), new(599,324)));
            Label(Rect(body, "Showcase context", new(.027f,.91f), new(.74f,.966f)), "THE LIGHTHOUSE  /  HARROW ROCK", 18, Brass);
            Label(Rect(body, "Showcase heading", new(.027f,.839f), new(.8f,.921f)), "Mini-game Showcase", 40, Bone, title:true);
            Label(Rect(body, "Save policy", new(.028f,.785f), new(.75f,.836f)),
                "Playable device demonstrations · disposable resources", 18, Bone);
            Action(Rect(body, "Showcase Back", new(.825f,.893f), new(.97f,.957f)), "Main Menu", ReturnToMenu);
            var cards = Rect(body, "Eight production devices", new(.026f,.037f), new(.974f,.763f));
            string[] difficulty = {"Moderate","Introductory","Moderate","Introductory","Advanced","Moderate","Introductory","Introductory"};
            string[] summaries = {
                "Replace the scorched cartridge.",
                "Pour from a finite supply.",
                "Read the tag and align the wheels.",
                "Attempt a restart after the flood.",
                "Keep the beacon charged.",
                "Find Marta's signal.",
                "Operate the actual tape transport.",
                "Seat and turn the room key."
            };
            Button first = null;
            for (int i=0;i<DeviceCatalog.Titles.Length;i++)
            {
                int selected = i;
                int column = i % 4;
                int row = i / 4;
                var card = Rect(cards, DeviceCatalog.Titles[i], new(column/4f,(1-row)/2f),
                    new((column+1)/4f,(2-row)/2f), new(5,5), new(-5,-5));
                Plate(card, Slate, rounded:true);
                var photo = Rect(card, "Production device", new(.022f,.48f), new(.978f,.971f)).gameObject.AddComponent<RawImage>();
                photo.texture = Preview((DeviceKind)i);
                photo.color = photo.texture ? Color.white : Midnight;
                photo.raycastTarget = false;
                Label(Rect(card, "Label", new(.046f,.336f), new(.956f,.473f)), DeviceCatalog.Titles[i], i == 7 ? 17 : 20, Bone, title:true);
                Label(Rect(card, "Summary", new(.046f,.219f), new(.956f,.346f)), summaries[i], 15, Bone);
                Label(Rect(card, "Difficulty", new(.046f,.044f), new(.5f,.208f)), difficulty[i], 14, Brass);
                var play = Action(Rect(card, "Demonstrate " + DeviceCatalog.Titles[i], new(.5f,.052f), new(.957f,.208f)),
                    "Demonstrate", () => StartDevice(selected), 16);
                if (!first) first = play;
            }
            if (first && EventSystem.current) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        void StartDevice(int index)
        {
            if (closing) return;
            var prefab = Resources.Load<DeviceShowcaseStation>($"DeviceShowcase/Stations/{(DeviceKind)index}");
            if (!prefab || !view) return;
            TearDownStation();
            selection = index;
            library.gameObject.SetActive(false);
            stage = SceneManager.CreateScene($"Lighthouse device demonstration {++sceneSequence}");
            saves = FindAnyObjectByType<SaveSystem>();
            savesWereEnabled = saves && saves.isActiveAndEnabled;
            if (savesWereEnabled) saves.enabled = false;

            cameraPosition = view.transform.position;
            cameraRotation = view.transform.rotation;
            originalParent = view.transform.parent;
            clear = view.clearFlags;
            background = view.backgroundColor;
            fieldOfView = view.fieldOfView;
            menuCamera = view.GetComponent<MenuCameraController>();
            if (menuCamera) menuCamera.enabled = false;

            station = Instantiate(prefab);
            SceneManager.MoveGameObjectToScene(station.gameObject, stage);
            station.transform.position = new(4000, 20, 4000);
            station.gameObject.SetActive(true);
            station.Initialize();
            Vector3 look = station.focus.position + station.viewpoint.right * (station.viewDistance * .26f);
            view.transform.SetPositionAndRotation(station.viewpoint.position,
                Quaternion.LookRotation(look - station.viewpoint.position));
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Midnight;
            view.fieldOfView = 40f;
            AddCaptions();
            popup = DevicePopup.OpenDemo(new((DeviceKind)selection, station.device), this, station.viewpoint, ShowResult);
        }

        void AddCaptions()
        {
            if (SubtitleUI.Instance) return;
            var canvas = DeviceSkin.Canvas(transform, "Showcase captions", 90);
            captions = canvas.gameObject;
            var area = Rect(canvas, "Recording caption", new(.035f,.08f), new(.54f,.16f));
            var background = Plate(area, Midnight, rounded:true);
            var text = Label(Rect(area, "Caption", Vector2.zero, Vector2.one, new(12,6), new(-12,-6)), "", 22, Bone);
            canvas.gameObject.SetActive(false);
            canvas.gameObject.AddComponent<SubtitleUI>().Bind(text, background);
            canvas.gameObject.SetActive(true);
        }

        internal void AttachNavigation(RectTransform canvas, RectTransform device)
        {
            var controls = Panel(Rect(canvas, "Demonstration actions", new(.028f,.74f), new(.028f,.74f), new(0,0), new(510,148)));
            Label(Rect(controls, "Demo navigation title", new(.04f,.66f), new(.96f,.95f)), "SHOWCASE  /  " + DeviceCatalog.Titles[selection], 18, Brass);
            Action(Rect(controls, "Showcase selection", new(.04f,.37f), new(.33f,.64f)), "Showcase", BackToLibrary, 16);
            Action(Rect(controls, "Restart demonstration", new(.35f,.37f), new(.64f,.64f)), "Restart", () => StartDevice(selection), 16);
            Action(Rect(controls, "Return to Main Menu", new(.66f,.37f), new(.96f,.64f)), "Main Menu", ReturnToMenu, 16);
            Action(Rect(controls, "Previous mini-game", new(.04f,.065f), new(.33f,.33f)), "Previous", () => Navigate(-1), 16);
            Action(Rect(controls, "Next mini-game", new(.35f,.065f), new(.64f,.33f)), "Next", () => Navigate(1), 16);
            Action(Rect(controls, "How it works", new(.66f,.065f), new(.96f,.33f)),
                "How it works", () => ToggleExplanation(canvas), 15);
        }

        void ToggleExplanation(RectTransform canvas)
        {
            if (explanation)
            {
                explanation.gameObject.SetActive(!explanation.gameObject.activeSelf);
                return;
            }
            explanation = Panel(Rect(canvas,"Technical explanation",new(.028f,.42f),new(.028f,.42f),new(0,0),new(510,195)));
            Label(Rect(explanation, "Technical heading", new(.045f,.75f), new(.958f,.97f)),
                "HOW IT WORKS", 25, Brass, title:true);
            Label(Rect(explanation, "Implementation explanation", new(.045f,.26f), new(.955f,.74f)),
                DeviceCatalog.Notes[selection], 19, Bone);
            explanationState = Label(Rect(explanation, "Current state", new(.045f,.05f), new(.955f,.24f)), "", 16, Brass);
            explainedPhase = DevicePhase.Inactive;
            if (popup) ExplainState(popup.Session.Phase);
        }

        internal void ExplainState(DevicePhase phase)
        {
            if (!explanationState || phase == explainedPhase) return;
            explainedPhase = phase;
            explanationState.text = $"Session state · {phase}   /   Local demonstration";
        }

        void ShowResult(DeviceSession session)
        {
            if (closing || !stage.IsValid()) return;
            if (session.Phase != DevicePhase.Success) { BackToLibrary(); return; }
            if (result) Destroy(result.gameObject);
            var canvas = popup.GetComponentInChildren<Canvas>();
            result = Panel(Rect(canvas.transform, "Showcase result", new(.028f,.18f), new(.028f,.18f),
                Vector2.zero, new(510,151)));
            Label(Rect(result, "Result status", new(.04f,.67f), new(.96f,.96f)), "COMPLETED", 27, Success, title:true);
            Label(Rect(result, "Run details", new(.04f,.38f), new(.96f,.65f)),
                $"{Time.unscaledTime-session.Started:0.0} s   ·   {session.Actions} actions   ·   {session.Incorrect} incorrect", 19, Bone);
            Action(Rect(result, "Replay demonstration", new(.04f,.055f), new(.51f,.34f)), "Play again", () => StartDevice(selection), 18);
            Action(Rect(result, "Advance demonstration", new(.53f,.055f), new(.96f,.34f)), "Next device", () => Navigate(1), 18);
        }

        void Navigate(int delta) => StartDevice((selection + delta + DeviceCatalog.Titles.Length) % DeviceCatalog.Titles.Length);

        void BackToLibrary()
        {
            TearDownStation();
            if (library) library.gameObject.SetActive(true);
            if (library && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(library.GetComponentInChildren<Button>()?.gameObject);
        }

        void ReturnToMenu()
        {
            TearDownStation();
            if (menuCanvas) menuCanvas.enabled = true;
            if (EventSystem.current && menu)
                EventSystem.current.SetSelectedGameObject(menu.GetComponentInChildren<Button>()?.gameObject);
            Destroy(gameObject);
        }

        void TearDownStation()
        {
            if (closing || !stage.IsValid()) return;
            closing = true;
            if (popup)
            {
                popup.Close(false, immediate:true);
                popup.gameObject.SetActive(false);
            }
            if (station)
            {
                station.gameObject.SetActive(false);
                Destroy(station.gameObject);
            }
            if (captions)
            {
                captions.SetActive(false);
                Destroy(captions);
            }
            if (view)
            {
                view.transform.SetParent(originalParent, true);
                view.transform.SetPositionAndRotation(cameraPosition, cameraRotation);
                view.clearFlags = clear;
                view.backgroundColor = background;
                view.fieldOfView = fieldOfView;
            }
            if (menuCamera) menuCamera.enabled = true;
            var finishedStage = stage;
            stage = default;
            SceneManager.UnloadSceneAsync(finishedStage);
            if (saves && savesWereEnabled) saves.enabled = true;
            popup = null;
            closing = false;
        }

        void OnDestroy()
        {
            TearDownStation();
            if (menuCanvas) menuCanvas.enabled = true;
            if (host == this) host = null;
        }
    }
}
