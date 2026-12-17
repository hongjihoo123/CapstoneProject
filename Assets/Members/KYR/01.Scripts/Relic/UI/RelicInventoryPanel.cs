using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Members.KYR._01.Scripts.Relic.UI
{
    public class RelicInventoryPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Key toggleKey = Key.I;
        [SerializeField] private List<RelicSlotWidget> slots = new();

        [Header("Detail")]
        [SerializeField] private GameObject detailRoot;
        [SerializeField] private Image detailIcon;
        [SerializeField] private TMP_Text detailName;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private Button discardButton;

        [Header("Tags")]
        [SerializeField] private List<RelicTagWidget> tagWidgets = new();

        [Header("Swap")]
        [SerializeField] private GameObject swapBar;
        [SerializeField] private TMP_Text swapTitle;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        private readonly List<RelicTagSo> _tags = new();
        private RelicInventory _inventory;
        private RelicPickup _swapPickup;
        private bool _swapping;
        private bool _open;
        private int _selected = -1;
        public bool IsOpen => _open;

        private void Awake()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null)
                    slots[i].Bind(i, HandleSlotClicked);
            }

            if (confirmButton != null)
                confirmButton.onClick.AddListener(ConfirmSwap);
            if (cancelButton != null)
                cancelButton.onClick.AddListener(Close);
            if (discardButton != null)
                discardButton.onClick.AddListener(DiscardSelected);

            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (confirmButton != null)
                confirmButton.onClick.RemoveListener(ConfirmSwap);
            if (cancelButton != null)
                cancelButton.onClick.RemoveListener(Close);
            if (discardButton != null)
                discardButton.onClick.RemoveListener(DiscardSelected);

            BindInventory(null);
            UiFocusService.Release(this);
        }

        private void OnDisable()
        {
            if (_open)
                Close();
        }

        private void Update()
        {
            if (_inventory != RelicInventory.Current)
                BindInventory(RelicInventory.Current);

            if (_swapping && _swapPickup == null)
                Close();

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (_open && keyboard.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            if (!keyboard[toggleKey].wasPressedThisFrame)
                return;

            if (_open)
                Close();
            else if (!UiFocusService.IsUiFocused)
                Open();
        }

        public void Open()
        {
            if (_inventory == null)
                return;

            _swapping = false;
            _swapPickup = null;
            _selected = _inventory.Relics.Count > 0 ? 0 : -1;
            Show();
        }

        public void OpenSwap(RelicPickup pickup)
        {
            if (_inventory == null || pickup == null || pickup.Relic == null)
                return;

            _swapping = true;
            _swapPickup = pickup;
            _selected = -1;
            Show();
        }

        public void Close()
        {
            _swapping = false;
            _swapPickup = null;
            _selected = -1;

            if (!_open)
                return;

            _open = false;
            SetVisible(false);
            UiFocusService.Release(this);
        }

        private void Show()
        {
            if (!_open)
            {
                _open = true;
                SetVisible(true);
                UiFocusService.Acquire(this);
            }

            Refresh();
        }

        private void SetVisible(bool visible)
        {
            if (root != null)
                root.SetActive(visible);
            if (swapBar != null)
                swapBar.SetActive(visible && _swapping);
        }

        private void BindInventory(RelicInventory inventory)
        {
            if (_inventory != null)
            {
                _inventory.Changed -= HandleChanged;
                _inventory.SwapRequested -= OpenSwap;
            }

            _inventory = inventory;

            if (_inventory != null)
            {
                _inventory.Changed += HandleChanged;
                _inventory.SwapRequested += OpenSwap;
            }

            if (_inventory == null && _open)
                Close();
        }

        private void HandleChanged()
        {
            if (!_open)
                return;

            if (_selected >= _inventory.Relics.Count)
                _selected = _inventory.Relics.Count - 1;
            Refresh();
        }

        private void HandleSlotClicked(int index)
        {
            if (_inventory == null || index < 0 || index >= _inventory.Relics.Count)
                return;

            _selected = index;
            Refresh();
        }

        private void ConfirmSwap()
        {
            if (!_swapping || _inventory == null || _swapPickup == null)
                return;

            RelicSo discard = SelectedRelic();
            if (discard == null)
                return;

            if (_inventory.SwapWith(_swapPickup, discard))
                Close();
        }

        private void DiscardSelected()
        {
            if (_swapping || _inventory == null)
                return;

            RelicSo relic = SelectedRelic();
            if (relic == null)
                return;

            _selected = -1;
            _inventory.Discard(relic);
            Refresh();
        }

        private RelicSo SelectedRelic() =>
            _inventory != null && _selected >= 0 && _selected < _inventory.Relics.Count
                ? _inventory.Relics[_selected]
                : null;

        private void Refresh()
        {
            if (_inventory == null)
                return;

            IReadOnlyList<RelicSo> relics = _inventory.Relics;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null)
                    slots[i].Show(i < relics.Count ? relics[i] : null, i == _selected);
            }

            RelicSo selected = SelectedRelic();
            ShowDetail(selected != null ? selected : _swapping && _swapPickup != null ? _swapPickup.Relic : null);
            ShowTags();
            ShowSwap(selected);

            if (discardButton != null)
                discardButton.interactable = !_swapping && selected != null;
        }

        private void ShowDetail(RelicSo relic)
        {
            if (detailRoot != null)
                detailRoot.SetActive(relic != null);

            if (relic == null)
                return;

            if (detailIcon != null)
            {
                detailIcon.sprite = relic != null ? relic.Icon : null;
                detailIcon.enabled = detailIcon.sprite != null;
            }

            if (detailName != null)
                detailName.text = RelicText.Name(relic);

            if (detailText != null)
                detailText.text = RelicText.Describe(relic);
        }

        private void ShowTags()
        {
            _tags.Clear();
            foreach (RelicTagSo tag in _inventory.TagCounts.Keys)
            {
                if (tag != null)
                    _tags.Add(tag);
            }

            _tags.Sort((a, b) =>
            {
                int active = IsActive(b).CompareTo(IsActive(a));
                return active != 0 ? active : CountOf(b).CompareTo(CountOf(a));
            });

            for (int i = 0; i < tagWidgets.Count; i++)
            {
                if (tagWidgets[i] == null)
                    continue;

                if (i < _tags.Count)
                    tagWidgets[i].Show(_tags[i], CountOf(_tags[i]), IsActive(_tags[i]));
                else
                    tagWidgets[i].Hide();
            }
        }

        private bool IsActive(RelicTagSo tag) => _inventory.GetActiveTier(tag) != null;

        private int CountOf(RelicTagSo tag) =>
            _inventory.TagCounts.TryGetValue(tag, out int count) ? count : 0;

        private void ShowSwap(RelicSo selected)
        {
            if (swapBar != null)
                swapBar.SetActive(_swapping);

            if (!_swapping)
                return;

            if (swapTitle != null)
            {
                string incoming = _swapPickup != null ? RelicText.Name(_swapPickup.Relic) : string.Empty;
                swapTitle.text = selected != null
                    ? $"{RelicText.Name(selected)}  버리고 {incoming} 획득"
                    : $"칸이 가득 찼습니다 버릴 유물을 고르세요\n새 유물: {incoming}";
            }

            if (confirmButton != null)
                confirmButton.interactable = selected != null;
        }
    }
}
