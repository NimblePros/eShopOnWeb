using System;

namespace BlazorShared.Attributes;

[AttributeUsage(AttributeTargets.Class)]
public sealed class EndpointAttribute : Attribute
{
    public string Name { get; set; }
}
