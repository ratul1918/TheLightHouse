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
        MiniGameScreen popup;
        DeviceShowcaseStation station;
        RectTransform library;
        GameObject captions;
        int selection;
        bool closing;
        readonly DeviceShowcaseStation[] stations = new DeviceShowcaseStation[MiniGameDefinition.All.Length];
        readonly Texture2D[] previews = new Texture2D[MiniGameDefinition.All.Length];

        System.Collections.IEnumerator PrepareLibrary()
        {

            for (int i = 0; i < stations.Length; i++)
            {
                var kind = MiniGameDefinition.All[i].Device;
                var prefab = Resources.LoadAsync<DeviceShowcaseStation>($"DeviceShowcase/Stations/{kind}");
                yield return prefab;
                stations[i] = prefab.asset as DeviceShowcaseStation;
                var image = Resources.LoadAsync<Texture2D>($"DeviceShowcase/Previews/{kind}");
                yield return image;
                previews[i] = image.asset as Texture2D;
            }
        }

        internal Texture2D CurrentPreview => previews[selection];

        internal static void InstallEntry(MainMenu menu, Text saveStatus)
        {
            Voice.VoiceDatabase.Preload();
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

        internal static bool Race(MainMenu menu,string gameId)
        {
            int index=System.Array.FindIndex(MiniGameDefinition.All,g=>g.Id==gameId);
            if(host || index<0)return false;
            Open(menu);
            if(!host)return false;
            host.ranked=true;
            host.StartDevice(index);
            if(host.popup)return true;
            host.ReturnToMenu();
            return false;
        }

        bool ranked;
        internal bool Ranked=>ranked;
        static void Open(MainMenu menu)
        {
            if (host || SceneManager.GetActiveScene().name != "MainMenu") return;
            host = new GameObject("Mini-game showcase").AddComponent<DeviceShowcase>();
            host.menu = menu;
            host.menuCanvas = menu.GetComponent<Canvas>();
            if (host.menuCanvas) host.menuCanvas.enabled = false;
            host.view = Camera.main ? Camera.main : FindAnyObjectByType<Camera>();
            host.BuildLibrary();
            host.StartCoroutine(host.PrepareLibrary());
        }

        Text raceStatus;
        float nextRefresh;
        void Update()
        {
            if (ranked && raceStatus && Time.unscaledTime>=nextRefresh)
            {
                nextRefresh=Time.unscaledTime+.5f;
                var client=CoastClient.Current;
                var r=client?.State;
                if(r?.entries!=null)
                {
                    var line=new System.Text.StringBuilder(client.ServerNow-r.start<1600?"GO  ":""); int position=0;
                    line.Append(System.Math.Max(0,(r.end-client.ServerNow)/1000)).Append("s");
                    foreach(var entry in r.entries)
                        if(++position<=3 || entry.name==client.User)line.Append("   #").Append(position).Append(" ").Append(entry.name).Append(entry.online?" ":" (offline) ").Append(entry.outcome=="waiting"?entry.progress+(r.Timed?"%":" pts"):entry.outcome);
                    raceStatus.text=client.Error??line.ToString();
                }
            }
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
            if (stage.IsValid() && popup && !popup.ReadyForNavigation) BackToLibrary();
            else if (stage.IsValid()) popup?.TogglePause();
            else ReturnToMenu();
        }

        void BuildLibrary()
        {
            library = DeviceSkin.Canvas(transform, "Showcase selection", 85);
            Plate(Rect(library, "Selection scrim", Vector2.zero, Vector2.one), new Color(0,0,0,.66f), true);
            var body = Panel(Rect(library, "Showcase board", new(.5f,.5f), new(.5f,.5f), new(-599,-324), new(599,324)));
            Label(Rect(body, "Showcase heading", new(.027f,.829f), new(.8f,.976f)), "Mini-game Showcase", 33, Bone, title:true);
            Label(Rect(body, "Save policy", new(.028f,.785f), new(.75f,.836f)),
                "Practice any device. Your campaign supplies and saves stay unchanged.", 17, Brass);
            Action(Rect(body, "Showcase Back", new(.825f,.893f), new(.97f,.957f)), "Main Menu", ReturnToMenu);
            var cards = Rect(body, "Playable challenges", new(.026f,.037f), new(.974f,.763f));
            Button first = null;
            var games = MiniGameDefinition.All;
            for (int i = 0; i < games.Length; i++)
            {
                int selected = i;
                var game = games[i];
                int column = i % 4, row = i / 4;
                float shift = row == 0 ? 0 : .125f;
                var card = Rect(cards, game.Title, new(column/4f+shift,(1-row)/2f),
                    new((column+1)/4f+shift,(2-row)/2f), new(5,5), new(-5,-5));
                Plate(card, Slate);
                Plate(Rect(card,"Inlay",new(0,.42f),new(1,.42f),default,new(0,2)),Brass);
                var preview = Rect(card, "Gameplay preview", new(.022f,.43f), new(.978f,.98f)).gameObject.AddComponent<ArcadeBoard>();
                preview.Game = game.Create();
                preview.raycastTarget = false;
                Label(Rect(card, "Challenge", new(.047f,.292f), new(.957f,.433f)), game.Title, game.Device == DeviceKind.Padlock ? 15 : 19, Bone, title:true);
                Label(Rect(card, "Challenge description", new(.047f,.184f), new(.957f,.292f)), game.Summary, 13, Bone);
                Label(Rect(card, "Genre and difficulty", new(.047f,.03f), new(.73f,.174f)),
                    $"{i+1:00}   /   {game.Difficulty.ToUpperInvariant()}", 13, Brass);
                var play = Action(Rect(card, "Play " + game.Title, new(.73f,.035f), new(.96f,.174f)),
                    "Play", () => StartDevice(selected), 15);
                if (!first) first = play;
            }
            if (first && EventSystem.current) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        void StartDevice(int index)
        {
            if (closing) return;
            var game = MiniGameDefinition.All[index];
            var prefab = stations[index] ? stations[index] : Resources.Load<DeviceShowcaseStation>($"DeviceShowcase/Stations/{game.Device}");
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
            popup = MiniGameScreen.OpenDemo(new(game.Device, station.device), this);
        }

        void AddCaptions()
        {
            if (SubtitleUI.Instance) return;
            var canvas = DeviceSkin.Canvas(transform, "Showcase captions", 90);
            captions = canvas.gameObject;
            var area = Rect(canvas, "Recording caption", new(.18f,.205f), new(.82f,.28f));
            var background = Plate(area, Midnight, rounded:true);
            var text = Label(Rect(area, "Caption", Vector2.zero, Vector2.one, new(12,6), new(-12,-6)), "", 22, Bone);
            canvas.gameObject.SetActive(false);
            canvas.gameObject.AddComponent<SubtitleUI>().Bind(text, background);
            canvas.gameObject.SetActive(true);
        }

        internal void AttachArcadeNavigation(MiniGameScreen screen, RectTransform area)
        {
            if(ranked)
            {
                raceStatus=Label(Rect(area,"Race progress",new(.24f,0),new(1,1)),"",15,Bone);
                raceStatus.supportRichText=false;
                raceStatus.resizeTextForBestFit=true;raceStatus.resizeTextMinSize=11;raceStatus.resizeTextMaxSize=15;
                Action(Rect(area,"Race exit",new(0,0),new(.22f,1)),"Leave challenge",ReturnToMenu,16);
                return;
            }
            Action(Rect(area,"Previous mini-game",new(0,0),new(.10f,1)),"Previous",() => Navigate(-1),15);
            Action(Rect(area,"Next mini-game",new(.108f,0),new(.183f,1)),"Next",() => Navigate(1),15);
            Action(Rect(area,"Pause mini-game",new(.191f,0),new(.29f,1)),"Pause / Play",screen.TogglePause,14);
            Action(Rect(area,"Restart mini-game",new(.298f,0),new(.393f,1)),"Restart",() => StartDevice(selection),15);
            Action(Rect(area,"How it works",new(.401f,0),new(.532f,1)),"How it works",screen.ToggleExplanation,15);
            Action(Rect(area,"Main Menu",new(.54f,0),new(.65f,1)),"Main Menu",ReturnToMenu,15);
        }

        void Navigate(int delta)
        {
            int count = MiniGameDefinition.All.Length;
            StartDevice((selection + delta + count) % count);
        }

        internal void BackToLibrary()
        {
            if(ranked){ReturnToMenu();return;}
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
                popup.Close();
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
