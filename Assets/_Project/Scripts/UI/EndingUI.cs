using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

namespace TheLightHouse
{
    public sealed class EndingUI : MonoBehaviour
    {
        const string DefaultCredits = "Developed by Rafiur Rahman and teams";
        const string AudioCredits = "Oceanwavescrushing · Luftrum · CC BY 3.0\nWWS Foghorn · Torsten Nilsson / Work With Sounds · CC BY 4.0";
        const string TypeCredits = "Cinzel, Cormorant Garamond and Inter · SIL Open Font License 1.1";
        [SerializeField] CanvasGroup group;
        [SerializeField] Text title;
        [SerializeField] Text credits;
        [SerializeField, TextArea] string creditsText;
        [SerializeField] float fadeDuration=3f;
        [SerializeField] Color creditsShade=new Color32(4,10,16,182);
        [SerializeField,Range(18,32)] int creditSize=27;
        [SerializeField,Range(38,64)] int titleSize=54;
        Button mainMenu;
        Text finalWatch;

        void Awake()
        {
            if (!group) return;
            group.alpha = 0f;
            var shade=group.GetComponent<Image>() ?? group.gameObject.AddComponent<Image>();
            // The letters are finer now, so the picture behind them sits back further.
            shade.color=new Color(creditsShade.r*.6f,creditsShade.g*.6f,creditsShade.b*.6f,Mathf.Max(creditsShade.a,.76f));
            shade.raycastTarget=false;
            foreach(var line in new[]{title,credits})
            {
                if(!line)continue;
                line.color=Color.white;
                var shadow=line.GetComponent<Shadow>() ?? line.gameObject.AddComponent<Shadow>();
                shadow.effectColor=Color.black;
                shadow.effectDistance=new Vector2(1,-2);
            }
            group.interactable = false;
            group.blocksRaycasts = false;
            var node = new GameObject("Return to Main Menu", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)node.transform;
            rect.SetParent(group.transform, false);
            rect.anchorMin = new Vector2(.37f,.12f);
            rect.anchorMax = new Vector2(.63f,.18f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            node.GetComponent<Image>().color = new Color32(0x26,0x34,0x3D,0xFF);
            mainMenu = node.GetComponent<Button>();
            mainMenu.targetGraphic = node.GetComponent<Image>();
            var text = new GameObject("Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(node.transform, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.font = ChartTypefaces.Serif;
            text.color = new Color32(0xD8,0xD4,0xC9,0xFF);
            text.fontSize = 26;
            text.alignment = TextAnchor.MiddleCenter;
            text.text = "Main Menu";
            text.raycastTarget = false;
            mainMenu.onClick.AddListener(() =>
            {
                mainMenu.interactable = false;
                Time.timeScale = 1f;
                SceneManager.LoadScene("MainMenu");
            });
            finalWatch = Instantiate(text, group.transform);
            finalWatch.name = "Final watch result";
            var depth = finalWatch.gameObject.AddComponent<Shadow>();
            depth.effectColor = Color.black;
            depth.effectDistance = new Vector2(1, -2);
            finalWatch.rectTransform.anchorMin = new Vector2(.08f, .195f);
            finalWatch.rectTransform.anchorMax = new Vector2(.92f, .275f);
            finalWatch.resizeTextForBestFit = true;
            finalWatch.resizeTextMinSize = 12;
            finalWatch.resizeTextMaxSize = text.fontSize;
            finalWatch.text = "";
            node.SetActive(false);
        }
        FirstPersonController player;
        void OnEnable()=>GameEvents.GameStateChanged+=State;
        void OnDisable()
        {
            GameEvents.GameStateChanged -= State;
            if (player) player.UnlockControls(this);
        }
        void State(GameStateChangedEvent e)
        {
            if (e.Current != GameState.Ending) return;
            if (gameObject.scene.name == "Act5") DeadReckoning.SawDawn();
            player = FindAnyObjectByType<FirstPersonController>();
            if (player) player.LockControls(this, lockLook: true);
            if (group) group.blocksRaycasts = true;
            StartCoroutine(Fade());
        }
        [Header("The cards before the last one")]
        [SerializeField, Min(1)] float nameSeconds = 5.5f;
        [SerializeField, Min(1)] float thanksSeconds = 7.5f;
        [SerializeField, Range(28, 90)] int nameSize = 62;
        [SerializeField, Range(20, 48)] int thanksSize = 34;

        Text Line(string id, Vector2 low, Vector2 high, int size, Font font, Color color)
        {
            var line = new GameObject(id, typeof(RectTransform), typeof(Text), typeof(Shadow)).GetComponent<Text>();
            line.transform.SetParent(group.transform, false);
            line.rectTransform.anchorMin = low;
            line.rectTransform.anchorMax = high;
            line.rectTransform.offsetMin = line.rectTransform.offsetMax = Vector2.zero;
            line.text = Words(id);
            line.font = font;
            line.fontSize = size;
            line.color = color;
            line.alignment = TextAnchor.MiddleCenter;
            line.horizontalOverflow = HorizontalWrapMode.Wrap;
            line.verticalOverflow = VerticalWrapMode.Overflow;
            line.lineSpacing = 1.15f;
            line.raycastTarget = false;
            line.canvasRenderer.SetAlpha(0);
            var shadow = line.GetComponent<Shadow>();
            shadow.effectColor = Color.black;
            shadow.effectDistance = new(1, -2);
            return line;
        }

        // Each card comes up, can be read twice, and goes. Holding Space goes straight to the last one.
        IEnumerator Card(CinematicView eyes, float seconds, params Text[] lines)
        {
            foreach (var line in lines) line.CrossFadeAlpha(1, 1.1f, true);
            for (float t = 0; t < seconds && !(eyes && eyes.Skipped); t += Time.unscaledDeltaTime) yield return null;
            bool hurried = eyes && eyes.Skipped;
            foreach (var line in lines) line.CrossFadeAlpha(0, hurried ? .15f : .9f, true);
            for (float t = 0; t < (hurried ? .15f : 1.1f); t += Time.unscaledDeltaTime) yield return null;
            foreach (var line in lines) Destroy(line.gameObject);
        }

        static string Words(string id) => id switch
        {
            "Developed by" => "Developed by",
            "The developers" => "Rafiur Rahman and teams",
            "Sound thanks" => "Sounds",
            "Sounds" => AudioCredits,
            "Type thanks" => "Typefaces",
            _ => TypeCredits
        };

        static void Show(Graphic part, bool on, float seconds)
        {
            if (!part) return;
            if (!on) part.canvasRenderer.SetAlpha(0);
            else part.CrossFadeAlpha(1, seconds, true);
        }

        IEnumerator Fade()
        {
            if (title)
            {
                title.fontSize=titleSize;
                title.alignment=TextAnchor.MiddleCenter;
                title.text = "The LightHouse";
                title.font = ChartTypefaces.Display;
                title.color = new Color32(255, 227, 170, 255);
            }
            if (credits)
            {
                credits.font=ChartTypefaces.Serif;
                credits.alignment=TextAnchor.MiddleCenter;
                credits.lineSpacing=1.08f;
                credits.resizeTextForBestFit=false;
                credits.fontSize=Mathf.Max(creditSize, 32);
                credits.verticalOverflow=VerticalWrapMode.Overflow;
                credits.rectTransform.anchorMin=new Vector2(.06f,.31f);
                credits.rectTransform.anchorMax=new Vector2(.94f,.54f);
                credits.text = "<size=44>" + (string.IsNullOrWhiteSpace(creditsText) ? DefaultCredits : creditsText) + "</size>\n\n<size=21>" +
                    AudioCredits + "\n" + TypeCredits + "</size>";
            }
            Show(title, false, 0);
            Show(credits, false, 0);
            var eyes = player ? player.GetComponent<CinematicView>() : null;
            if (eyes) eyes.Begin(this,false,false);
            float elapsed=0;
            while(elapsed<fadeDuration && (!eyes || !eyes.Skipped))
            {
                elapsed+=Time.unscaledDeltaTime;
                if(group) group.alpha=CinematicView.Ease(elapsed/fadeDuration);
                yield return null;
            }
            if (group && !(eyes && eyes.Skipped))
            {
                var gold = new Color32(255, 227, 170, 255);
                var pale = new Color32(224, 219, 206, 255);
                yield return Card(eyes, nameSeconds,
                    Line("Developed by", new(.1f, .56f), new(.9f, .64f), 34, ChartTypefaces.Serif, pale),
                    Line("The developers", new(.05f, .42f), new(.95f, .56f), nameSize, ChartTypefaces.Display, gold));
                yield return Card(eyes, thanksSeconds,
                    Line("Sound thanks", new(.1f, .68f), new(.9f, .76f), 38, ChartTypefaces.Display, gold),
                    Line("Sounds", new(.08f, .50f), new(.92f, .66f), thanksSize, ChartTypefaces.Serif, pale),
                    Line("Type thanks", new(.1f, .38f), new(.9f, .46f), 38, ChartTypefaces.Display, gold),
                    Line("Types", new(.08f, .24f), new(.92f, .37f), thanksSize, ChartTypefaces.Serif, pale));
            }
            Show(title, true, 1.2f);
            Show(credits, true, 1.2f);
            if(eyes) eyes.End(this);
            if (group)
            {
                group.alpha = 1f;
                group.interactable = true;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (mainMenu)
            {
                if (WatchLog.Current is {} log && log.Summary(5) is { Length: > 0 } summary)
                {
                    int named = Keepsake.Count;
                    finalWatch.text = summary.Split('\n')[0] + $"\n{named} of {Keepsake.All.Length} men named   ·   Dead Reckoning is open from New Game";
                }
                mainMenu.gameObject.SetActive(true);
                if (EventSystem.current) EventSystem.current.SetSelectedGameObject(mainMenu.gameObject);
            }
        }
    }
}
