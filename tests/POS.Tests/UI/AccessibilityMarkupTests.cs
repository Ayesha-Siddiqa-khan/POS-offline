// -----------------------------------------------------------------------------
// File: UI/AccessibilityMarkupTests.cs
// Purpose: Guards baseline accessibility markup patterns in MAUI XAML pages.
// Scope: Automated regression checks for semantic labels, touch targets, and headings.
// -----------------------------------------------------------------------------

using System.Xml.Linq;
using System.Xml;
using Xunit;

namespace POS.Tests.UI;

/// <summary>
/// Validates accessibility-oriented markup conventions for core MAUI pages.
/// </summary>
public sealed class AccessibilityMarkupTests
{
    /// <summary>
    /// Verifies all buttons expose accessible naming metadata.
    /// </summary>
    [Fact]
    public void Buttons_ShouldDeclareAccessibleNames()
    {
        List<string> missing = [];

        foreach (string filePath in EnumerateCorePageXamlFiles())
        {
            XDocument document = LoadDocument(filePath);
            foreach (XElement button in document.Descendants().Where(static element => element.Name.LocalName == "Button"))
            {
                bool hasSemanticDescription = HasNonEmptyAttribute(button, "SemanticProperties.Description");
                bool hasAutomationName = HasNonEmptyAttribute(button, "AutomationProperties.Name");
                if (hasSemanticDescription || hasAutomationName)
                {
                    continue;
                }

                IXmlLineInfo lineInfo = (IXmlLineInfo)button;
                string lineText = lineInfo.HasLineInfo() ? lineInfo.LineNumber.ToString() : "?";
                missing.Add($"{GetRelativePath(filePath)}:{lineText}");
            }
        }

        Assert.True(
            missing.Count == 0,
            "Buttons missing accessibility names:" + Environment.NewLine + string.Join(Environment.NewLine, missing));
    }

    /// <summary>
    /// Verifies all buttons meet baseline touch target sizing through style or explicit dimensions.
    /// </summary>
    [Fact]
    public void Buttons_ShouldMeetMinimumTouchTarget()
    {
        List<string> undersized = [];

        foreach (string filePath in EnumerateCorePageXamlFiles())
        {
            XDocument document = LoadDocument(filePath);
            foreach (XElement button in document.Descendants().Where(static element => element.Name.LocalName == "Button"))
            {
                if (UsesPrimaryButtonStyle(button))
                {
                    continue;
                }

                bool hasMinHeight = TryGetNumericAttribute(button, "MinimumHeightRequest", out double minHeight);
                bool hasMinWidth = TryGetNumericAttribute(button, "MinimumWidthRequest", out double minWidth);
                if (hasMinHeight && hasMinWidth && minHeight >= 44d && minWidth >= 44d)
                {
                    continue;
                }

                IXmlLineInfo lineInfo = (IXmlLineInfo)button;
                string lineText = lineInfo.HasLineInfo() ? lineInfo.LineNumber.ToString() : "?";
                undersized.Add($"{GetRelativePath(filePath)}:{lineText}");
            }
        }

        Assert.True(
            undersized.Count == 0,
            "Buttons missing 44x44 baseline touch target sizing:" + Environment.NewLine + string.Join(Environment.NewLine, undersized));
    }

    /// <summary>
    /// Verifies each core page declares a level-1 semantic heading for screen reader structure.
    /// </summary>
    [Fact]
    public void Pages_ShouldDeclareLevelOneHeading()
    {
        List<string> missingHeading = [];

        foreach (string filePath in EnumerateCorePageXamlFiles())
        {
            XDocument document = LoadDocument(filePath);
            bool hasLevelOneHeading = document
                .Descendants()
                .Any(element => HasAttributeValue(element, "SemanticProperties.HeadingLevel", "Level1"));

            if (!hasLevelOneHeading)
            {
                missingHeading.Add(GetRelativePath(filePath));
            }
        }

        Assert.True(
            missingHeading.Count == 0,
            "Pages missing SemanticProperties.HeadingLevel=\"Level1\":" + Environment.NewLine + string.Join(Environment.NewLine, missingHeading));
    }

    private static IEnumerable<string> EnumerateCorePageXamlFiles()
    {
        string root = GetRepositoryRoot();
        string mainPagePath = Path.Combine(root, "src", "POS.App", "MainPage.xaml");
        string pagesDirectory = Path.Combine(root, "src", "POS.App", "Pages");

        List<string> files = [];
        if (File.Exists(mainPagePath))
        {
            files.Add(mainPagePath);
        }

        if (Directory.Exists(pagesDirectory))
        {
            files.AddRange(Directory.GetFiles(pagesDirectory, "*.xaml", SearchOption.TopDirectoryOnly));
        }

        return files;
    }

    private static XDocument LoadDocument(string filePath)
    {
        using FileStream stream = File.OpenRead(filePath);
        return XDocument.Load(stream, LoadOptions.SetLineInfo);
    }

    private static bool UsesPrimaryButtonStyle(XElement element)
    {
        string? styleValue = element
            .Attributes()
            .FirstOrDefault(static attribute => attribute.Name.LocalName == "Style")
            ?.Value;

        return !string.IsNullOrWhiteSpace(styleValue) &&
               styleValue.Contains("PrimaryActionButtonStyle", StringComparison.Ordinal);
    }

    private static bool HasNonEmptyAttribute(XElement element, string attributeName)
    {
        XAttribute? attribute = element.Attributes()
            .FirstOrDefault(current => string.Equals(current.Name.LocalName, attributeName, StringComparison.Ordinal));

        return attribute is not null && !string.IsNullOrWhiteSpace(attribute.Value);
    }

    private static bool HasAttributeValue(XElement element, string attributeName, string value)
    {
        XAttribute? attribute = element.Attributes()
            .FirstOrDefault(current => string.Equals(current.Name.LocalName, attributeName, StringComparison.Ordinal));

        return string.Equals(attribute?.Value, value, StringComparison.Ordinal);
    }

    private static bool TryGetNumericAttribute(XElement element, string attributeName, out double value)
    {
        XAttribute? attribute = element.Attributes()
            .FirstOrDefault(current => string.Equals(current.Name.LocalName, attributeName, StringComparison.Ordinal));

        if (attribute is null)
        {
            value = 0;
            return false;
        }

        return double.TryParse(
            attribute.Value,
            System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture,
            out value);
    }

    private static string GetRepositoryRoot()
    {
        string path = AppContext.BaseDirectory;
        for (int i = 0; i < 5; i++)
        {
            path = Path.GetFullPath(Path.Combine(path, ".."));
        }

        return path;
    }

    private static string GetRelativePath(string absolutePath)
    {
        string root = GetRepositoryRoot();
        return Path.GetRelativePath(root, absolutePath);
    }
}
