using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace LibrarySystem.Tests.Localization;

// Reads the source files, so a missing translation fails the build
// instead of showing up as a raw key on the page.
public class ResourceFilesTests
{
    private static readonly string Source = Path.Combine(FindRepositoryRoot(), "src");
    private static readonly Dictionary<string, string> English = Read("en");

    [Theory]
    [InlineData("ar")]
    [InlineData("fr")]
    public void Every_text_is_translated(string culture)
    {
        var translated = Read(culture);

        Assert.Equal(English.Keys.Order(), translated.Keys.Order());
        Assert.Empty(translated.Where(t => string.IsNullOrWhiteSpace(t.Value)).Select(t => t.Key));
    }

    [Theory]
    [InlineData("ar")]
    [InlineData("fr")]
    public void Every_translation_keeps_the_placeholders(string culture)
    {
        var translated = Read(culture);

        var different = English.Keys.Where(key => Placeholders(English[key]) != Placeholders(translated[key]));

        Assert.Empty(different);
    }

    [Fact]
    public void Every_arabic_text_has_arabic_letters()
    {
        var untranslated = Read("ar").Where(t => !Regex.IsMatch(t.Value, @"\p{IsArabic}"));

        Assert.Empty(untranslated.Select(t => t.Key));
    }

    // Finds L["Key"], localizer["Key"], DomainException("Key"), ErrorMessage = "Key" and Name = "Key".
    [Fact]
    public void Every_key_used_in_the_code_exists()
    {
        var pattern = new Regex(
            """(?:\bL\[|localizer\[|DomainException\(|ErrorMessage = |Display\(Name = )"(?<key>\w+)"(?!\w)""");

        var used = Directory.EnumerateFiles(Source, "*.cs*", SearchOption.AllDirectories)
            .Where(file => file.EndsWith(".cs") || file.EndsWith(".cshtml"))
            .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "obj" or "bin"))
            .SelectMany(file => pattern.Matches(File.ReadAllText(file)))
            .Select(match => match.Groups["key"].Value)
            .ToHashSet();

        Assert.True(used.Count > 100, $"Only {used.Count} keys were found, so the search is broken.");
        Assert.Empty(used.Except(English.Keys));
    }

    private static Dictionary<string, string> Read(string culture) =>
        XDocument.Load(Path.Combine(Source, "LibrarySystem.Web", "Resources", $"SharedResource.{culture}.resx"))
            .Root!.Elements("data")
            .ToDictionary(d => (string)d.Attribute("name")!, d => (string)d.Element("value")!);

    private static string Placeholders(string text) =>
        string.Join(",", Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).Distinct().Order());

    // This file is in tests/LibrarySystem.Tests/Localization, three folders below the root.
    private static string FindRepositoryRoot([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", ".."));
}
