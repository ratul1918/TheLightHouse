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
        const string AudioCredits = "\n\nOceanwavescrushing · Luftrum · CC BY 3.0\nWWS Foghorn · Torsten Nilsson / Work With Sounds · CC BY 4.0";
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
                credits.resizeTextForBestFit=true;
                credits.resizeTextMinSize=14;
                credits.resizeTextMaxSize=creditSize;
                credits.rectTransform.anchorMin=new Vector2(.06f,.27f);
                credits.rectTransform.anchorMax=new Vector2(.94f,.56f);
                credits.text = (string.IsNullOrWhiteSpace(creditsText) ? DefaultCredits : creditsText) +
                    AudioCredits + "\n\nCinzel, Cormorant Garamond and Inter · SIL Open Font License 1.1";
            }
            var eyes = player ? player.GetComponent<CinematicView>() : null;
            if (eyes) eyes.Begin(this,false,false);
            float elapsed=0;
            while(elapsed<fadeDuration && (!eyes || !eyes.Skipped))
            {
                elapsed+=Time.unscaledDeltaTime;
                if(group) group.alpha=CinematicView.Ease(elapsed/fadeDuration);
                yield return null;
            }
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
