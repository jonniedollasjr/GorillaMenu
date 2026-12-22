using System;
using System.Linq;
using GorillaMenu.Features;
using GorillaMenu.Input;
using GorillaMenu.UI;
#if LOADER_CONFIG_CHECKS
using System.IO;
using BepInEx.Configuration;
using BepInEx.Logging;
using GorillaMenu.Plugin;
#endif

Check("trigger edges and tracking loss", () =>
{
    var button = new InputLatch();
    button.Sample(true, true);
    Expect(!button.Pressed && !button.Held, "startup hold");
    button.Sample(true, false);
    button.Sample(true, true);
    Expect(button.Pressed && button.Held, "first deliberate press");
    button.Sample(true, true);
    Expect(!button.Pressed && button.Held, "held trigger must not repeat");
    button.Sample(false, false);
    Expect(!button.Released && !button.Held, "tracking loss must not click");
    button.Sample(true, true);
    Expect(!button.Pressed, "reconnect while held");
    button.Sample(true, false);
    button.Sample(true, true);
    button.Sample(true, false);
    Expect(button.Released && !button.Held, "deliberate release");
});

Check("stick dead zone, direction, and repeat", () =>
{
    var scroll = new ScrollInput();
    Expect(scroll.Sample(-1f, 0f) == 0, "held on open");
    Expect(scroll.Sample(0f, 1f) == 0, "center");
    Expect(scroll.Sample(-0.5f, 2f) == 0, "dead zone");
    Expect(scroll.Sample(-1f, 3f) == 1, "down");
    Expect(scroll.Sample(-1f, 3.1f) == 0, "repeat delay");
    Expect(scroll.Sample(-1f, 3.4f) == 1, "repeat");
    Expect(scroll.Sample(1f, 3.5f) == -1, "up");
    scroll.Reset();
    Expect(scroll.Sample(1f, 4f) == 0, "reset rearms from neutral");
});

var movement = new MenuItem(Category.Movement, "Platforms", "Session verification required.", ControlKind.Unavailable);
var camera = new MenuItem(Category.Utility, "First-Person Camera", "", ControlKind.Toggle);
var settings = Enumerable.Range(1, 7).Select(index => new MenuItem(Category.Settings, "Setting " + index, "", ControlKind.Action)).ToArray();
var choice = new MenuItem(Category.Settings, "Select Button", "", ControlKind.Choice)
{
    Options = new[] {"A", "B", "C", "D", "E", "F", "G", "H"},
    Selection = () => 7
};
var items = new[] { movement, camera }.Concat(settings).Append(choice).ToArray();

Check("arrows wrap categories and Home resets pagination", () =>
{
    var nav = new MenuNavigation(items);
    Expect(nav.Category == Category.Movement && nav.ItemAt(0) == movement, "startup on Movement");
    nav.CycleCategory(-1);
    Expect(nav.Category == Category.Settings && nav.Index == 0, "left from first category");
    nav.MovePage(1);
    nav.Home();
    Expect(nav.Page == MenuPage.Home && nav.Index == 0, "home returns to the top level");
    nav.CycleCategory(1);
    Expect(nav.Page == MenuPage.Category && nav.Category == Category.Movement, "right from Home");
    nav.CycleCategory(1);
    Expect(nav.ItemAt(0) == camera, "middle category");
    nav.Home();
    nav.CycleCategory(-1);
    Expect(nav.Category == Category.Settings, "left from Home");
});

Check("feature pagination bounds and category change", () =>
{
    var nav = new MenuNavigation(items);
    nav.GoTo(Category.Settings);
    Expect(nav.Pages == 2 && nav.ItemAt(5) == settings[5], "six physical rows");
    Expect(nav.MovePage(5) && nav.Index == 1 && nav.ItemAt(0) == settings[6], "clamp to final page");
    Expect(nav.ItemAt(1) == choice && nav.ItemAt(2) == null && !nav.MovePage(1), "partial final page");
    nav.CycleCategory(1);
    Expect(nav.Category == Category.Movement && nav.Pages == 1 && nav.Index == 0, "new category starts at first page");
    Expect(!nav.MovePage(-1), "clamp at start");
});

