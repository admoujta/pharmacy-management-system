using Microsoft.EntityFrameworkCore;
using pharmacy_management_system.Data;
using pharmacy_management_system.Models;

namespace pharmacy_management_system.Services;

internal sealed record DemoCatalog(Medicament[] Medicines, Lot[] Lots, Fournisseur[] Suppliers, Client[] Customers,
    ParametresPharmacie Pharmacy)
{
    private static readonly (string Name, string[] Products)[] Categories =
    [
        ("Antalgiques", ["Doliprane 500 mg comprimés", "Doliprane 1 g comprimés", "Efferalgan 500 mg effervescent",
            "Efferalgan 1 g effervescent", "Dafalgan 500 mg gélules", "Dafalgan 1 g comprimés", "Paracétamol 500 mg comprimés",
            "Paracétamol 1 g comprimés", "Aspirine 500 mg comprimés", "Paracétamol 300 mg suppositoires"]),
        ("Antibiotiques", ["Amoxicilline 500 mg gélules", "Amoxicilline 1 g comprimés", "Augmentin 500 mg/62,5 mg comprimés",
            "Augmentin 1 g/125 mg sachets", "Azithromycine 250 mg comprimés", "Azithromycine 500 mg comprimés",
            "Céfixime 200 mg comprimés", "Doxycycline 100 mg comprimés", "Céfuroxime 250 mg comprimés", "Clarithromycine 500 mg comprimés"]),
        ("Anti-inflammatoires", ["Ibuprofène 200 mg comprimés", "Ibuprofène 400 mg comprimés", "Diclofénac gel 1 %",
            "Diclofénac 50 mg comprimés", "Naproxène 250 mg comprimés", "Naproxène 500 mg comprimés", "Kétoprofène gel 2,5 %",
            "Kétoprofène 50 mg gélules", "Piroxicam gel 0,5 %", "Ibuprofène gel 5 %"]),
        ("Vitamines et compléments", ["Vitamine C 500 mg comprimés", "Vitamine C 1 g effervescente", "Vitamine D3 1 000 UI capsules",
            "Vitamine D3 2 000 UI capsules", "Magnésium marin 30 comprimés", "Magnésium et B6 60 comprimés", "Zinc 15 mg gélules",
            "Oméga-3 60 capsules", "Multivitamines adultes 30 comprimés", "Fer et vitamine C 30 gélules"]),
        ("Dermatologie", ["Bepanthen 5 % pommade 30 g", "Biafine émulsion 93 g", "Biafine émulsion 186 g",
            "Clotrimazole crème 1 %", "Éconazole crème 1 %", "Terbinafine crème 1 %", "Crème à l’urée 10 %", "Gel lavant surgras 250 ml",
            "Baume réparateur 40 ml", "Gel apaisant à l’avoine 100 ml"]),
        ("Cardiologie", ["Amlodipine 5 mg comprimés", "Amlodipine 10 mg comprimés", "Bisoprolol 2,5 mg comprimés",
            "Bisoprolol 5 mg comprimés", "Losartan 50 mg comprimés", "Losartan 100 mg comprimés", "Atorvastatine 10 mg comprimés",
            "Atorvastatine 20 mg comprimés", "Ramipril 2,5 mg comprimés", "Ramipril 5 mg comprimés"]),
        ("Gastro-entérologie", ["Spasfon comprimés enrobés", "Spasfon Lyoc 80 mg", "Gaviscon suspension 150 ml",
            "Gaviscon suspension en sachets", "Smecta 3 g sachets", "Oméprazole 20 mg gélules", "Pantoprazole 20 mg comprimés",
            "Lopéramide 2 mg gélules", "Réhydratation orale 10 sachets", "Charbon végétal 30 gélules"]),
        ("Antihistaminiques", ["Zyrtec 10 mg comprimés", "Zyrtec 10 mg/ml gouttes", "Cétirizine 10 mg comprimés",
            "Loratadine 10 mg comprimés", "Loratadine 1 mg/ml sirop", "Desloratadine 5 mg comprimés", "Desloratadine 0,5 mg/ml solution",
            "Fexofénadine 120 mg comprimés", "Fexofénadine 180 mg comprimés", "Lévocétirizine 5 mg comprimés"]),
        ("Diabétologie", ["Metformine 500 mg comprimés", "Metformine 850 mg comprimés", "Metformine 1 g comprimés",
            "Gliclazide LP 30 mg comprimés", "Gliclazide LP 60 mg comprimés", "Glimépiride 1 mg comprimés", "Glimépiride 2 mg comprimés",
            "Lancettes stériles 100 unités", "Bandelettes glycémiques 50 unités", "Carnet de suivi glycémique"]),
        ("Pneumologie", ["Ventoline 100 µg/dose inhalateur", "Salbutamol 100 µg/dose inhalateur", "Budésonide en suspension pour inhalation",
            "Béclométasone 100 µg/dose inhalateur", "Montélukast 10 mg comprimés", "Montélukast 5 mg comprimés à croquer",
            "Acétylcystéine 200 mg sachets", "Chambre d’inhalation adulte", "Chambre d’inhalation enfant", "Masque de nébulisation adulte"]),
        ("Ophtalmologie", ["Larmes artificielles unidose 10 unités", "Hyaluronate collyre 0,15 %", "Hyaluronate collyre 0,2 %",
            "Gel oculaire au carbomère", "Solution de lavage oculaire 20 unidoses", "Sérum physiologique 5 ml × 20",
            "Compresses oculaires stériles", "Lingettes palpébrales 20 unités", "Solution pour lentilles 120 ml", "Solution pour lentilles 360 ml"]),
        ("Pédiatrie", ["Paracétamol solution pédiatrique 2,4 %", "Paracétamol 150 mg suppositoires", "Paracétamol 200 mg sachets",
            "Ibuprofène suspension pédiatrique 20 mg/ml", "Sérum physiologique bébé 40 unidoses", "Liniment bébé 250 ml",
            "Liniment bébé 500 ml", "Crème pour le change 50 ml", "Gel lavant bébé 200 ml", "Mouche-bébé manuel"]),
        ("Hygiène", ["Gel hydroalcoolique 100 ml", "Gel hydroalcoolique 500 ml", "Savon doux 100 g", "Savon liquide mains 300 ml",
            "Bain de bouche sans alcool 250 ml", "Dentifrice fluoré 75 ml", "Brosse à dents souple", "Brossettes interdentaires 8 unités",
            "Cotons démaquillants 80 unités", "Tampons alcoolisés 100 unités"]),
        ("Parapharmacie", ["Crème solaire SPF 50+ visage 40 ml", "Lait solaire SPF 50+ corps 150 ml", "Baume à lèvres 4 g",
            "Eau micellaire 250 ml", "Eau thermale 150 ml", "Soin des mains 50 ml", "Gel nettoyant visage 200 ml",
            "Shampooing doux 250 ml", "Shampooing antipelliculaire 200 ml", "Lait hydratant corps 400 ml"]),
        ("Matériel médical", ["Thermomètre digital", "Tensiomètre bras automatique", "Oxymètre de pouls", "Bandage extensible 5 cm",
            "Bandage extensible 10 cm", "Compresses stériles 10 × 10 cm", "Pansements assortis 20 unités", "Poche de froid réutilisable",
            "Gants nitrile taille M 50 unités", "Pilulier hebdomadaire"])
    ];

    internal static bool IsLowStock(int index) => index < 60 && index % 10 == 9;
    internal static bool IsOutOfStock(int index) => index is >= 60 and < 100 && index % 10 == 9;

    internal static async Task<DemoCatalog> CreateAsync(ApplicationDbContext db, Random random, DateTime today)
    {
        if (await db.Medicaments.AnyAsync(row => row.CodeBarres.StartsWith("029126")) ||
            await db.Lots.AnyAsync(row => row.NumeroLot.StartsWith("NOVA-DEMO-")) ||
            await db.Clients.AnyAsync(row => row.Email.EndsWith("@clients.nova.example")) ||
            await db.Fournisseurs.AnyAsync(row => row.Email.EndsWith("@fournisseurs.nova.example")))
            throw new InvalidOperationException("Des identifiants réservés à la démonstration existent déjà sans marqueur d’import.");

        var existingCategories = await db.Categories.ToListAsync();
        var medicines = new List<Medicament>();
        foreach (var (name, products) in Categories)
        {
            var category = existingCategories.FirstOrDefault(row => string.Equals(row.Libelle, name, StringComparison.OrdinalIgnoreCase));
            if (category is null)
            {
                category = new Categorie { Libelle = name, Description = $"Gamme de démonstration · {name}" };
                db.Categories.Add(category);
            }

            foreach (var product in products)
            {
                var index = medicines.Count;
                var price = (product switch
                {
                    "Tensiomètre bras automatique" => 514m,
                    "Oxymètre de pouls" => 184m,
                    "Thermomètre digital" => 46m,
                    _ => 2m * random.Next(8, 72)
                }) + index / 100m;
                medicines.Add(new Medicament
                {
                    Categorie = category, Nom = product, CodeBarres = Barcode(index + 1),
                    PrixVente = price, SeuilAlerte = IsLowStock(index) ? 12 : random.Next(5, 18)
                });
            }
        }

        var lots = medicines.SelectMany((medicine, index) => Enumerable.Range(0, 2).Select(batch => new Lot
        {
            Medicament = medicine,
            NumeroLot = $"NOVA-DEMO-{index + 1:D3}-{batch + 1}",
            DatePeremption = today.AddDays(IsOutOfStock(index) ? -35 + batch * 14 : batch == 1 ? 275 + index : (index % 10) switch
            {
                0 => -20, 1 => 18, 2 => 46, 3 => 77, _ => 121 + index
            })
        })).ToArray();

        string[] cities = ["Casablanca", "Rabat", "Marrakech", "Tanger", "Fès", "Agadir", "Meknès", "Oujda"];
        string[] names = ["Atlas Santé Logistique", "Rif Pharma Distribution", "Argan Répartition", "Zellige Médical",
            "Tensift Santé", "Borj Médical", "Saïss Pharma Services", "Moulouya Santé", "Anfa Répartition", "Chellah Médical",
            "Palmeraie Santé", "Détroit Médical", "Bab Ftouh Santé", "Souss Médical", "Médina Parapharma", "Orient Santé Transit",
            "Corniche Santé Services", "Oudayas Pharma", "Jbilet Médical", "Cap Spartel Santé"];
        var suppliers = names.Select((name, index) => new Fournisseur
        {
            Nom = name, Adresse = $"{12 + index * 3}, allée fictive des Cèdres, {cities[index % cities.Length]}",
            Email = $"distribution{index + 1:D2}@fournisseurs.nova.example", Telephone = $"+212 00 20 00 {index + 1:D2}"
        }).ToArray();

        string[] firstNames = ["Salma", "Amine", "Imane", "Mehdi", "Kenza", "Omar", "Hajar", "Ayoub", "Nora", "Soufiane",
            "Ghita", "Ismaïl", "Meryem", "Hamza", "Ikram", "Adil", "Aya", "Reda", "Manal", "Rachid"];
        string[] lastNames = ["El Idrissi", "Berrada", "Alaoui", "Chraïbi", "Belkacem", "El Fassi", "Bennis", "Haddadi", "Tazi", "Lahlou"];
        var customers = (from last in lastNames from first in firstNames select (first, last)).Select((name, index) => new Client
        {
            Prenom = name.first, Nom = name.last, Email = $"client{index + 1:D3}@clients.nova.example",
            Telephone = $"+212 00 10 {(index + 1) / 100:D2} {(index + 1) % 100:D2}"
        }).ToArray();

        var pharmacy = await db.Parametres.FindAsync(BillingDocuments.SettingsId);
        if (pharmacy is null)
        {
            pharmacy = new ParametresPharmacie
            {
                Id = BillingDocuments.SettingsId, Adresse = "18, allée fictive du Jasmin, Casablanca",
                Courriel = "contact@nova.example", PiedFacture = "Document de démonstration · Prix illustratifs en MAD."
            };
            db.Parametres.Add(pharmacy);
        }

        db.Medicaments.AddRange(medicines);
        db.Lots.AddRange(lots);
        db.Fournisseurs.AddRange(suppliers);
        db.Clients.AddRange(customers);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        return new DemoCatalog(medicines.ToArray(), lots, suppliers, customers, pharmacy);
    }

    private static string Barcode(int index)
    {
        var digits = $"029126{index:D6}";
        var checksum = digits.Select((digit, position) => (digit - '0') * (position % 2 == 0 ? 1 : 3)).Sum();
        return digits + (10 - checksum % 10) % 10;
    }
}
