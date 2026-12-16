using System;
using System.Linq;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin;

/// <summary>
/// What the bUnit tests of the BlazorAdmin pages share: find a button by its text,
/// tell whether a modal dialog is shown or hidden, read a text without its line breaks.
/// </summary>
public static class ComponentTestHelpers
{
    public static IElement Button<TComponent>(IRenderedComponent<TComponent> cut, string text)
        where TComponent : IComponent =>
        cut.FindAll("button").Single(button => button.TextContent.Trim() == text);

    // A shown dialog is displayed over one backdrop; a hidden dialog has none.
    public static bool IsDialogShown<TComponent>(IRenderedComponent<TComponent> dialog)
        where TComponent : IComponent =>
        dialog.Find("div[role=dialog]").GetAttribute("style") == "display:block;"
        && dialog.FindAll("div.modal-backdrop").Count == 1;

    public static bool IsDialogHidden<TComponent>(IRenderedComponent<TComponent> dialog)
        where TComponent : IComponent =>
        dialog.Find("div[role=dialog]").GetAttribute("style")?.StartsWith("display:none", StringComparison.Ordinal) == true
        && dialog.FindAll("div.modal-backdrop").Count == 0;

    public static string NormalizeSpaces(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
