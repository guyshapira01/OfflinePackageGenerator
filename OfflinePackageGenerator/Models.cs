using System;
using System.Collections.Generic;

namespace OfflinePackageGenerator
{
    internal sealed class CdDefinition
    {
        public string Key { get; set; }
        public string Number { get; set; }
        public string Name { get; set; }
        public string Comment { get; set; }
        public string Security { get; set; }
        public List<CatalogDefinition> Catalogs { get; } = new List<CatalogDefinition>();
    }

    internal sealed class CatalogDefinition
    {
        public string Key { get; set; }
        public string CatalogId { get; set; }
        public string HebrewDescription { get; set; }
    }

    internal sealed class PublishProgress
    {
        public int Percent { get; set; }
        public string Message { get; set; }
    }

    internal sealed class PublishResult
    {
        public string OutputDirectory { get; set; }
        public int CatalogCount { get; set; }
        public int ImageCount { get; set; }
        public int FailedCatalogs { get; set; }
    }
}