Check("options and reset return to the originating page", () =>
{
    var nav = new MenuNavigation(items);
    nav.GoTo(Category.Settings);
    nav.MovePage(1);
    nav.OpenOptions(choice);
    Expect(nav.Page == MenuPage.Options && nav.Selected == choice && nav.Index == 1, "selected option revealed");
    nav.CycleCategory(1);
    Expect(nav.Category == Category.Settings && nav.Page == MenuPage.Options, "arrows disabled in overlay");
    Expect(nav.MovePage(-1) && nav.First == 0, "previous options");
    nav.Back();
    Expect(nav.Page == MenuPage.Category && nav.Selected == null && nav.Index == 1, "restore list page");
    nav.ConfirmReset();
    Expect(nav.Page == MenuPage.Confirm, "reset requires confirmation");
    nav.Back();
    Expect(nav.Index == 1 && nav.Page == MenuPage.Category, "cancel reset");
});

Check("preset changes retain the original value for restoration", () =>
{
    int value = 12;
    var owned = new OwnedValue<int>(() => value, next => value = next, (a,b) => a == b);
    owned.Apply(8);
    Expect(owned.IsCurrent && value == 8, "apply");
    owned.Apply(5);
    Expect(owned.Original == 12 && value == 5, "retain original after changing active preset");
    owned.Restore();
    Expect(!owned.IsCurrent && value == 12, "restore original");
    value = 17;
    owned.Apply(9);
    owned.Restore();
    Expect(value == 17, "take a fresh baseline after release");
});

Check("cleanup preserves values another system changed", () =>
{
    int color = 82, intensity = 10;
    var ownedColor = new OwnedValue<int>(() => color, next => color = next, (a,b) => a == b);
    var ownedIntensity = new OwnedValue<int>(() => intensity, next => intensity = next, (a,b) => a == b);
    ownedColor.Apply(53);
    ownedIntensity.Apply(4);
    color = 71;
    Expect(!ownedColor.IsCurrent && ownedIntensity.IsCurrent, "change detected per value");
    ownedColor.Restore();
    ownedIntensity.Restore();
    Expect(color == 71 && intensity == 10, "release only owned properties");
    ownedColor.Restore();
    Expect(color == 71, "repeated cleanup is safe");
});

#if LOADER_CONFIG_CHECKS
Check("BepInEx config save, reload, debounce, and reset", () =>
{
    var temporary = Directory.CreateTempSubdirectory("gorilla-config-");
    try
    {
        var path = Path.Combine(temporary.FullName, "plugin.cfg");
        File.WriteAllText(path, "[Movement]\nLaunchSpeed = 3.5\n\n[Interface]\nScale = 1.1\n\n[Input]\nRightSelectButton = 99\n");
        var log = new ManualLogSource("Gorilla Menu checks");
        PluginConfiguration Read() => new PluginConfiguration(new ConfigFile(path, false), log);
        var config = Read();

        Expect(config.Read(config.Scale) == 1.1f, "retain saved interface settings");
        Expect(config.SelectButton.Value == SelectBinding.Trigger, "invalid binding returns to a supported default");
        config.Set(config.SelectButton, SelectBinding.PrimaryButton);
        config.Set(config.FieldOfView, 87f);
        config.Set(config.Period, DayPeriod.Night);
        config.Set(config.Height, 0.13f);
        config.Tick(10f);
        config.Tick(10.25f);
        Expect(Read().Period.Value == DayPeriod.Day, "delay disk write during interaction");
        config.Tick(11f);

        var restored = Read();
        Expect(restored.SelectButton.Value == SelectBinding.PrimaryButton && restored.FieldOfView.Value == 87f
            && restored.Period.Value == DayPeriod.Night && restored.Read(restored.Height) == 0.13f, "persist current settings");
        Expect(File.ReadAllText(path).Contains("LaunchSpeed = 3.5"), "retain old unbound settings");

        restored.Reset();
        Expect(restored.Flush(), "flush on close");
        var reset = Read();
        Expect(reset.SelectButton.Value == SelectBinding.Trigger && reset.Period.Value == DayPeriod.Day
            && reset.FieldOfView.Value == 70f && reset.Scale.Value == 1f, "restore persistent defaults");
        Expect(File.ReadAllText(path).Contains("LaunchSpeed = 3.5"), "reset touches current settings only");

        string fresh = Path.Combine(temporary.FullName, "fresh.cfg");
        _ = new PluginConfiguration(new ConfigFile(fresh, false), log);
        Expect(File.Exists(fresh), "create editable defaults on first start");
    }
    finally
    {
        temporary.Delete(true);
    }
});
#endif

static void Check(string name, Action test)
{
    test();
    Console.WriteLine("PASS " + name);
}

static void Expect(bool condition, string description)
{
    if (!condition)
        throw new InvalidOperationException(description);
}
