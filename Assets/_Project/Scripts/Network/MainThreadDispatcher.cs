using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class MainThreadDispatcher : MonoBehaviour
    {
        readonly ConcurrentQueue<Action> pending=new();
        public void Enqueue(Action action){if(action!=null)pending.Enqueue(action);}
        [SerializeField, Min(1)] int callbacksPerFrame = 32;
        [SerializeField, Min(.1f)] float budgetMilliseconds = 1f;

        void Update()
        {
            if (pending.IsEmpty) return;
            double deadline = Time.realtimeSinceStartupAsDouble + budgetMilliseconds * .001;
            for (int i = 0; i < callbacksPerFrame && pending.TryDequeue(out var action); i++)
            {
                action();
                if (Time.realtimeSinceStartupAsDouble >= deadline) break;
            }
        }
    }
}
