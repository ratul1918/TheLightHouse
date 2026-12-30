using UnityEngine;

namespace TheLightHouse
{
    /// <summary>Lets the nearest of the dead be heard before it is seen. Each body keeps its own voice. Crane never hears these.</summary>
    public sealed class DrownedVoice : MonoBehaviour
    {
        const float Range = 21;
        DrownedManager shore;
        DrownedFigure last;
        float next;

        void Awake()
        {
            shore = GetComponent<DrownedManager>();
            next = Time.time + 7;
        }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + .8f;
            var audio = SpatialAudio.Instance;
            if (!shore || !audio || !audio.Listener || !shore.Restless || CinematicView.Current && CinematicView.Current.Busy ||
                SubtitleUI.Instance && SubtitleUI.Instance.Performance) return;
            DrownedFigure nearest = null;
            float best = Range;
            foreach (var figure in shore.FinaleRoster)
            {
                if (!figure || !figure.CanSpeak) continue;
                float away = Vector3.Distance(figure.transform.position, audio.Listener.position) * (figure == last ? 1.6f : 1);
                if (away < best) { best = away; nearest = figure; }
            }
            if (!nearest) return;
            last = nearest;
            // Up close and watched, it only clicks its throat.
            bool close = nearest.Seen && best < 6;
            float length = audio.Vocal((close ? "drowned.click" : Random.value < .5f ? "drowned.moan" : "drowned.moan2") + nearest.Presentation.Voice, null, nearest.Presentation.FacePoint,
                close ? .6f : Mathf.Lerp(.85f, .55f, best / Range), nearest.Presentation.transform, Random.Range(.94f, 1.06f));
            next = Time.time + length + (close ? Random.Range(1.6f, 4.2f) : Random.Range(5f, 12f));
        }
    }
}
