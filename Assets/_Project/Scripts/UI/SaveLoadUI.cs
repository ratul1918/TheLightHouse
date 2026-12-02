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
            if (panel) panel.SetActive(false);
        }

        public void Refresh()
        {
            var saveSystem = FindAnyObjectByType<SaveSystem>();
            if (!flow) flow = FindAnyObjectByType<ActFlowController>();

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
                    if (!flow) flow = FindAnyObjectByType<ActFlowController>();
                    if (flow) flow.Continue();
                }
            }
        }
    }
}
