using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    internal sealed class SurvivalGauge : MonoBehaviour
    {
        PlayerHealthState health;
        TMP_Text label, status;
        Image fill;
        InjuryEdges edges;
        float shown, flash, noticeUntil;
        Vector2 direction;
        CanvasGroup group;
        float restAt;
        int lastHp = -1;
        string notice;

        internal void Bind(PlayerHealthState source, TMP_Text font)
        {
            health = source;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            shown = source.NormalizedHealth;
            KeeperBanner.Mount(transform, KeeperBanner.Style.Instrument);
            var cross = DeviceSkin.Rect(transform,"Health cross",new(.052f,.59f),new(.12f,.85f));
            DeviceSkin.Plate(DeviceSkin.Rect(cross,"Stem",new(.34f,0),new(.66f,1)),KeeperBanner.Ivory);
            DeviceSkin.Plate(DeviceSkin.Rect(cross,"Bar",new(0,.34f),new(1,.66f)),KeeperBanner.Ivory);
            label = KeeperBanner.Caption(transform,font,"Health",new(.15f,.44f),new(.96f,.97f));
            status = KeeperBanner.Caption(transform,font,"",new(.04f,.01f),new(.96f,.43f));
            var track = DeviceSkin.Rect(transform,"Vital signs",new(.05f,.39f),new(.95f,.47f));
            DeviceSkin.Plate(track,DeviceSkin.Slate);
            fill = DeviceSkin.Plate(DeviceSkin.Rect(track,"HP",Vector2.zero,Vector2.one),KeeperBanner.Ivory);
            var rim = DeviceSkin.Rect(transform.parent,"Injury",Vector2.zero,Vector2.one);
            rim.SetAsFirstSibling();
            edges = rim.gameObject.AddComponent<InjuryEdges>();
            edges.raycastTarget = false;
            health.Impact += Hit;
            health.Restored += Meal;
        }

        void OnDestroy()
        {
            if (health) { health.Impact -= Hit; health.Restored -= Meal; }
            if (edges) Destroy(edges.gameObject);
        }

        void Hit(Vector3 source, float lost)
        {
            direction = new(source.x,source.z);
            flash = Mathf.Clamp(.12f + lost / health.MaxHealth, .12f, .66f);
            noticeUntil = 0;
        }

        void Meal(float amount)
        {
            notice = $"Health restored +{amount:0.#} HP";
            noticeUntil = Time.time + 3;
        }

        void LateUpdate()
        {
            if (!health || !edges) return;
            float hp = health.NormalizedHealth;
            shown = Mathf.MoveTowards(shown,hp,Time.deltaTime * 1.75f);
            int value = Mathf.CeilToInt(health.CurrentHealth);
            if (lastHp != value)
            {
                lastHp = value;
                label.SetText("HEALTH   {0}",value);
            }
            string message = Time.time < noticeUntil ? notice : health.IsBleeding ? "Bleeding" :
                health.Recovering ? "Recovering health" : hp < .15f ? "CRITICAL" : "";
            if (status.text != message) status.text = message;
            if (message.Length > 0 || hp < .999f || Mathf.Abs(shown-hp) > .001f) restAt = Time.time + 3;
            HudRoot.Fade(group, Time.time < restAt);
            if (fill.rectTransform.anchorMax.x != shown) fill.rectTransform.anchorMax = new(shown,1);
            fill.color = hp >= .7f ? KeeperBanner.Ivory : hp >= .35f ? KeeperBanner.Gold :
                hp >= .15f ? new Color32(168,53,43,255) : new Color32(255,65,43,255);
            flash = Mathf.MoveTowards(flash,0,Time.deltaTime * .53f);
            bool hide = health.Suspended || GameSettingsManager.Instance?.CurrentOptions?.reducedFlashing == true;
            edges.Draw(hide ? 0 : .32f * Mathf.InverseLerp(.65f,0,shown),hide ? 0 : flash,direction);
        }
    }
}
