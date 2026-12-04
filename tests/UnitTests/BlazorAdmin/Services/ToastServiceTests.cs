using System;
using System.Collections.Generic;
using BlazorAdmin.Services;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Services;

public class ToastServiceTests
{
    [Fact]
    public void ShowToastRaisesOnShowWithMessageAndLevel()
    {
        using var toastService = new ToastService();
        var shown = new List<(string Message, ToastLevel Level)>();
        toastService.OnShow += (message, level) => shown.Add((message, level));

        toastService.ShowToast("Item saved.", ToastLevel.Success);

        Assert.Equal(("Item saved.", ToastLevel.Success), Assert.Single(shown));
    }

    [Fact]
    public void ShowToastRaisesOnShowForEachToastWithoutHidingGivenToastAlreadyShowing()
    {
        using var toastService = new ToastService();
        var shown = new List<(string Message, ToastLevel Level)>();
        var hidden = 0;
        toastService.OnShow += (message, level) => shown.Add((message, level));
        toastService.OnHide += () => hidden++;

        toastService.ShowToast("First", ToastLevel.Info);
        toastService.ShowToast("Second", ToastLevel.Error);

        Assert.Equal(new[] { ("First", ToastLevel.Info), ("Second", ToastLevel.Error) }, shown);
        Assert.Equal(0, hidden);
    }
}
