using System.Collections;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class ArrivalEcho : MonoBehaviour
    {
        [SerializeField, Min(.1f)] float stride = 1.35f;
        [SerializeField, Min(.1f)] float interval = .48f;
        [SerializeField, Min(1)] int steps = 6;
        [SerializeField, Range(0,1)] float gain = .28f;
        Transform listener;
        Coroutine pursuit;

        void OnEnable() => GameEvents.StoryBeatTriggered += Beat;

        void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            StopAllCoroutines();
            pursuit = null;
        }

        void Beat(StoryBeatTriggeredEvent beat)
        {
            if (beat.Id == "A1-B02")
            {
                listener = SpatialAudio.Instance ? SpatialAudio.Instance.Listener : null;
                if (!listener && Camera.main) listener = Camera.main.transform;
                if (listener) pursuit = StartCoroutine(Follow());
            }
            else if (beat.Id == "A1-B03" && listener)
            {
                if (pursuit != null) StopCoroutine(pursuit);
                pursuit = null;
                GameEvents.RaiseAudioCue(new("ambience.stair.creak", listener.position + Vector3.up * 2, gain));
            }
        }

        IEnumerator Follow()
        {
            Vector3 start = listener.position;
            while (listener && Vector3.ProjectOnPlane(listener.position - start, Vector3.up).magnitude < stride * 2)
                yield return null;
            if (!listener) yield break;

            Vector3 trail = start;
            var wait = new WaitForSeconds(interval);
            for (int i = 0; listener && i < steps; i++)
            {
                Vector3 delta = Vector3.ProjectOnPlane(listener.position - trail, Vector3.up);
                if (delta.magnitude <= stride * .5f || delta.magnitude > stride * steps) break;
                trail += delta.normalized * Mathf.Min(stride, delta.magnitude - stride * .4f);
                var options = GameSettingsManager.Instance?.CurrentOptions;
                float volume = gain * (options?.footstepsVolume ?? 1f);
                GameEvents.RaiseAudioCue(new(i % 2 == 0 ? "footstep.wetstone.walk.01" : "footstep.wetstone.walk.02",
                    trail + Vector3.down * 1.5f, volume, .84f));
                yield return wait;
            }
            pursuit = null;
        }
    }
}
