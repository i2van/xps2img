using System;
using System.Collections.Generic;
using System.Globalization;
using System.Resources;
using System.Threading;

namespace CommandLine.Localization;

public sealed class SingleAssemblyResourceManager : ResourceManager
{
    private readonly Type _type;
    private readonly Dictionary<string, ResourceSet?> _resourceSets = new Dictionary<string, ResourceSet?>();
    private readonly Lock _resourceSetsLock = new();

    public SingleAssemblyResourceManager(Type type)
        : base(type) => _type = type;

    protected override ResourceSet? InternalGetResourceSet(CultureInfo culture, bool createIfNotExists, bool tryParents)
    {
        lock (_resourceSetsLock)
        {
            var cultureName = culture.Name;

            if (_resourceSets.TryGetValue(cultureName, out var resourceSet))
            {
                return resourceSet;
            }

            var resourceFileName = GetResourceFileName(culture);

            var manifestResourceStream = MainAssembly!.GetManifestResourceStream(_type, resourceFileName) ??
                                         MainAssembly.GetManifestResourceStream(resourceFileName);

            resourceSet = manifestResourceStream is not null
                            ? new ResourceSet(manifestResourceStream)
                            : base.InternalGetResourceSet(culture, createIfNotExists, tryParents);

            _resourceSets.Add(cultureName, resourceSet);

            return resourceSet;
        }
    }
}
