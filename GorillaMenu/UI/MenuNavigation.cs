using System;
using System.Collections.Generic;
using GorillaMenu.Features;

namespace GorillaMenu.UI
{
    internal enum MenuPage { Category, Home, Options, Confirm }

    internal sealed class MenuNavigation
    {
        public const int Rows = 6;
        private readonly List<MenuItem>[] categories = { new List<MenuItem>(), new List<MenuItem>(), new List<MenuItem>() };
        private int returnPage;
        private MenuPage returnView;
        private int visiblePage;

        public MenuNavigation(IReadOnlyList<MenuItem> items)
        {
            foreach (var item in items)
                categories[(int)item.Category].Add(item);
        }

        public Category Category { get; private set; }
        public MenuPage Page { get; private set; }
        public MenuItem Selected { get; private set; }
        public int Index => visiblePage;
        public int First => Index * Rows;
        public int Pages
        {
            get
            {
                int count = Page == MenuPage.Category ? categories[(int)Category].Count
                    : Page == MenuPage.Options ? Selected.Options.Length : 0;
                return Math.Max(1, (count + Rows - 1) / Rows);
            }
        }

        public MenuItem ItemAt(int row)
        {
            var items = categories[(int)Category];
            int index = First + row;
            return index < items.Count ? items[index] : null;
        }

        public void Home()
        {
            Page = MenuPage.Home;
            visiblePage = 0;
            Selected = null;
        }

        public void GoTo(Category category)
        {
            Category = category;
            Page = MenuPage.Category;
            visiblePage = 0;
            Selected = null;
        }

        public void CycleCategory(int direction)
        {
            if (Page == MenuPage.Category || Page == MenuPage.Home)
            {
                int current = Page == MenuPage.Home ? direction > 0 ? -1 : categories.Length : (int)Category;
                GoTo((Category)((current + direction + categories.Length) % categories.Length));
            }
        }

        public bool MovePage(int direction)
        {
            int target = Math.Max(0, Math.Min(visiblePage + direction, Pages - 1));
            if (target == visiblePage)
                return false;

            visiblePage = target;
            return true;
        }

        public void OpenOptions(MenuItem item)
        {
            OpenOverlay(MenuPage.Options);
            Selected = item;
            visiblePage = Math.Max(0, item.Selection()) / Rows;
        }

        public void ConfirmReset() => OpenOverlay(MenuPage.Confirm);

        public void Back()
        {
            if (Page != MenuPage.Options && Page != MenuPage.Confirm)
                return;

            Page = returnView;
            visiblePage = returnPage;
            Selected = null;
        }

        private void OpenOverlay(MenuPage page)
        {
            returnView = Page;
            returnPage = visiblePage;
            Page = page;
            visiblePage = 0;
        }
    }
}
