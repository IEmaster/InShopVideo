using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace InShopVideo
{
    internal sealed class FloatingLauncher : IDisposable
    {
        private GameObject root;
        private RectTransform rect;
        private Canvas canvas;
        private TextMeshProUGUI caption;
        internal bool Dragging;
        internal int LastDragFrame = -1;
        internal bool Alive { get { return root != null; } }
        private Camera Camera { get { return canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null; } }
        internal void Build()
        {
            var parent = CustomUIManager.Instance.GetLayerRoot("");
            root = UnityEngine.Object.Instantiate(CustomUIManager.Instance.GetPrefab(CustomUIManager.ElementKind.Button, false), parent, false);
            root.name = "InShopVideoFloating";
            rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(92, 40);
            var layout = root.GetComponent<LayoutElement>(); if (layout != null) layout.ignoreLayout = true;
            canvas = root.GetComponentInParent<Canvas>();
            rect.anchoredPosition = Runtime.LauncherPositionSaved.Value ? new Vector2(Runtime.LauncherX.Value, Runtime.LauncherY.Value) : new Vector2(parent.rect.width / 2 - 66, 100);
            caption = root.GetComponentInChildren<TextMeshProUGUI>(true);
            foreach (var localizer in root.GetComponentsInChildren<TMPLocalizer>(true)) localizer.enabled = false;
            foreach (var localizer in root.GetComponentsInChildren<UnityEngine.Localization.Components.LocalizeStringEvent>(true)) localizer.enabled = false;
            var button = root.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                if (!Dragging && LastDragFrame != Time.frameCount) Runtime.Toggle();
            });
            root.AddComponent<FloatingDrag>().Owner = this;
            root.SetActive(true); Tick();
        }
        internal bool Contains(Vector2 point) { return Alive && RectTransformUtility.RectangleContainsScreenPoint(rect, point, Camera); }
        internal void Tick()
        {
            if (!Alive) return;
            rect.SetAsLastSibling(); Clamp();
            string value = Runtime.View != null && Runtime.View.Visible ? Runtime.T("收起", "收起", "Hide") : Runtime.T("摸鱼", "摸魚", "Video");
            if (caption != null && caption.text != value) { ScriptFontSwap.Apply(caption, value); caption.text = value; }
        }
        internal void Move(Vector2 delta) { rect.anchoredPosition += delta / Math.Max(0.01f, canvas == null ? 1 : canvas.scaleFactor); Clamp(); }
        private void Clamp()
        {
            var parent = rect.parent as RectTransform; if (parent == null) return;
            var position = rect.anchoredPosition;
            float x = Math.Max(0, (parent.rect.width - rect.rect.width) / 2 - 6), y = Math.Max(0, (parent.rect.height - rect.rect.height) / 2 - 6);
            rect.anchoredPosition = new Vector2(Mathf.Clamp(position.x, -x, x), Mathf.Clamp(position.y, -y, y));
        }
        internal void Save() { if (!Alive) return; Runtime.LauncherX.Set(rect.anchoredPosition.x); Runtime.LauncherY.Set(rect.anchoredPosition.y); Runtime.LauncherPositionSaved.Set(true); ModConfig.For(Runtime.Id).Save(); }
        public void Dispose() { if (Alive) { Save(); UnityEngine.Object.Destroy(root); } root = null; }
    }
    public sealed class FloatingDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal FloatingLauncher Owner;
        public void OnBeginDrag(PointerEventData value) { Owner.Dragging = true; value.eligibleForClick = false; }
        public void OnDrag(PointerEventData value) { Owner.Move(value.delta); }
        public void OnEndDrag(PointerEventData value) { Owner.Dragging = false; Owner.LastDragFrame = Time.frameCount; value.eligibleForClick = false; Owner.Save(); }
    }
}
