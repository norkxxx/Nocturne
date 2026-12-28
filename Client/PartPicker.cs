using System;
using System.Collections.Generic;
using EFT.UI;
using EFT.UI.WeaponModding;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Nocturne
{
    public partial class Plugin
    {
        PartPicker picker;

        void PickerHooks()
        {
            Hook(typeof(DropDownMenu), "Show", nameof(ClosePartList));
            Hook(typeof(DropDownMenu), "Show", nameof(OpenPartList), true);
            Hook(typeof(DropDownMenu), "Close", nameof(ClosePartList));
            Hook(typeof(DropDownMenu), "UpdatePosition", nameof(PositionPartList));
            Hook(typeof(WeaponPreview), "Zoom", nameof(AllowPreviewZoom));
        }

        static void OpenPartList(DropDownMenu __instance, ModdingScreenSlotView __1,
                                 RectTransform ____itemsContainer, RectTransform ____noneItemContainer)
        {
            if (!Ready || !app.InBuilder || !__instance || !____itemsContainer || !__1) return;
            try {
                var screen = app.editor;
                if (!ReferenceEquals(__1.GetComponentInParent<EditBuildScreen>(), screen) &&
                    !ReferenceEquals(AccessTools.Field(typeof(EditBuildScreen), "_menu")?.GetValue(screen), __instance))
                    return;
                app.ReleasePicker();
                app.picker = new PartPicker(__instance, __1, ____itemsContainer, ____noneItemContainer, Russian);
                // Wait for Show and any other UI postfixes to finish. LateUpdate runs before drawing.
            } catch (Exception e) { app.PickerError(e); }
        }

        static void ClosePartList(DropDownMenu __instance)
        {
            if (app && ReferenceEquals(app.picker?.Menu, __instance)) app.ReleasePicker();
        }
        static bool PositionPartList(DropDownMenu __instance) =>
            !app || app.picker == null || !app.picker.Mounted || !ReferenceEquals(app.picker.Menu, __instance);
        static bool AllowPreviewZoom(WeaponPreview __instance)
        {
            if (!Ready || app.picker == null || !app.InBuilder || Input.mouseScrollDelta.y == 0 || !app.picker.Hovered) return true;
            return !ReferenceEquals(__instance.GetComponentInParent<EditBuildScreen>(), app.editor) &&
                   !ReferenceEquals(AccessTools.Field(typeof(EditBuildScreen), "_weaponPreview")?.GetValue(app.editor), __instance);
        }
        partial void DisablePicker() => ReleasePicker();
        partial void ReleasePicker()
        {
            var old = picker;
            picker = null;
            try { old?.Dispose(); }
            catch(Exception e) { Logger.LogWarning("Twisted / restore dropdown " + e); }
        }
        void PickerError(Exception e)
        {
            ReleasePicker();
            Logger.LogWarning("Twisted / using original dropdown " + e);
        }
        void TickPicker()
        {
            if (picker == null) return;
            try {
                if (!InBuilder || !picker.Tick()) ReleasePicker();
            } catch(Exception e) { PickerError(e); }
        }
    }

    // Only decorate the open EFT menu. EFT owns every item view, its listeners, hover
    // comparison, selection and disposal. No duplicate views or changes to item data.
    internal sealed class PartPicker : IDisposable
    {
        internal readonly DropDownMenu Menu;
        readonly RectTransform root, slot, items, empty;
        readonly Canvas canvas;
        readonly List<Behaviour> paused = new List<Behaviour>();
        readonly List<Placement> cells = new List<Placement>();
        Placement menuHome, itemHome, emptyHome;
        RectTransform panel, clip;
        Scrollbar bar;
        Text range, noResults;
        InputField search;
        Button clear;
        readonly bool russian;
        PartWindow original, layout;
        string query = "";
        string[] names;
        int[] positions;
        int beforeSearch;
        bool filtering, dirty;
        int row, children = -1;
        float remainder;
        Vector2 size;
        bool hasEmpty;
        internal bool Mounted => panel;
        Camera Camera => canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        internal bool Hovered => layout.LastRow > 0 && panel && canvas && panel.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(panel, Input.mousePosition, Camera);

        internal PartPicker(DropDownMenu menu, ModdingScreenSlotView view, RectTransform list, RectTransform none, bool ru)
        {
            russian = ru;
            Menu = menu;
            root = menu.transform as RectTransform;
            slot = view.transform as RectTransform;
            items = list;
            empty = none;
            var parent = root.GetComponentInParent<Canvas>();
            canvas = parent ? parent.rootCanvas : null;
        }

        // Keep child coordinates and sibling order intact for pooled views and vanilla reuse.
        readonly struct Placement
        {
            internal readonly RectTransform Target;
            readonly Transform parent;
            readonly int index;
            readonly Vector2 min, max, pivot, delta;
            readonly Vector3 position, scale;
            internal Placement(RectTransform t)
            {
                Target = t; parent = t.parent; index = t.GetSiblingIndex();
                min = t.anchorMin; max = t.anchorMax; pivot = t.pivot; delta = t.sizeDelta;
                position = t.anchoredPosition3D; scale = t.localScale;
            }
            internal void Restore(Transform temporary = null)
            {
                var t = Target;
                if (!t || !parent) return;
                if (temporary && t.parent == temporary) {
                    t.SetParent(parent, false);
                    t.SetSiblingIndex(index);
                }
                if (t.parent != parent) return; // EFT already returned this view to its pool
                t.anchorMin = min; t.anchorMax = max; t.pivot = pivot;
                t.sizeDelta = delta; t.anchoredPosition3D = position; t.localScale = scale;
            }
            internal int Index => index;
            internal void Show(bool visible)
            {
                if (!Target || Target.parent != parent) return;
                // Keep pooled views enabled. Hidden cells also sit outside the raycast mask.
                Target.localScale = visible ? scale : new Vector3(0,0,0);
            }
        }

        void PauseLayout(RectTransform t)
        {
            foreach (var b in t.GetComponents<Behaviour>()) {
                if (!(b is ILayoutController) || !b.enabled) continue;
                paused.Add(b);
                b.enabled = false;
            }
        }

        static void Box(RectTransform t, float x, float y, float width, float height)
        {
            t.anchorMin = t.anchorMax = new Vector2(0, 1);
            // Keep item pivots, which EFT uses for its own hover and drag handlers.
            t.sizeDelta = new Vector2(width, height);
            t.anchoredPosition3D = new Vector3(x + t.pivot.x * width, -y - (1 - t.pivot.y) * height, 0);
        }
        static RectTransform Child(RectTransform parent, string name)
        {
            var go = new GameObject("NOC " + name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var t = (RectTransform)go.transform;
            t.SetParent(parent, false);
            return t;
        }
        static Image Fill(RectTransform t, Color color, bool input = true)
        {
            var image = t.gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = input;
            return image;
        }
        static void Stretch(RectTransform box)
        {
            box.anchorMin = Vector2.zero; box.anchorMax = Vector2.one;
            box.offsetMin = box.offsetMax = Vector2.zero;
        }
        void Mount()
        {
            menuHome = new Placement(root);
            itemHome = new Placement(items);
            if (empty) emptyHome = new Placement(empty);
            panel = Child(root, "parts");
            PauseLayout(root);
            PauseLayout(items);
            Fill(panel, new Color(.038f,.054f,.062f,.96f));
            clip = Child(panel, "viewport");
            clip.gameObject.AddComponent<RectMask2D>();
            items.SetParent(clip, false);
            items.localScale = Vector3.one;
            if (hasEmpty) {
                empty.SetParent(panel, false);
                empty.localScale = Vector3.one;
            }
            var rail = Child(panel, "track");
            Fill(rail, new Color(.19f,.22f,.23f,.94f));
            var handle = Child(rail, "thumb");
            Stretch(handle);
            var grip = Fill(handle, new Color(.77f,.76f,.67f,1));
            bar = rail.gameObject.AddComponent<Scrollbar>();
            bar.navigation = new Navigation {mode = Navigation.Mode.None};
            bar.targetGraphic = grip; bar.direction = Scrollbar.Direction.TopToBottom;
            bar.handleRect = handle;
            bar.onValueChanged.AddListener(Drag);
            BuildSearch();
        }

        static Text Caption(RectTransform parent, string name, Font font, int pixels, TextAnchor align)
        {
            var t = Child(parent, name);
            var label = t.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = pixels;
            label.alignment = align;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.color = new Color(.86f,.86f,.82f,1);
            return label;
        }

        void BuildSearch()
        {
            Font font;
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch (ArgumentException) { return; }
            if (!font) return;
            var w = original;
            bool stacked = hasEmpty && w.Header > w.StepY + .5f;
            float left = PartWindow.Pad + (hasEmpty && !stacked ? w.StepX + 4 : 0);
            float top = PartWindow.Pad + (stacked ? w.StepY : 0);
            float width = w.Width - left - PartWindow.Pad;
            float height = w.CellHeight;
            float line = height >= 50 ? 23 : 0;
            float box = Math.Min(37, height - line);
            if (width < 45 || box < 16) return;
            if (line > 0 && width >= 112) {
                range = Caption(panel, "range", font, 14, TextAnchor.MiddleRight);
                Box((RectTransform)range.transform, left, top, width - 3, line);
                if (width >= 280) {
                    var title = Caption(panel, "title", font, 13, TextAnchor.MiddleLeft);
                    title.text = russian ? "ПОИСК ДЕТАЛЕЙ" : "PART SEARCH";
                    title.color = new Color(.72f,.7f,.58f,1);
                    Box((RectTransform)title.transform, left + 2, top, width - 150, line);
                }
            }
            float y = top + height - box;
            float button = Math.Min(box, width * .28f);
            var area = Child(panel, "query");
            Box(area, left, y, width, box);
            var back = Fill(area, new Color(.15f,.18f,.19f,1));
            var text = Caption(area, "input", font, 16, TextAnchor.MiddleLeft);
            var hint = Caption(area, "placeholder", font, 15, TextAnchor.MiddleLeft);
            hint.text = russian ? "Название детали…" : "Part name…";
            hint.color = new Color(.66f,.69f,.68f,1);
            Box((RectTransform)text.transform, 8, 0, width - button - 12, box);
            Box((RectTransform)hint.transform, 8, 0, width - button - 12, box);
            search = area.gameObject.AddComponent<InputField>();
            search.navigation = new Navigation {mode = Navigation.Mode.None};
            search.targetGraphic = back;
            search.textComponent = text;
            search.placeholder = hint;
            search.characterLimit = 96;
            search.lineType = InputField.LineType.SingleLine;
            search.SetTextWithoutNotify(query);
            search.onValueChanged.AddListener(ChangeQuery);

            var reset = Child(panel, "clear");
            Box(reset, left + width - button, y, button, box);
            var image = Fill(reset, new Color(.23f,.26f,.26f,1));
            var cross = Caption(reset, "cross", font, 22, TextAnchor.MiddleCenter);
            cross.text = "×";
            Stretch((RectTransform)cross.transform);
            clear = reset.gameObject.AddComponent<Button>();
            clear.navigation = new Navigation {mode = Navigation.Mode.None};
            clear.targetGraphic = image;
            clear.onClick.AddListener(ClearQuery);
            noResults = Caption(panel, "empty results", font, 16, TextAnchor.MiddleCenter);
            noResults.text = russian ? "Ничего не найдено" : "No matches";
            Box((RectTransform)noResults.transform, PartWindow.Pad, PartWindow.Pad + w.Header, w.GridWidth, w.GridHeight);
        }

        void ClearQuery()
        {
            if (!search) return;
            search.text = "";
            search.ActivateInputField();
        }

        void ChangeQuery(string value)
        {
            if (!Mounted) return;
            query = value ?? "";
            dirty = true; // once per frame, outside the input event
        }

        bool Geometry(out Vector2 screen, out Vector2 origin, out Vector2 point)
        {
            screen = origin = point = default;
            var parent = root.parent as RectTransform;
            if (!parent || root.localScale.x <= 0 || root.localScale.y <= 0) return false;
            var camera = Camera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(0, Screen.height), camera, out origin) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, new Vector2(Screen.width, 0), camera, out var end))
                return false;
            var scale = root.localScale;
            screen = new Vector2((end.x - origin.x) / scale.x, (origin.y - end.y) / scale.y);
            var anchor = parent.InverseTransformPoint(slot.TransformPoint(slot.rect.center));
            point = new Vector2((anchor.x - origin.x) / scale.x, (origin.y - anchor.y) / scale.y);
            return screen.x >= 100 && screen.y >= 120;
        }

        internal bool Tick()
        {
            if (!Menu || !slot || !root || !canvas || !items || !root.gameObject.activeInHierarchy ||
                items == root || items == empty || !items.IsChildOf(root) ||
                (empty && (empty == root || empty.IsChildOf(items) || !empty.IsChildOf(root)))) return false;
            if (!Geometry(out var screen, out var origin, out var anchor)) return false;
            bool showEmpty = empty && empty.gameObject.activeInHierarchy && empty.childCount > 0;
            if (children != items.childCount || size != screen || showEmpty != hasEmpty) {
                int first = Mounted ? layout.First(row) : 0;
                Unmount();
                size = screen;
                hasEmpty = showEmpty;
                children = items.childCount;
                if (children == 0) return true;
                var grid = items.GetComponent<GridLayoutGroup>();
                var cell = grid ? grid.cellSize : new Vector2(66,66);
                if (cell.x < 32 || cell.x > 128 || cell.y < 32 || cell.y > 128) cell = new Vector2(66,66);
                for (int i = 0; i < children; ++i) {
                    var t = items.GetChild(i) as RectTransform;
                    if (t && t.gameObject.activeSelf) cells.Add(new Placement(t));
                }
                if (cells.Count == 0) { children = -1; return true; }
                original = layout = new PartWindow(cells.Count, screen.x, screen.y, anchor.x, anchor.y, cell.x, cell.y, hasEmpty);
                if (cells.Count <= layout.Columns) { cells.Clear(); return true; }
                Mount();
                Arrange(first);
            }
            if (!Mounted) return true;
            if (dirty) ApplySearch(false, 0);
            var scale = root.localScale;
            var p = new Vector3(origin.x + (layout.Left + root.pivot.x * layout.Width) * scale.x,
                origin.y - (layout.Top + (1 - root.pivot.y) * layout.Height) * scale.y, root.localPosition.z);
            if (root.localPosition != p) root.localPosition = p;
            if (layout.LastRow > 0 && Input.mouseScrollDelta.y != 0 && Hovered) {
                var next = layout.Wheel(row, Input.mouseScrollDelta.y, ref remainder);
                if (next != row) Jump(next);
            } else if (Input.mouseScrollDelta.y != 0) remainder = 0;
            return true;
        }

        void Arrange(int first)
        {
            var w = layout;
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w.Width);
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, w.Height);
            Stretch(panel);
            if (hasEmpty) Box(empty, PartWindow.Pad, PartWindow.Pad, w.CellWidth, w.CellHeight);
            Box(clip, PartWindow.Pad, PartWindow.Pad + w.Header, w.GridWidth, w.GridHeight);
            names = new string[cells.Count];
            positions = new int[cells.Count];
            ApplySearch(true, first);
        }

        void ApplySearch(bool initial, int first)
        {
            dirty = false;
            var terms = PartSearch.Terms(search ? query : "");
            bool active = terms.Length > 0;
            if (!initial) {
                if (!filtering && active) beforeSearch = layout.First(row);
                first = !active && filtering ? beforeSearch : active ? 0 : layout.First(row);
            }
            filtering = active;
            remainder = 0;
            int hits = 0;
            for (int i = 0; i < cells.Count; i++) {
                var cell = cells[i];
                if (!cell.Target || cell.Target.parent != items) continue;
                if (active && names[i] == null) {
                    try { names[i] = PartSearch.Read(cell.Target); }
                    catch (Exception) { names[i] = ""; }
                }
                int at = !active || PartSearch.Matches(names[i], terms) ? hits++ : -1;
                if (!initial && positions[i] == at) continue;
                positions[i] = at;
                cell.Show(at >= 0);
                float x = at < 0 ? -2 * original.StepX : (at % original.Columns) * original.StepX;
                float y = at < 0 ? 0 : (at / original.Columns) * original.StepY;
                Box(cell.Target, x, y, original.CellWidth, original.CellHeight);
            }
            layout = new PartWindow(original, hits);
            var w = layout;
            if (noResults) noResults.gameObject.SetActive(hits == 0);
            if (clear) clear.gameObject.SetActive(query.Length > 0);
            bar.gameObject.SetActive(w.LastRow > 0);
            if (w.LastRow > 0) {
                Box((RectTransform)bar.transform, w.GridWidth + PartWindow.Pad + 6, PartWindow.Pad + w.Header,
                    PartWindow.Rail - 6, w.GridHeight);
                bar.size = Math.Min(.85f, Math.Max(24 / w.GridHeight, (float)w.VisibleRows / w.Rows));
            }
            Jump(w.Reflow(first));
        }

        void Drag(float value)
        {
            if (!Mounted) return;
            remainder = 0;
            Jump(layout.FromThumb(value));
        }
        void Jump(int next)
        {
            var w = layout;
            row = w.Clamp(next);
            Box(items, 0, -row * w.StepY, w.GridWidth, Math.Max(1,w.Rows) * w.StepY - PartWindow.Gap);
            bar.SetValueWithoutNotify(w.Thumb(row));
            if (range) range.text = w.Count == 0 ? "0  /  " + original.Count : (w.First(row) + 1) + " – " + w.End(row) + "  /  " + w.Count;
        }

        void Unmount()
        {
            if (search) {
                search.onValueChanged.RemoveListener(ChangeQuery);
                search.DeactivateInputField();
            }
            if (clear) clear.onClick.RemoveListener(ClearQuery);
            if (bar) bar.onValueChanged.RemoveListener(Drag);
            if (panel) {
                // Both containers can share a parent. Restore in original sibling order.
                if (hasEmpty && emptyHome.Index < itemHome.Index) emptyHome.Restore(panel);
                itemHome.Restore(clip);
                if (hasEmpty && emptyHome.Index >= itemHome.Index) emptyHome.Restore(panel);
                foreach (var cell in cells) cell.Restore();
                menuHome.Restore();
                panel.gameObject.SetActive(false);
                panel.SetParent(null, false);
                UnityEngine.Object.Destroy(panel.gameObject);
            }
            foreach (var b in paused) if (b) b.enabled = true;
            cells.Clear(); paused.Clear();
            panel = clip = null; range = noResults = null; bar = null;
            search = null; clear = null; names = null; positions = null; dirty = false;
            row = 0; remainder = 0;
        }
        public void Dispose() => Unmount();
    }
}
