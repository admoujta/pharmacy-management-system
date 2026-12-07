namespace pharmacy_management_system.Security
{
    public static class RoleNames
    {
        public const string Administrateur = "Administrateur";

        public const string Pharmacien = "Pharmacien";

        public const string Caissier = "Caissier";

        public const string GestionStock =
            Administrateur + "," + Pharmacien;

        public const string GestionCommerciale =
            Administrateur + "," + Pharmacien + "," + Caissier;
    }
}