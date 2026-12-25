using FandroSearch.Finders.Matching;

namespace Fandro.Core;

/// <summary>
/// Everything the search library needs to know for one search.
/// </summary>
/// <param name="Filters">Filters on date and size, or null without any.</param>
public sealed record SearchRequest(
    string Folder, string Mask, string Pattern, bool CaseSensitive, bool Recursive, bool IncludeHidden, FileFilters? Filters = null);
