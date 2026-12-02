using System;

namespace BlazorAdmin.Helpers;

internal sealed class RefreshBroadcast
{
    private static readonly Lazy<RefreshBroadcast>
        Lazy =
            new Lazy<RefreshBroadcast>
                (() => new RefreshBroadcast());

    internal static RefreshBroadcast Instance => Lazy.Value;

    private RefreshBroadcast()
    {
    }

    internal event Action RefreshRequested;
    internal void CallRequestRefresh()
    {
        RefreshRequested?.Invoke();
    }
}
