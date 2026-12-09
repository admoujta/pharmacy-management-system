namespace pharmacy_management_system.ViewModels;

public sealed record SaleLot(int Id, string Medicine, string Barcode, string Batch, DateTime Expiry, int Stock, decimal Price);

public sealed record SaleCartLine(SaleLot Lot, int Quantity);
