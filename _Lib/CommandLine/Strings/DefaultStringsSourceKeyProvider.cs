using System;

using CommandLine.Interfaces;

namespace CommandLine.Strings;

public sealed class DefaultStringsSourceKeyProvider : IStringsSourceKeyProvider
{
    public string FormatKey(Type type, string? id, string idCategory) =>
        $"{type.Name}_{id}{idCategory}"; // Type_IdCategory

    public static readonly IStringsSourceKeyProvider Instance = new DefaultStringsSourceKeyProvider();
}
