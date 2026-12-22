using System;
using System.Collections.Generic;
using GorillaMenu.Features;
using UnityEngine;
using UnityEngine.UI;

namespace GorillaMenu.UI
{
    internal sealed class MenuView
    {
        public const float Width = 880f;
        public const float Height = 850f;
        private static readonly string[] CategoryNames = { "Basic Movement & Physics", "Basic Utility & Visuals", "Settings" };
        private readonly List<MenuControl> controls = new List<MenuControl>();
        private readonly FeatureRow[] rows = new FeatureRow[MenuNavigation.Rows];
        private readonly Text section;
        private readonly Text message;
        private readonly Text progress;
        private readonly Image cursor;
        private readonly MenuControl previousCategory;
        private readonly MenuControl nextCategory;
        private readonly MenuControl prev;
        private readonly MenuControl next;
        private readonly MenuControl home;
        private readonly MenuControl cancel;

        public MenuView(RectTransform root, MenuStyle style, Action<int> turnPage, Action reset)
        {
            Root = root;
            var disconnectFrame = style.PlateFrame(root, "Disconnect switch housing", 282, 10, 316, 78, MenuStyle.Pink);
            var disconnect = Add(style, disconnectFrame, "DISCONNECT", 7, 7, 302, 64, 23);
            MenuStyle.Position(disconnect.Label.rectTransform, 0, 4, 302, 30);
            style.Label(disconnect.Root, "UNAVAILABLE", 6, 34, 290, 22, 15, MenuStyle.Muted,
                FontStyle.Bold, TextAnchor.MiddleCenter);

            var plate = style.PlateFrame(root, "Wrist plate", 103, 103, 674, 657, MenuStyle.Cyan);
            style.Block(plate, "Header stripe left", 27, 32, 63, 3, MenuStyle.Pink);
            style.Block(plate, "Header stripe right", 584, 32, 63, 3, MenuStyle.Pink);
            var title = style.Label(plate, "<color=#F77FCD>GORILLA</color> <color=#CDA2FF>MENU</color>",
                103, 14, 468, 56, 43, MenuStyle.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            title.supportRichText = true;
            section = style.Label(plate, "", 26, 68, 622, 36, 29, MenuStyle.Text, FontStyle.Bold, TextAnchor.MiddleCenter);
            style.Block(plate, "Header rule", 21, 113, 632, 2, MenuStyle.Pink);
            style.Block(plate, "Session strip", 24, 123, 626, 35, MenuStyle.Inset);
            style.Label(plate, "SESSION UNVERIFIED   /   GAMEPLAY LOCKED", 25, 124, 624, 33, 18, MenuStyle.Warning,
                FontStyle.Bold, TextAnchor.MiddleCenter);

            for (int i = 0; i < rows.Length; i++)
            {
                rows[i] = new FeatureRow(style, plate, 171 + i * 65);
                controls.Add(rows[i].Control);
            }

            style.Block(plate, "Footer rule", 21, 565, 632, 2, MenuStyle.Pink);
            prev = Add(style, plate, "PREV", 25, 578, 121, 40, 17);
            next = Add(style, plate, "NEXT", 528, 578, 121, 40, 17);
            cancel = Add(style, plate, "BACK", 276, 578, 122, 40, 17);
            progress = style.Label(plate, "", 151, 578, 372, 40, 19, MenuStyle.Purple, FontStyle.Bold, TextAnchor.MiddleCenter);
            message = style.Label(plate, "", 20, 619, 634, 28, 15, MenuStyle.Muted, FontStyle.Normal, TextAnchor.MiddleCenter);

            var leftWing = style.PlateFrame(root, "Left navigation wing", 9, 311, 83, 235, MenuStyle.Cyan);
            var rightWing = style.PlateFrame(root, "Right navigation wing", 787, 311, 83, 235, MenuStyle.Cyan);
            previousCategory = Add(style, leftWing, "‹", 8, 8, 67, 219, 53, MenuStyle.Cyan);
            nextCategory = Add(style, rightWing, "›", 8, 8, 67, 219, 53, MenuStyle.Cyan);
            var homeFrame = style.PlateFrame(root, "Home switch housing", 309, 778, 262, 65, MenuStyle.Cyan);
            home = Add(style, homeFrame, "HOME", 7, 7, 248, 51, 25);

            cursor = style.Block(root, "Pointer reticle", 0, 0, 18, 18, MenuStyle.Cyan);
            cursor.sprite = style.Pointer;
            cursor.enabled = false;
            TurnPage = turnPage;
            Confirm = reset;
        }

        public RectTransform Root { get; }
        private Action<int> TurnPage { get; }
        private Action Confirm { get; }

        public void Render(MenuNavigation nav)
        {
            bool overlay = nav.Page == MenuPage.Confirm || nav.Page == MenuPage.Options;
            previousCategory.Click = overlay ? null : () => nav.CycleCategory(-1);
            nextCategory.Click = overlay ? null : () => nav.CycleCategory(1);
            home.Click = nav.Home;
            prev.Root.gameObject.SetActive(nav.Pages > 1);
            next.Root.gameObject.SetActive(nav.Pages > 1);
            prev.Click = nav.Index > 0 ? () => TurnPage(-1) : null;
            next.Click = nav.Index + 1 < nav.Pages ? () => TurnPage(1) : null;
            cancel.Root.gameObject.SetActive(overlay);
            cancel.Click = nav.Back;
            progress.text = nav.Page == MenuPage.Category ? $"{nav.Index + 1} / {nav.Pages}" : "";
            for (int i = 0; i < rows.Length; i++)
            {
                switch (nav.Page)
                {
                    case MenuPage.Home:
                        section.text = "Choose a Category";
                        if (i < CategoryNames.Length)
                        {
                            Category selected = (Category)i;
                            rows[i].Action(CategoryNames[i], "", "OPEN", () => nav.GoTo(selected));
                        }
                        else
                            rows[i].Hide();
                        break;
                    case MenuPage.Options:
                        section.text = nav.Selected.Name;
                        BindOption(rows[i], nav, nav.First + i);
                        break;
                    case MenuPage.Confirm:
                        section.text = "Reset Settings";
                        if (i == 0)
                            rows[i].Action("Restore Defaults", "Turns off local camera and lighting effects.", "RESET", Confirm);
                        else if (i == 1)
                            rows[i].Action("Keep Settings", "", "CANCEL", nav.Back);
                        else
                            rows[i].Hide();
                        break;
                    default:
                        section.text = CategoryNames[(int)nav.Category];
                        rows[i].Bind(nav.ItemAt(i), nav.OpenOptions);
                        break;
                }
            }

            foreach (var control in controls)
                control.Paint(false, false);
        }

        public void UpdateValues()
        {
            foreach (var row in rows)
                row.UpdateValue();
        }

        public void Status(string value)
        {
            if (message.text != value)
                message.text = value;
        }

        public MenuControl Hit(Vector2 local)
        {
            foreach (var control in controls)
                if (control.Contains(Root, local))
                    return control;
            return null;
        }

        public void PlacePointer(bool visible, Vector2 local, bool overControl)
        {
            cursor.enabled = visible;
            if (!visible)
                return;

            float size = overControl ? 18f : 13f;
            cursor.color = overControl ? MenuStyle.Cyan : MenuStyle.Text;
            MenuStyle.Position(cursor.rectTransform, local.x + Width * 0.5f - size * 0.5f,
                Height * 0.5f - local.y - size * 0.5f, size, size);
        }

        private static void BindOption(FeatureRow row, MenuNavigation nav, int index)
        {
            var item = nav.Selected;
            if (index >= item.Options.Length)
            {
                row.Hide();
                return;
            }

            bool selected = item.Selection() == index;
            row.Action(item.Options[index], "", selected ? "SELECTED" : "APPLY", () =>
            {
                item.Choose(index);
                nav.Back();
            }, selected);
        }

        private MenuControl Add(MenuStyle style, Transform parent, string name, float x, float y, float w, float h, int size,
            Color? accent = null)
        {
            var result = new MenuControl(style, parent, name, x, y, w, h, size, accent);
            controls.Add(result);
            return result;
        }

        private sealed class FeatureRow
        {
            private const float TrackWidth = 182f;
            private readonly Text title;
            private readonly Text description;
            private readonly RectTransform slider;
            private readonly Image fill;
            private MenuItem current;

            public FeatureRow(MenuStyle style, Transform parent, float y)
            {
                Control = new MenuControl(style, parent, "", 25, y, 624, 59, 19);
                title = style.Label(Control.Root, "", 14, 3, 397, 29, 24, MenuStyle.Text, FontStyle.Bold);
                description = style.Label(Control.Root, "", 14, 29, 397, 28, 16, MenuStyle.Muted);
                style.Block(Control.Root, "Value divider", 414, 7, 2, 45, MenuStyle.Rim);
                slider = style.Rect(Control.Root, "Slider target", 426, 2, TrackWidth, 55);
                style.Block(slider, "Slider track", 0, 40, TrackWidth, 3, MenuStyle.Rim);
                fill = style.Block(slider, "Slider fill", 0, 40, 0, 3, MenuStyle.Cyan);
                Control.DragArea = slider;
            }

            public MenuControl Control { get; }

            public void Bind(MenuItem item, Action<MenuItem> open)
            {
                if (item == null)
                {
                    Hide();
                    return;
                }

                current = item;
                Action click = item.Kind switch
                {
                    ControlKind.Choice => () => open(item),
                    ControlKind.Action or ControlKind.Toggle => item.Run,
                    _ => null
                };
                Set(item.Name, item.Description, item.ActionLabel, click, item.Kind == ControlKind.Slider ? item.Change : null);
                UpdateValue();
            }

            public void Action(string name, string detail, string label, Action click, bool selected = false)
            {
                current = null;
                Set(name, detail, label, click, null, selected);
            }

            public void Hide()
            {
                current = null;
                Control.Root.gameObject.SetActive(false);
            }

            public void UpdateValue()
            {
                if (current == null)
                    return;

                string value;
                switch (current.Kind)
                {
                    case ControlKind.Slider:
                        value = current.Display();
                        MenuStyle.Position(fill.rectTransform, 0f, 40f, TrackWidth * current.Value(), 3f);
                        break;
                    case ControlKind.Toggle:
                        bool selected = current.Value() > 0f;
                        if (Control.Selected != selected)
                        {
                            Control.Selected = selected;
                            Control.Paint(false, false);
                        }
                        value = selected ? "ON" : "OFF";
                        break;
                    case ControlKind.Choice:
                        value = current.Options[current.Selection()] + "  ›";
                        break;
                    case ControlKind.Information:
                        value = current.Display();
                        break;
                    case ControlKind.Unavailable:
                        value = "UNAVAILABLE";
                        break;
                    default:
                        value = current.ActionLabel;
                        break;
                }

                if (Control.Label.text != value)
                    Control.Label.text = value;
            }

            private void Set(string name, string detail, string value, Action click, Action<float> drag, bool selected = false)
            {
                Control.Root.gameObject.SetActive(true);
                slider.gameObject.SetActive(drag != null);
                Control.Click = click;
                Control.Drag = drag;
                Control.Selected = selected;
                title.text = name;
                description.text = detail;
                Control.Label.text = value;
                MenuStyle.Position(Control.Label.rectTransform, 422, 0, 194, drag != null ? 35 : 59);
            }
        }
    }
}
