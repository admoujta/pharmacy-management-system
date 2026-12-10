# Audit visuel de Pharmacie Nova

L’audit a utilisé Chrome avec le profil HTTPS du projet et une base SQL Server temporaire issue du scénario d’intégration. Les captures affichent uniquement les données de ce scénario.

| Contrôle | Couverture |
| --- | --- |
| Navigation et présentation | 38 routes ouvertes, dont les listes de chaque module, les formulaires de création, les paramètres, le profil, la gestion du mot de passe et les pages d’erreur |
| Adaptation à la largeur | Tableau de bord, liste et formulaire des médicaments et point de vente à 360, 390, 768, 1024, 1440 et 1920 px. Les tableaux larges défilent dans leur conteneur |
| Clavier | Recherche globale avec Ctrl+K, menu mobile avec confinement et retour du focus, menu de ligne avec flèches et Échap, annulation d’une confirmation avec Échap |
| Thèmes | Connexion, tableau de bord et graphiques, table et formulaire, caisse, notifications, profil et paramètres. La préférence persiste entre les pages |
| Caisse | Catalogue chargé depuis SQL Server, filtre par catégorie, code-barres avec Entrée, contrôle des quantités, calcul du panier et retrait d’article |
| Documents | Reçu HTML et téléchargement de la facture A4, du ticket 80 mm et du rapport financier. Rendu des trois PDF examiné |
| Ressources | CSS, JavaScript, Chart.js et SVG chargés. Aucune erreur JavaScript ou réponse HTTP d’échec sur les routes auditées |

## Captures

- Connexion à 1440 px en thème clair et à 390 px en thème sombre. [Bureau](screenshots/nova-connexion-bureau.png) · [Mobile](screenshots/nova-connexion-mobile.png)
- Tableau de bord à 1440 et 390 px et en thème sombre. [Bureau](screenshots/nova-tableau-de-bord.png) · [Mobile](screenshots/nova-tableau-de-bord-mobile.png) · [Thème sombre](screenshots/nova-tableau-de-bord-sombre.png)
- Recherche par code-barres et panier en caisse. [Point de vente](screenshots/nova-point-de-vente.png)

## Refonte de la navigation

Le tableau de bord de l’administrateur affiche désormais la recherche, six catégories et les deux liens de Général. Le menu affiche une seule catégorie à la fois. La catégorie active se rouvre au chargement, y compris pour les filtres de stock et de péremption. En mode compact, sélectionner une catégorie développe la barre latérale. Sur mobile et tablette, le menu s’ouvre dans un tiroir. Les actions du compte restent accessibles dans le pied du menu pendant le défilement des liens.

La configuration initiale du tableau de bord passe de 27 à 9 rangées de navigation. L’audit Chrome a ouvert les 26 destinations de l’administrateur, les 18 du pharmacien et les 9 du caissier. Les accès directs à des modules réservés ont été refusés pour les deux rôles concernés. Les contrôles ont couvert le tableau de bord, les médicaments et la caisse aux largeurs de 360, 390, 768, 1024, 1440 et 1920 px, sans débordement horizontal de page. Le parcours a également vérifié les thèmes, le clavier, les infobulles, la recherche, la déconnexion et la console du navigateur.

Les captures ci-dessous utilisent la même base SQL Server temporaire et les mêmes écrans avant et après la refonte.

| Écran | Avant | Après |
| --- | --- | --- |
| Tableau de bord, 1440 px | [Ancien menu](screenshots/navigation/before-desktop.png) | [Accordéon Inventaire](screenshots/navigation/after-desktop.png) |
| Médicaments, 1440 px | [Ancien mode compact](screenshots/navigation/before-compact.png) | [Barre compacte avec infobulle](screenshots/navigation/after-compact.png) |
| Factures, 1440 px | [Ancien thème sombre](screenshots/navigation/before-dark.png) | [Thème sombre avec Commerce ouvert](screenshots/navigation/after-dark.png) |
| Tableau de bord, 390 px | [Ancien tiroir](screenshots/navigation/before-mobile.png) | [Tiroir avec Inventaire ouvert](screenshots/navigation/after-mobile.png) |

## Périmètre restant

L’audit couvre les parcours et largeurs du tableau. Une revue exhaustive WCAG 2.2 AA avec lecteurs d’écran, des essais sur appareils physiques, l’impression sur une imprimante thermique et une session F5 dans l’interface de Visual Studio restent à effectuer.

Les paramètres existants permettent de personnaliser le nom et les coordonnées de l’officine. Ils ne disposent pas d’un champ de dépôt de logo. Les nouvelles factures enregistrent le solde à l’émission dans l’instantané. Les factures antérieures conservent les données effectivement enregistrées à leur émission.
