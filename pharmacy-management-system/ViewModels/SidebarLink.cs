namespace pharmacy_management_system.ViewModels;

public sealed record SidebarLink(string Controller, string Action, string Text, string Icon,
    string? Filter = null, long Count = 0, string? CountLabel = null)
{
    public bool IsCurrent(string? controller, string? action, string filter)
    {
        if (!string.Equals(Controller, controller, StringComparison.OrdinalIgnoreCase))
            return false;

        var isIndex = string.Equals(action, "Index", StringComparison.OrdinalIgnoreCase);
        var alertFilter = isIndex ? filter : "";

        return Controller switch
        {
            "Home" or "Account" => string.Equals(Action, action, StringComparison.OrdinalIgnoreCase),
            "Ventes" => (Action == "Create") == string.Equals(action, "Create", StringComparison.OrdinalIgnoreCase),
            "Lots" => (Filter == "30") == (alertFilter == "perimes" ||
                int.TryParse(alertFilter, out var days) && days is 30 or 60 or 90),
            "Medicaments" => (Filter == "alertes") == (alertFilter is "alertes" or "rupture" or "faible"),
            _ => true
        };
    }
}
