using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TheLightHouse.Editor
{
    public static partial class SubjectivePlayMode
    {
        // Uses only the isolated Subjective QA product's save path.
        static async Awaitable Survival(Keyboard keys)
        {
            var save = Find<SaveSystem>();
            save.NewGame();
            save.SaveActEntry("Act2");
            await Load("Act2");
            var player = Find<FirstPersonController>();
            var health = Find<PlayerHealthState>();
            var dock = new Vector3(-3.3f,.24f,-33);
            Stage(dock,dock + Vector3.forward + Vector3.up * 1.55f);
            await Awaitable.WaitForSecondsAsync(2);
            Check(health.CurrentHealth == 100, "fresh mission HP");
            float initial = Time.time;
            health.TakeDamage(88);
            await Awaitable.WaitForSecondsAsync(.32f);
            Capture("critical");
            Time.timeScale = 0;
            for (int i=0; i<12; i++) await Awaitable.NextFrameAsync();
            Check(health.CurrentHealth == 12, "pause and critical health");
            Time.timeScale = 1;
            var samples = new float[180];
            for (int i=0; i<samples.Length; i++)
            {
                await Awaitable.NextFrameAsync();
                samples[i] = Time.unscaledDeltaTime * 1000;
            }
            Array.Sort(samples);
            Debug.Log($"SURVIVAL Editor {Screen.width}x{Screen.height} critical frames={samples.Length} median={samples[89]:F2}ms p95={samples[170]:F2}ms p99={samples[178]:F2}ms");
            await Until(()=> Time.time - initial > 14.5f,"safe delay sample");
            Check(health.CurrentHealth == 12,"no early healing");
            void Press(params Key[] codes)
            {
                void Apply()
                {
                    if(InputState.currentUpdateType!=InputUpdateType.Dynamic) return;
                    InputSystem.onAfterUpdate-=Apply;
                    keys.MakeCurrent();
                    InputState.Change(keys,new KeyboardState(codes),InputUpdateType.Dynamic);
                }
                InputSystem.onAfterUpdate+=Apply;
            }
            Press(Key.W,Key.LeftShift);
            float peak = 0;
            while (Time.time - initial < 15.8f)
            {
                await Awaitable.NextFrameAsync();
                if (health.CurrentHealth > 12) peak = Mathf.Max(peak,player.Speed);
            }
            Debug.Log($"SURVIVAL running speed={peak} elapsed={Time.time-initial} hp={health.CurrentHealth}");
            Check(peak>player.Settings.walkSpeed && health.CurrentHealth>12 && health.CurrentHealth<15,"recovery while running");
            Press();
            var source = new GameObject("Test impact source");
            source.transform.position = player.transform.position + player.transform.right;
            float before = health.CurrentHealth;
            health.TakeDamage(2,false,source.transform);
            health.TakeDamage(2,false,source.transform);
            UnityEngine.Object.Destroy(source);
            await Awaitable.WaitForSecondsAsync(.1f);
            Capture("right-impact");
            await Awaitable.WaitForSecondsAsync(1);
            Check(Mathf.Abs(health.CurrentHealth-before+2)<.01f,"duplicate impact guard and reset");
            var spot = Find<HidingSpot>();
            spot.Interact();
            await Awaitable.WaitForSecondsAsync(16);
            Check(health.IsHidden && health.CurrentHealth > before,"safe hidden recovery");
            GameEvents.RaiseHidingExited();
            await Awaitable.NextFrameAsync();
            health.Heal(68 - health.CurrentHealth);
            await Awaitable.WaitForSecondsAsync(3);
            Check(Mathf.Approximately(health.CurrentHealth,70),"automatic ceiling");
            var meal = Find<MealTable>();
            meal.Interact();
            meal.Interact();
            Check(health.CurrentHealth == 90,"single meal benefit above automatic ceiling");
            Capture("meal");
            save.SaveActEntry("Act3");
            Check(save.Load(),"read saved mission");
            await Load("Act3");
            health = Find<PlayerHealthState>();
            Check(health.CurrentHealth == 90,"act checkpoint HP");
            health.TakeDamage(10);
            Find<MealTable>().Interact();
            Check(health.CurrentHealth == 80,"meal remains consumed after reload");
            Check(save.Load(),"reload checkpoint from disk");
            save.RestoreSceneState();
            Check(health.CurrentHealth == 90,"restore after damage");
        }
    }
}
