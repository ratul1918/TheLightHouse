using System;
using UnityEngine;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class SaveLoadUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        internal GameObject Body => panel;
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
            string saveBlock = isSaveMode
                ? saveSystem ? saveSystem.ManualSaveBlockReason() : "Save unavailable."
                : null;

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
                    string date = valid && DateTime.TryParse(data.mission?.capturedAt ?? data.updatedAt, out var timestamp)
                        ? $" · {timestamp.ToLocalTime():g}" : string.Empty;
                    slotInfoTexts[i].text = valid
                        ? $"SLOT {slot} · {ActNames.Full(ActNames.Of(data.act))}{(string.IsNullOrWhiteSpace(data.mission?.location) ? "" : " · " + data.mission.location)}{date}\n" +
                            $"{(string.IsNullOrWhiteSpace(data.mission?.task) ? "Chapter entry" : data.mission.task)} · {TimeSpan.FromSeconds(data.mission?.playSeconds ?? 0):hh\\:mm\\:ss}"
                        : exists ? $"SLOT {slot} · Unreadable checkpoint" : $"SLOT {slot} · Empty";
                    if (saveBlock != null) slotInfoTexts[i].text += "\n" + saveBlock;
                }

                if (slotButtons != null && i < slotButtons.Length && slotButtons[i] != null)
                {
                    slotButtons[i].interactable = isSaveMode ? saveBlock == null : valid;
                    slotButtons[i].onClick.RemoveAllListeners();
                    slotButtons[i].onClick.AddListener(() => OnSlotSelected(slot, valid));
                }
                if (isSaveMode || !cloud || string.IsNullOrEmpty(cloud.SessionToken)) continue;
                int index = i;
                string session = cloud.SessionToken;
                cloud.GetSave(slot, (remote, error) =>
                {
                    if (!cloud || session != cloud.SessionToken || generation != refreshGeneration || !panel || !panel.activeInHierarchy) return;
                    if (remote == null || !SaveSystem.IsAct(remote.act) || (remote.slotIndex != slot && !(slot == 1 && remote.slotIndex == 0)))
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
                            $"Cloud · {ActNames.Full(ActNames.Of(remote.act))}{cloudTime}";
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
                bool saved = saveSystem.SaveToSlot(slot);
                Refresh();
                if (!saved && saveSystem.ManualSaveBlockReason() == null && slotInfoTexts != null &&
                    slot <= slotInfoTexts.Length && slotInfoTexts[slot - 1])
                    slotInfoTexts[slot - 1].text += "\nCould not write the checkpoint.";
            }
            else if (exists)
            {
                if (ActFlowController.Instance) flow = ActFlowController.Instance;
                if (!flow || !flow.CanContinue) return;
                int previous = saveSystem.CurrentSlot;
                string account = KeeperProfile.Account;
                saveSystem.SetCurrentSlot(slot);
                Close();
                var menu = FindAnyObjectByType<MainMenu>();
                flow.Continue(() =>
                {
                    if (!saveSystem || account != KeeperProfile.Account || saveSystem.CurrentSlot != slot) return;
                    saveSystem.SetCurrentSlot(previous);
                    if (!this) return;
                    Open(false);
                    if (headerTitle) headerTitle.text = "Could not load this save. Try again.";
                }, menu ? menu.ShowCloudConflict : null);
            }
        }
    }
}
