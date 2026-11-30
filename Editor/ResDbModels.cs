using System.Collections.Generic;

namespace RiceWithoutIce.ResDb
{
    public enum ResDbSearchSort
    {
        Name,
        Type,
        DirectDependencies,
        ReferencedBy
    }

    public sealed class ResDbAsset
    {
        public string Guid { get; set; }
        public string Path { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public int InScope { get; set; }
        // Populated by SearchWithCounts; other asset lookups do not compute these values.
        public int DirectDependencyCount { get; set; }
        public int ReferencedByCount { get; set; }
    }

    public sealed class ResDbSourceUpdate
    {
        public ResDbSourceUpdate(ResDbAsset source, IReadOnlyList<ResDbAsset> targets)
        {
            Source = source;
            Targets = targets;
        }

        public ResDbAsset Source { get; }
        public IReadOnlyList<ResDbAsset> Targets { get; }
    }

    public sealed class ResDbIndexInfo
    {
        public int SchemaVersion { get; set; }
        public int AssetCount { get; set; }
        public int DependencyCount { get; set; }
        public string Scope { get; set; }
        public string UpdatedUtc { get; set; }
    }
}
