using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TheLightHouse
{
    public sealed class InteractionPrompt : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private TMP_Text styledLabel;
        [SerializeField] private Image keyIcon;
        [SerializeField] private string promptFormat = "{0}";
        CanvasGroup group;
        RectTransform progressPanel;
        RectTransform progressFill;
        Text progressCaption;
        TMP_Text keyText;
        RectTransform keyPlate;

        private void Awake()
        {
            group=GetComponent<CanvasGroup>()??gameObject.AddComponent<CanvasGroup>();
            if (styledLabel && transform is RectTransform panel)
            {
                panel.anchorMin = panel.anchorMax = new Vector2(.5f,.265f);
                panel.sizeDelta = new(680,82);
                panel.anchoredPosition = Vector2.zero;
                KeeperBanner.Mount(panel,KeeperBanner.Style.Prompt);
                keyPlate=DeviceSkin.Rect(panel,"Binding",new(0,.23f),new(0,.77f));
                DeviceSkin.Plate(keyPlate,KeeperBanner.Gold,true).raycastTarget=false;
                keyText = KeeperBanner.Caption(keyPlate,styledLabel,"Key",new(.05f,0),new(.95f,1));
                keyText.characterSpacing=0;
                keyText.fontSizeMax=22;
                keyText.fontSizeMin=11;
                keyText.color=DeviceSkin.Midnight;
                keyText.alignment=TextAlignmentOptions.Center;
                styledLabel.richText=true;
            }
            Hide();
        }

        public void SetKeyIcon(Sprite sprite)
        {
            if(keyIcon){keyIcon.sprite=sprite;keyIcon.enabled=sprite&&group&&group.alpha>0f;}
        }

        public void Show(string prompt, string binding, string category = null)
        {
            if (label == null)
            {
                if(styledLabel==null)return;
            }

            string format = promptFormat == "[E] {0}" ? "{0}" : promptFormat;
            string action = string.Format(format, prompt);
            string value = string.IsNullOrWhiteSpace(binding) ? action : $"[{binding}] {action}";
            if(label){label.text=value;label.enabled=styledLabel==null;}
            if (styledLabel)
            {
                bool bound = !string.IsNullOrWhiteSpace(binding);
                keyPlate.gameObject.SetActive(bound);
                float keyWidth = bound ? Mathf.Clamp(29 + binding.Length * 13,46,176) : 0;
                float actionWidth = Mathf.Clamp(styledLabel.GetPreferredValues(action,1000,90).x + 48,220,520);
                float width = keyWidth + actionWidth + 190;
                ((RectTransform)transform).sizeDelta = new(width, category == null ? 78 : 93);
                keyText.text = binding ?? "";
                keyPlate.offsetMin = new(85,0);
                keyPlate.offsetMax = new(85+keyWidth,0);
                KeeperBanner.Fit(styledLabel,new((bound ? 104+keyWidth : 75)/width,.06f),new(1-75/width,.94f),25,!bound);
                styledLabel.text = category == null ? action :
                    $"<size=68%><color=#E7BE75><cspace=2>{category.ToUpperInvariant()}</cspace></color></size>\n{action}";
                styledLabel.enabled = true;
            }
            if(keyIcon)keyIcon.enabled=keyIcon.sprite && string.IsNullOrWhiteSpace(binding) && category == null;
            group.alpha=1f;
            group.blocksRaycasts=false;
        }

        public void Hide()
        {
            if (label != null)
            {
                label.enabled = false;
            }
            if(styledLabel)styledLabel.enabled=false;
            if(keyIcon)keyIcon.enabled=false;
            if(progressPanel)progressPanel.gameObject.SetActive(false);
            if(group){group.alpha=0f;group.blocksRaycasts=false;}
        }

        internal void SetProgress(InteractionProgress? progress)
        {
            if (!progress.HasValue || !group || group.alpha == 0f)
            {
                if (progressPanel && progressPanel.gameObject.activeSelf) progressPanel.gameObject.SetActive(false);
                return;
            }
            if (!progressPanel) CreateProgress();
            if (!progressPanel.gameObject.activeSelf) progressPanel.gameObject.SetActive(true);
            progressFill.anchorMax = new Vector2(Mathf.Clamp01(progress.Value.Fraction), 1f);
            if (progressCaption.text != progress.Value.Caption) progressCaption.text = progress.Value.Caption;
        }

        void CreateProgress()
        {
            progressPanel = new GameObject("Task progress", typeof(RectTransform)).GetComponent<RectTransform>();
            progressPanel.SetParent(transform, false);
            progressPanel.anchorMin = progressPanel.anchorMax = new Vector2(.5f, 0f);
            progressPanel.pivot = new Vector2(.5f, 1f);
            progressPanel.sizeDelta = new Vector2(660f, 54f);
            progressPanel.anchoredPosition = new Vector2(0f, -7f);

            KeeperBanner.Mount(progressPanel,KeeperBanner.Style.Prompt);
            var track = new GameObject("Progress track", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            track.transform.SetParent(progressPanel, false);
            track.rectTransform.anchorMin = new Vector2(.16f, .77f);
            track.rectTransform.anchorMax = new Vector2(.84f, .89f);
            track.rectTransform.sizeDelta = Vector2.zero;
            track.rectTransform.anchoredPosition = Vector2.zero;
            track.color = new Color32(31, 25, 21, 250);
            track.raycastTarget = false;

            var fill = new GameObject("Progress fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fill.transform.SetParent(track.transform, false);
            fill.color = new Color32(224, 185, 114, 255);
            fill.raycastTarget = false;
            progressFill = fill.rectTransform;
            progressFill.anchorMin = Vector2.zero;
            progressFill.offsetMin = progressFill.offsetMax = Vector2.zero;

            progressCaption = new GameObject("Next step", typeof(RectTransform), typeof(Text), typeof(Outline)).GetComponent<Text>();
            progressCaption.transform.SetParent(progressPanel, false);
            progressCaption.rectTransform.anchorMin = Vector2.zero;
            progressCaption.rectTransform.anchorMax = new Vector2(1f, .75f);
            progressCaption.rectTransform.offsetMin = progressCaption.rectTransform.offsetMax = Vector2.zero;
            progressCaption.font = Resources.Load<Font>("Interface/Inter") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            progressCaption.resizeTextForBestFit = true;
            progressCaption.resizeTextMinSize = 14;
            progressCaption.resizeTextMaxSize = 21;
            progressCaption.fontSize = 23;
            progressCaption.alignment = TextAnchor.MiddleCenter;
            progressCaption.color = new Color32(249, 241, 225, 255);
            progressCaption.raycastTarget = false;
        }
    }
}
