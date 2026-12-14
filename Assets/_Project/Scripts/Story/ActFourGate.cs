using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class ActFourGate : MonoBehaviour
    {
        [SerializeField] Door cellarDoor;
        [SerializeField] ActFourSettings settings;
        readonly HashSet<string> read=new();
        void Start()
        {
            if (gameObject.scene.name != "Act4") return;
            var story = FindAnyObjectByType<StoryDirector>();
            if (story && !story.HasCompleted("A4-B01"))
                GameEvents.RaiseObjectiveChanged("Read the Marguerite page");
        }

        internal static void Guide(string afterClues)
        {
            var story = FindAnyObjectByType<StoryDirector>();
            if (story && !story.HasCompleted("A4-B02"))
                GameEvents.RaiseObjectiveChanged(story.HasCompleted("A4-B01")
                    ? "Find out what happened" : "Read the Marguerite page");
            else GameEvents.RaiseObjectiveChanged(afterClues);
        }

        void OnEnable(){if(gameObject.scene.name!="Act4")return;GameEvents.PageRead+=Page;GameEvents.StoryBeatTriggered+=Beat;}
        void OnDisable(){GameEvents.PageRead-=Page;GameEvents.StoryBeatTriggered-=Beat;}
        void Page(PageReadEvent e){read.Add(e.Id);TryOpen();}
        void Beat(StoryBeatTriggeredEvent e){if(e.Id=="A4-B02")Open(false);}
        void TryOpen(){if(settings&&read.Count>=settings.pagesForCellar)Open();}
        void Open(bool remind = true)
        {
            if (!cellarDoor || !cellarDoor.IsLocked) return;
            cellarDoor.SetLocked(false);
            GameEvents.RaiseStorySignal("cellar-unlocked");
            if (remind) Guide("Follow the signal");
            GameEvents.RequestDialogue(new("Daniel", "The cellar lock released."));
        }
    }
}
