using System;
using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class SaveLoadUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private ActFlowController flow;
        [SerializeField] private Button[] slotButtons;
        [SerializeField] private Text[] slotInfoTexts;
        [SerializeField] private Button backButton;
        [SerializeField] private Text headerTitle;

        private bool isSaveMode;
        int refreshGeneration;

        private void Awake()
        {
            if (backButton)
            {
                backButton.onClick.AddListener(Close);
            }
        }

        public void Open(bool saveMode = false)
        {
            isSaveMode = saveMode;
            if (headerTitle) headerTitle.text = isSaveMode ? "SAVE GAME" : "LOAD GAME";
            if (panel) panel.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            refreshGeneration++;
            if (panel) panel.SetActive(false);
        }

        public void Refresh()
        {
            var saveSystem = FindAnyObjectByType<SaveSystem>();

            int generation = ++refreshGeneration;
            var cloud = FindAnyObjectByType<CloudSaveClient>();
            for (int i = 0; i < 3; i++)
            {
                int slot = i + 1;
                GameSaveData data = null;
                bool valid = saveSystem && saveSystem.TryPreviewSlot(slot, out data);
                bool exists = saveSystem && saveSystem.HasSlotSave(slot);
                if (slotInfoTexts != null && i < slotInfoTexts.Length && slotInfoTexts[i])
                {
                    string date = valid && DateTime.TryParse(data.updatedAt, out var timestamp)
                        ? $" · {timestamp.ToLocalTime():g}" : string.Empty;
                    slotInfoTexts[i].text = valid
                        ? $"SLOT {slot} · {data.act} · {data.checkpointId}\nLocal checkpoint{date}"
                        : exists ? $"SLOT {slot} · Unreadable checkpoint" : $"SLOT {slot} · Empty";
                }

                if (slotButtons != null && i < slotButtons.Length && slotButtons[i] != null)
                {
                    slotButtons[i].interactable = isSaveMode || valid;
                    slotButtons[i].onClick.RemoveAllListeners();
                    slotButtons[i].onClick.AddListener(() => OnSlotSelected(slot, valid));
                }
                if (isSaveMode || !cloud || string.IsNullOrEmpty(cloud.SessionToken)) continue;
                int index = i;
                cloud.GetSave(slot, (remote, error) =>
                {
                    if (generation != refreshGeneration || !panel || !panel.activeInHierarchy) return;
                    if (remote == null)
                    {
                        if (error == "unavailable" && slotInfoTexts != null && index < slotInfoTexts.Length && slotInfoTexts[index])
                            slotInfoTexts[index].text += "\nCloud unavailable";
                        return;
                    }
                    if (slotInfoTexts != null && index < slotInfoTexts.Length && slotInfoTexts[index])
                    {
                        string cloudTime = DateTimeOffset.TryParse(remote.updatedAt, out var timestamp)
                            ? $" · {timestamp.ToLocalTime():g}" : "";
                        slotInfoTexts[index].text = (valid ? slotInfoTexts[index].text + "\n" : "") +
                            $"Cloud · {remote.act} · {remote.checkpoint} · rev {remote.version}{cloudTime}";
                    }
                    if (slotButtons == null || index >= slotButtons.Length || !slotButtons[index]) return;
                    slotButtons[index].interactable = true;
                    slotButtons[index].onClick.RemoveAllListeners();
                    slotButtons[index].onClick.AddListener(() => OnSlotSelected(slot, true));
                });
            }
        }

        private void OnSlotSelected(int slot, bool exists)
        {
            var saveSystem = FindAnyObjectByType<SaveSystem>();
            if (!saveSystem) return;

            if (isSaveMode)
            {
                saveSystem.SaveToSlot(slot);
                Refresh();
            }
            else
            {
                if (exists)
                {
                    saveSystem.SetCurrentSlot(slot);
                    Close();
                    if (ActFlowController.Instance) flow = ActFlowController.Instance;
                    if (flow)
                    {
                        var menu = FindAnyObjectByType<MainMenu>();
                        flow.Continue(null, menu ? menu.ShowCloudConflict : null);
                    }
                }
            }
        }
    }
}
