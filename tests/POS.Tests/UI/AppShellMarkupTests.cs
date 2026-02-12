// -----------------------------------------------------------------------------
// File: UI/AppShellMarkupTests.cs
// Purpose: Guards Shell route-to-page mapping and flyout visibility contracts.
// Scope: Step 50 MAUI shell navigation markup coverage.
// -----------------------------------------------------------------------------

using System.Xml.Linq;
using Xunit;

namespace POS.Tests.UI;

/// <summary>
/// Validates route-driven shell markup expectations in <c>AppShell.xaml</c>.
/// </summary>
public sealed class AppShellMarkupTests
{
    /// <summary>
    /// Verifies each expected route binding is mapped to the intended page template.
    /// </summary>
    [Fact]
    public void ShellContent_ShouldMapExpectedRoutesToExpectedPages()
    {
        XDocument document = LoadAppShellDocument();
        List<XElement> shellContents = document
            .Descendants()
            .Where(static element => element.Name.LocalName == "ShellContent")
            .ToList();

        var expectedMappings = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["{x:Static navigation:Routes.Login}"] = "{DataTemplate pages:LoginPage}",
            ["{x:Static navigation:Routes.Pos}"] = "{DataTemplate pages:PosPage}",
            ["{x:Static navigation:Routes.Checkout}"] = "{DataTemplate pages:CheckoutPage}",
            ["{x:Static navigation:Routes.Inventory}"] = "{DataTemplate pages:InventoryPage}",
            ["{x:Static navigation:Routes.Reports}"] = "{DataTemplate pages:ReportsPage}",
            ["{x:Static navigation:Routes.Settings}"] = "{DataTemplate pages:SettingsPage}"
        };

        Assert.Equal(expectedMappings.Count, shellContents.Count);

        foreach ((string expectedRoute, string expectedTemplate) in expectedMappings)
        {
            XElement shellContent = Assert.Single(
                shellContents,
                element => string.Equals(
                    GetAttributeValue(element, "Route"),
                    expectedRoute,
                    StringComparison.Ordinal));

            Assert.Equal(expectedTemplate, GetAttributeValue(shellContent, "ContentTemplate"));
        }
    }

    /// <summary>
    /// Verifies Login shell item is hidden from the flyout.
    /// </summary>
    [Fact]
    public void LoginShellContent_ShouldBeHiddenFromFlyout()
    {
        XDocument document = LoadAppShellDocument();

        XElement loginShellContent = Assert.Single(
            document.Descendants(),
            element =>
                element.Name.LocalName == "ShellContent" &&
                string.Equals(
                    GetAttributeValue(element, "Route"),
                    "{x:Static navigation:Routes.Login}",
                    StringComparison.Ordinal));

        Assert.Equal("False", GetAttributeValue(loginShellContent, "FlyoutItemIsVisible"));
    }

    /// <summary>
    /// Verifies all shell route keys are unique to avoid ambiguous navigation.
    /// </summary>
    [Fact]
    public void ShellContent_RoutesShouldBeUnique()
    {
        XDocument document = LoadAppShellDocument();
        List<string> routes = document
            .Descendants()
            .Where(static element => element.Name.LocalName == "ShellContent")
            .Select(element => GetAttributeValue(element, "Route"))
            .ToList();

        Assert.Equal(routes.Count, routes.Distinct(StringComparer.Ordinal).Count());
        Assert.DoesNotContain(string.Empty, routes);
    }

    private static XDocument LoadAppShellDocument()
    {
        string root = GetRepositoryRoot();
        string appShellPath = Path.Combine(root, "src", "POS.App", "AppShell.xaml");

        using FileStream stream = File.OpenRead(appShellPath);
        return XDocument.Load(stream, LoadOptions.SetLineInfo);
    }

    private static string GetAttributeValue(XElement element, string attributeName)
    {
        XAttribute? attribute = element
            .Attributes()
            .FirstOrDefault(candidate => string.Equals(candidate.Name.LocalName, attributeName, StringComparison.Ordinal));

        return attribute?.Value ?? string.Empty;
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
}
