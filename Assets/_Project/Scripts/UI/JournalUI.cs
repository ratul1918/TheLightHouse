using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLightHouse
{
    public sealed class JournalUI : MonoBehaviour
    {
        public enum Tab { Pages, Items, Notes, Board }

        [SerializeField] LogbookJournal journal;
        [SerializeField] GameObject panel;
        [SerializeField] Text listLabel;
        [SerializeField] Inventory inventory;
        [SerializeField] InputActionAsset inputActions;
        [SerializeField] FirstPersonController player;
        [SerializeField] PlayerHealthState health;
        [SerializeField] ActFourSettings settings;
        [SerializeField, Range(0, 1)] float paperGain = .23f;

        static readonly Color Midnight = new Color32(0x0B,0x11,0x17,0xFA);
        static readonly Color Slate = new Color32(0x26,0x34,0x3D,0xFF);
        static readonly Color Bone = new Color32(0xD8,0xD4,0xC9,0xFF);
        static readonly Color Brass = new Color32(0xB6,0x9A,0x65,0xFF);
        Font bodyFont;
        InputAction toggle;
        bool toggleRequested;
        RectTransform entries;
        Text title;
        Text detail;
        ScrollRect reader;
        RawImage familyPhotograph;
        Button itemsButton;
        Button pagesButton, notesButton;
        [SerializeField, Min(.15f)] float taskRefreshSeconds = .5f;
        float refreshAt;
        System.Func<string> livePage;
        Button equipmentButton;
        Text equipmentLabel;
        string selectedItem;
        bool equipmentPending;
        readonly System.Collections.Generic.Dictionary<string, Texture2D> itemIcons = new();
        GameObject priorSelection;
        CursorLockMode priorCursor;
        bool priorCursorVisible;
        bool ownsReading;

        public bool IsOpen => panel && panel.activeSelf;
        internal GameObject Body => panel;

        void Awake()
        {
            player ??= FindAnyObjectByType<FirstPersonController>();
            if (!health && player) health = player.GetComponent<PlayerHealthState>();
            if (!inventory && player) inventory = player.GetComponent<Inventory>();
            if (!journal && player) journal = player.GetComponent<LogbookJournal>();
            inputActions ??= Resources.Load<InputActionAsset>("InputSystem_Actions");
            toggle = inputActions?.FindActionMap("Player")?.FindAction("Journal");
            if (panel) panel.SetActive(false);
        }

        void OnEnable()
        {
            if (toggle != null) { toggle.started += RequestToggle; toggle.Enable(); }
            GameEvents.PlayerDeath += Close;
        }

        void OnDisable()
        {
            if (toggle != null) toggle.started -= RequestToggle;
            GameEvents.PlayerDeath -= Close;
            Close();
        }

        public void Close()
        {
            if (!IsOpen) return;
            panel.SetActive(false);
            player?.UnlockControls(this);
            if (ownsReading) GameEvents.RaiseReadingStateChanged(new(false,1f,1f));
            ownsReading = false;
            Cursor.lockState = priorCursor;
            Cursor.visible = priorCursorVisible;
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject(priorSelection && priorSelection.activeInHierarchy ? priorSelection : null);
        }

        void RequestToggle(InputAction.CallbackContext _) => toggleRequested = true;

        void Update()
        {
            if (equipmentPending && (!player || !player.FpvHands || !player.FpvHands.IsTransitioning))
            {
                equipmentPending = false;
                if (selectedItem != null && IsOpen) ShowItem(selectedItem);
            }
            if (IsOpen && livePage != null && Time.unscaledTime >= refreshAt)
            {
                refreshAt = Time.unscaledTime + taskRefreshSeconds;
                var content = livePage();
                if (detail.text != content) detail.text = content;
            }
            if (!toggleRequested) return;
            toggleRequested = false;
            if (IsOpen) Close();
            else if ((!health || !health.IsCaught) && (!player || !player.InteractionBlocked))
                Open(Tab.Notes);
        }

        public void Open(Tab tab)
        {
            if (health && health.IsCaught) return;
            if (!itemsButton)
            {
                BuildPresentation();
                panel.SetActive(false);
            }
            if (!IsOpen)
            {
                priorCursor = Cursor.lockState;
                priorCursorVisible = Cursor.visible;
                priorSelection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
                panel.transform.SetAsLastSibling();
                panel.SetActive(true);
                player?.LockControls(this, lockLook: true);
                ownsReading = Time.timeScale > 0f;
                if (ownsReading)
                    GameEvents.RaiseReadingStateChanged(new(true,settings ? settings.readingThreatSpeed : .35f,
                        settings ? settings.readingLampDecayFactor : .3f));
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            SelectTab(tab);
            if (EventSystem.current)
                EventSystem.current.SetSelectedGameObject((tab == Tab.Notes ? notesButton : tab == Tab.Pages ? pagesButton : itemsButton).gameObject);
        }

        public void SelectPages() => SelectTab(Tab.Pages);
        public void SelectItems() => SelectTab(Tab.Items);
        public void SelectNotes() => SelectTab(Tab.Notes);

        int pinned=-1;
        void Board(WatchLog log)
        {
            pinned=-1;
            Entry("Return to evidence",SelectPages);
            Entry("Charted places",()=>ShowDetail("Discovered locations",IslandChart.Discoveries()));
            Entry("Established links",()=>ShowDetail("Connections",log.Leads.Length==0?"No links yet.":log.Leads));
            for(int i=0;i<WatchLog.Evidence.Length;i++)
            {
                if(!log.Has(WatchLog.Evidence[i]))continue;
                int clue=i;
                Entry(WatchLog.Clues[i],()=>{
                    if(pinned<0){
                        pinned=clue;
                        ShowDetail(WatchLog.Clues[clue],"Choose a related clue. Select this one again to release it.");
                    }else{
                        ShowDetail("Evidence board",pinned==clue?"Released.":log.Link(pinned,clue));
                        pinned=-1;
                    }
                });
            }
            ShowDetail("Evidence board",log.Found<2?"More evidence required.":"Choose two related clues. Original documents remain in the evidence list.");
        }
        public void SelectTab(Tab tab)
        {
            foreach (Transform child in entries)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            selectedItem = null;
            var log=WatchLog.Current;
            if(log && tab==Tab.Board){Board(log);return;}
            if(log && tab==Tab.Pages)Entry("Evidence board",()=>SelectTab(Tab.Board));
            if (tab == Tab.Notes)
            {
                Entry("Current task", () => ShowLive("Current watch", IslandChart.CurrentWatch));
                Entry("Task hint", () => ShowLive("Task hint", IslandChart.OpenWork));
                Entry("Completed objectives", () => ShowLive("Completed objectives", IslandChart.History));
                if (log) Entry("Evidence board", () => SelectTab(Tab.Board));
                Entry("Discovered locations", () => ShowDetail("Discovered locations", IslandChart.Discoveries()));
                if(log){
                    Entry("Condition check",()=>ShowDetail("At last check",log.Condition(health,player)));
                    Entry("Optional fieldwork",()=>ShowDetail("Optional fieldwork",log.Tasks()));
                    Entry($"The six men   ·   {Keepsake.Count}/{Keepsake.All.Length}",()=>{
                        GameEvents.RaiseAudioCue(new("ui.page", Vector3.zero, paperGain));
                        ShowDetail("The men of the crossing",Keepsake.Memorial());
                    });
                    Entry("Distinctions",()=>ShowDetail("Distinctions",log.Honors()));
                    for(int n=1;n<=5;n++){
                        string report=log.Summary(n);
                        string page=log.Page(n);
                        if(report.Length>0)Entry("Act "+n+" report",()=>ShowDetail("Watch complete",report+"\n\n"+page));
                    }
                }
                ShowLive("Current watch", IslandChart.CurrentWatch);
                return;
            }
            bool evidence = tab != Tab.Items;
            if (evidence)
            {
                bool hasRecording = journal && journal.HasMartaRecording;
                ShowDetail("Collected evidence", journal && (journal.Pages.Count > 0 || journal.HasFamilyPhotograph || hasRecording)
                    ? "Select an entry to inspect it." : "No evidence collected.");
                if (journal)
                {
                    foreach (var page in journal.Pages)
                        Entry(page.title, () =>
                        {
                            GameEvents.RaiseAudioCue(new("ui.page", Vector3.zero, paperGain));
                            ShowDetail(page.title, page.body);
                        });
                    if (hasRecording)
                        Entry("Marta’s recording", () => ShowDetail("Marta’s recording", journal.MartaRecording));
                    if (journal.HasFamilyPhotograph)
                        Entry("Family photograph", ShowFamilyPhotograph);
                }
            }
            else
            {
                ShowDetail("Inventory", inventory != null && inventory.Items.Any()
                    ? "Select an item to inspect it." : "No items collected.");
                if (inventory != null)
                    foreach (string id in inventory.Items.OrderBy(ItemName))
                    {
                        string name = ItemName(id);
                        Entry(name, () => ShowItem(id), IconFor(id));
                    }
            }
        }

        string DescribeItem(string id)
        {
            if (id == "torch")
                return player && player.FpvHands && player.FpvHands.IsEquipped
                    ? "Equipped pocket torch." : "Pocket torch, stowed.";
            if (id == "FuelCan") return "Fuel supply   /   Connect the can at the lamp before ignition.";
            if (id == FusePanel.SpareId) return "Circuit spare   /   Seat the cartridge in slot C before testing power.";
            if (id is "CraneRoomKey" or "CraneKey") return "Opens Crane’s room on the tower landing.";
            return id switch
            {
                "marguerite-wreck" => "Logbook page   /   Marguerite\n\nCompare the account of the wreck with the page in the storeroom.",
                "lighthouse-leash" => "Logbook page   /   The beam\n\nThe keeper recorded what happens when the light fails.",
                "HarborBoardLedger" => "Harbor Board record\n\nDaniel’s name was entered weeks before his arrival.",
                "crane-final-entry" => "Final entry   /   Thomas Crane\n\nRead the keeper’s account again in the journal.",
                _ => "Kept with Daniel’s belongings."
            };
        }

        internal static string ItemName(string id) => id switch
        {
            "torch" => "Pocket torch",
            "FuelCan" => "Fuel can",
            FusePanel.SpareId => "Auxiliary fuse",
            "CraneKey" or "CraneRoomKey" => "Crane’s room key",
            "HarborBoardLedger" => "Harbor Board ledger",
            _ => id.Replace('-', ' ')
        };

        void ShowLive(string heading, System.Func<string> content)
        {
            ShowDetail(heading, content());
            livePage = content;
            refreshAt = Time.unscaledTime + taskRefreshSeconds;
        }

        void ShowDetail(string heading, string content, bool item = false)
        {
            livePage = null;
            if (!item) equipmentButton.gameObject.SetActive(false);
            familyPhotograph.gameObject.SetActive(false);
            reader.gameObject.SetActive(true);
            title.text = heading;
            detail.fontSize = Mathf.RoundToInt(28 * LogbookReaderUI.ReadingScale);
            detail.text = content;
            reader.StopMovement();
            LayoutRebuilder.ForceRebuildLayoutImmediate(reader.content);
            reader.verticalNormalizedPosition = 1f;
        }

        void ShowFamilyPhotograph()
        {
            livePage = null;
            GameEvents.RaiseAudioCue(new("ui.page", Vector3.zero, paperGain));
            ShowDetail("Family photograph", string.Empty);
            if (!familyPhotograph.texture)
                familyPhotograph.texture = Resources.Load<Texture2D>("Interface/Crane_Daniel_Photo");
            if (!familyPhotograph.texture) return;
            reader.gameObject.SetActive(false);
            familyPhotograph.gameObject.SetActive(true);
        }

        void BuildPresentation()
        {
            bodyFont = ChartTypefaces.Serif;
            if (!panel) panel = new GameObject("Inventory and journal", typeof(RectTransform), typeof(Image));
            var frame = (RectTransform)panel.transform;
            if (frame.parent != transform) frame.SetParent(transform, false);
            Place(frame, new(.16f,.15f), new(.84f,.85f));
            if (!panel.TryGetComponent<Image>(out var background)) background = panel.AddComponent<Image>();
            background.color = Midnight;
            if (listLabel) listLabel.gameObject.SetActive(false);

            itemsButton = ButtonAt(frame,"Inventory", new(.04f,.86f), new(.23f,.95f), SelectItems);
            pagesButton = ButtonAt(frame,"Evidence", new(.25f,.86f), new(.44f,.95f), SelectPages);
            notesButton = ButtonAt(frame,"Watch log", new(.46f,.86f), new(.70f,.95f), SelectNotes);
            ButtonAt(frame,"Close", new(.81f,.86f), new(.96f,.95f), Close);
            var list = AddScroll(frame, "Collected entries", new(.04f,.07f), new(.36f,.82f));
            entries = list.content;
            var rows = entries.gameObject.AddComponent<VerticalLayoutGroup>();
            rows.spacing = 6f;
            rows.childForceExpandHeight = false;
            entries.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            title = Label(frame,"Title",31,Brass);
            title.font = ChartTypefaces.Display;
            title.alignment = TextAnchor.MiddleLeft;
            Place(title.rectTransform,new(.40f,.73f),new(.96f,.82f));
            reader = AddScroll(frame, "Item details", new(.40f,.19f), new(.96f,.70f));
            var photoArea = new GameObject("Evidence illustration", typeof(RectTransform));
            photoArea.transform.SetParent(frame, false);
            Place((RectTransform)photoArea.transform, new(.40f,.09f), new(.96f,.70f));
            familyPhotograph = new GameObject("Family photograph print", typeof(RawImage),
                typeof(AspectRatioFitter)).GetComponent<RawImage>();
            familyPhotograph.transform.SetParent(photoArea.transform, false);
            familyPhotograph.raycastTarget = false;
            var photoAspect = familyPhotograph.GetComponent<AspectRatioFitter>();
            photoAspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            photoAspect.aspectRatio = .82f;
            familyPhotograph.gameObject.SetActive(false);
            equipmentButton = ButtonAt(frame, "Equip", new(.40f,.07f), new(.67f,.16f), ToggleEquipment);
            equipmentLabel = equipmentButton.GetComponentInChildren<Text>();
            detail = reader.content.gameObject.AddComponent<Text>();
            detail.font = bodyFont;
            detail.fontSize = 28;
            detail.color = Bone;
            detail.verticalOverflow = VerticalWrapMode.Overflow;
            detail.raycastTarget = false;
            detail.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        ScrollRect AddScroll(Transform root, string name, Vector2 min, Vector2 max)
        {
            var view = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            view.transform.SetParent(root,false);
            var rect = (RectTransform)view.transform;
            Place(rect,min,max);
            view.GetComponent<Image>().color = Color.clear;
            var scroll = view.GetComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = rect;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var content = (RectTransform)new GameObject("Content",typeof(RectTransform)).transform;
            content.SetParent(rect,false);
            Place(content,new(0f,1f),Vector2.one);
            content.pivot = new(.5f,1f);
            scroll.content = content;
            return scroll;
        }

        void ShowItem(string id)
        {
            selectedItem = id;
            ShowDetail(ItemName(id), DescribeItem(id), item: true);
            if (!player || !inventory.Contains(id)) return;
            var torch = player.FpvHands;
            bool supported=id=="torch" && torch;
            bool equipped=supported && torch.IsEquipped;
            equipmentButton.gameObject.SetActive(supported);
            equipmentButton.interactable = !equipmentPending && (!health || !health.IsCaught);
            equipmentLabel.text = equipped ? "Holster" : "Equip";
        }

        void ToggleEquipment()
        {
            if (!IsOpen || !player || !inventory || !inventory.Contains(selectedItem) || (health && health.IsCaught)) return;
            if (selectedItem == "torch")
                equipmentPending = player.FpvHands && player.FpvHands.TryToggle(this);
            ShowItem(selectedItem);
        }

        Texture2D IconFor(string id)
        {
            string key = id == "CraneKey" ? "CraneRoomKey" : id;
            if (!itemIcons.TryGetValue(key, out var icon))
                itemIcons[key] = icon = Resources.Load<Texture2D>("Interface/Inventory/" + key);
            return icon;
        }

        void Entry(string name, UnityEngine.Events.UnityAction open, Texture2D icon = null)
        {
            var button = ButtonAt(entries,name,Vector2.zero,Vector2.one,open);
            button.gameObject.AddComponent<LayoutElement>().preferredHeight = 50f;
            if (!icon) return;
            var tile = new GameObject("Production item icon", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            tile.transform.SetParent(button.transform, false);
            tile.rectTransform.anchorMin = tile.rectTransform.anchorMax = new Vector2(0f,.5f);
            tile.rectTransform.anchoredPosition = new(27f, 0f);
            tile.rectTransform.sizeDelta = new(44f, 44f);
            tile.texture = icon;
            tile.raycastTarget = false;
            var label = button.GetComponentInChildren<Text>().rectTransform;
            label.anchorMin = new(0f, .08f);
            label.offsetMin = new(56f, 0f);
        }

        Button ButtonAt(Transform root, string name, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            var node = new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button));
            node.transform.SetParent(root,false);
            Place((RectTransform)node.transform,min,max);
            var image = node.GetComponent<Image>();
            image.color = Slate;
            var button = node.GetComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = colors.selectedColor = new Color(.9f,.85f,.71f);
            button.colors = colors;
            button.onClick.AddListener(action);
            var label = Label(node.transform,name,25,Bone);
            Place(label.rectTransform,new(.06f,.08f),new(.94f,.92f));
            label.alignment = TextAnchor.MiddleLeft;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = 27;
            return button;
        }

        Text Label(Transform root, string value, int size, Color color)
        {
            var text = new GameObject("Label",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(root,false);
            text.text = value;
            text.font = bodyFont;
            text.fontSize = size;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
