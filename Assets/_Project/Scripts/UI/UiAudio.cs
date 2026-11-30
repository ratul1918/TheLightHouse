using UnityEngine;
using UnityEngine.EventSystems;

namespace TheLightHouse
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class UiAudio : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        [SerializeField] AudioClip click;
        [SerializeField] AudioClip hover;
        [SerializeField] AudioClip pageTurn;
        [SerializeField, Range(0f, 1f)] float gain = .2f;
        AudioSource source;
        void Awake(){source=GetComponent<AudioSource>();source.playOnAwake=false;SpatialAudio.Route(source,"UI","Screen");}
        public void OnPointerEnter(PointerEventData eventData){Play("ui.hover",hover);}
        public void OnPointerClick(PointerEventData eventData){Play("ui.click",click);}
        public void PlayPageTurn(){Play("ui.page",pageTurn);}
        void Play(string id, AudioClip fallback)
        {
            if (SpatialAudio.Instance && SpatialAudio.Instance.HasClip(id))
                GameEvents.RaiseAudioCue(new(id,Vector3.zero,gain));
            else if (fallback) source.PlayOneShot(fallback,gain);
        }
    }
}
