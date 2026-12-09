namespace pharmacy_management_system.ViewModels;

public sealed class ListQuery
{
    public string? Q { get; set; }
    public string? Filtre { get; set; }
    public string? Tri { get; set; }
    public int Page { get; set; } = 1;

    public string Search
    {
        get
        {
            var text = Q?.Trim() ?? "";
            return text.Length > 100 ? text[..100] : text;
        }
    }
    public bool Reverse => Tri == "inverse";
}

public sealed record ListPage(ListQuery Query, int Current, int Pages, int Total);

public sealed record ListHeader(string Title, string Create, string DefaultSort, string ReverseSort,
    params (string Value, string Label)[] Filters);

public sealed record RowActions(int Id, bool Edit = true, bool Delete = true, bool Password = false);
