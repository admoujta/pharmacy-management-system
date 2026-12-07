namespace pharmacy_management_system.ViewModels
{
    public class VentePaiementOption
    {
        public int IdVente { get; set; }

        public string Client { get; set; }
            = string.Empty;

        public decimal Total { get; set; }

        public decimal Paye { get; set; }

        public decimal Reste => Total - Paye;
    }
}