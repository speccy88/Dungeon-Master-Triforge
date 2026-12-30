global using static ValboisDungeon.Core.Locale;

namespace ValboisDungeon.Core;

/// <summary>The same strings feed the live UI and the simulation's short-lived notices.
/// A language switch affects descriptions only, never keys, role IDs or simulation values.</summary>
public static class Locale
{
    public static bool English { get; set; }
    public static string Language => English ? "en" : "fr";
    public static string Tr(string fr, string en) => English ? en : fr;
}
