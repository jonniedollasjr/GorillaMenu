using System;

namespace GorillaMenu.Features
{
    internal enum Category { Movement, Utility, Settings }
    internal enum ControlKind { Action, Toggle, Slider, Choice, Information, Unavailable }

    internal sealed class MenuItem
    {
        public MenuItem(Category category, string name, string description, ControlKind kind)
        {
            Category = category;
            Name = name;
            Description = description;
            Kind = kind;
        }

        public Category Category { get; }
        public string Name { get; }
        public string Description { get; }
        public ControlKind Kind { get; }
        public string ActionLabel { get; set; } = "APPLY";
        public Action Run { get; set; }
        public Func<float> Value { get; set; }
        public Action<float> Change { get; set; }
        public Func<string> Display { get; set; }
        public string[] Options { get; set; }
        public Func<int> Selection { get; set; }
        public Action<int> Choose { get; set; }
    }
}
