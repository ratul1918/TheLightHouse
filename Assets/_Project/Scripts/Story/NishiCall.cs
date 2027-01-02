using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace TheLightHouse
{
    /// <summary>One voice in the dark. What only sounds like a person can call twice. A living one calls three times.</summary>
    public sealed class NishiCall : MonoBehaviour
    {
        [SerializeField] AudioSource voice;
        [SerializeField] AudioClip callClip;
        [SerializeField] bool realPerson;
        [SerializeField] float answerWindow = 4f;
        [SerializeField] float gap = 6f;

        public UnityEvent<bool> onPrompt = new();     // show or hide prompt and subtitle
        public UnityEvent onWrongAnswer = new();      // send Drowned to player
        public UnityEvent onRealAnswered = new();     // help or story
        public UnityEvent onIgnored = new();          // story continues

        Coroutine running;
        bool open, answered;

        internal bool Running => running != null;
        internal bool Open => open;
        /// <summary>Which call is sounding, counted from one.</summary>
        internal int Count { get; private set; }

        internal void Prepare(AudioSource source, AudioClip clip, bool real, float window, float pause)
        {
            voice = source;
            callClip = clip;
            realPerson = real;
            answerWindow = window;
            gap = pause;
        }

        public void Begin()
        {
            if (running == null && isActiveAndEnabled)
                running = StartCoroutine(Run());
        }

        // Call from the existing interact input.
        public void Answer()
        {
            if (open) answered = true;
        }

        IEnumerator Run()
        {
            int total = realPerson ? 3 : 2;
            for (int call = 1; call <= total; call++)
            {
                Count = call;
                if (voice && callClip) voice.PlayOneShot(callClip);
                answered = false;
                SetPrompt(true);

                float t = 0f;
                while (t < answerWindow && !answered)
                {
                    t += Time.deltaTime;
                    yield return null;
                }
                SetPrompt(false);

                if (answered)
                {
                    running = null;
                    if (call == 3) onRealAnswered?.Invoke();
                    else onWrongAnswer?.Invoke();
                    yield break;
                }
                if (call < total) yield return new WaitForSeconds(gap);
            }
            running = null;
            onIgnored?.Invoke();
        }

        /// <summary>The night is over. Whoever was calling is gone.</summary>
        internal void Cease() => OnDisable();

        void OnDisable()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            SetPrompt(false);
        }

        void SetPrompt(bool value)
        {
            if (open == value) return;
            open = value;
            onPrompt?.Invoke(value);
        }
    }
}
