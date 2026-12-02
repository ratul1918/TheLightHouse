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

        private void Awake()
        {
            group=GetComponent<CanvasGroup>()??gameObject.AddComponent<CanvasGroup>();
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
                styledLabel.text = category == null ? value : $"<size=70%><color=#D8BC86>{category.ToUpperInvariant()}</color></size>\n{value}";
                styledLabel.enabled = true;
            }
            if(keyIcon)keyIcon.enabled=keyIcon.sprite && string.IsNullOrWhiteSpace(binding);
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
            if(group){group.alpha=0f;group.blocksRaycasts=false;}
        }
    }
}
