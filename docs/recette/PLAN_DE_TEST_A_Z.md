# Plan de test de A à Z — MedicalDentaire

Recette fonctionnelle complète de l'ERP, de la configuration de la société jusqu'aux exports comptables.
Document de référence unique : il remplace les guides `docs/demo/*.md` et les fichiers `docs/recette/SCENARIO.md`
et `ui-steps-*.md`. Les anomalies trouvées se notent dans `docs/recette/ANOMALIES.md`.

| Élément | Valeur |
|---|---|
| Adresse | https://altima.ma (bouton **Se connecter**) |
| Entreprise | « Altima Solutions » |
| Comptes | `admin@gmail.com` (Administrateur) · `achats@demo.ma` (Acheteur) · `magasin@demo.ma` (Magasinier) · `stock@demo.ma` (Responsable stock) · `ventes@demo.ma` (Commercial) · `caisse@demo.ma` (Caissier) · `compta@demo.ma` (Comptable) · `livreur@demo.ma` (Livreur) |
| Mots de passe | fournis séparément |
| Données | entièrement fictives (Clinique Atlas, Cabinet Dr Benali, DentaPro SARL…) |
| Validité des dates | les DLC ci-dessous sont valables jusqu'à fin février 2027 ; au-delà, décaler toutes les DLC d'autant |
| Monnaie | dirham (MAD / DH), montants HT sauf mention TTC |

**Comment remplir.** Chaque étape a une colonne **OK / KO / Remarque**. Mettre OK si le résultat chiffré est
exactement celui attendu ; sinon KO + ce qui est affiché (copie d'écran si possible) et reporter l'écart dans
`ANOMALIES.md`. Les numéros de documents réels (ex. `FA-2026-00042`) sont attribués par le logiciel : les noter dans
la colonne Remarque. Dans ce document, on les appelle CF-1, FA-1, AV-1… pour suivre le fil.

**Point de départ.** L'entreprise Altima Solutions contient déjà des données de démonstration. Le scénario crée
ses propres produits, clients et fournisseur : les quantités, prix et soldes de ces fiches doivent être
**exactement** ceux indiqués. Pour les indicateurs globaux (tableau de bord, TVA du mois, droit de timbre du
mois), relever la valeur **avant de commencer** (étape B0) et contrôler l'**augmentation**.

**Connexion / changement de compte.** Page **Connexion** : **Adresse e-mail**, **Mot de passe** (l'icône en forme
d'œil **Afficher le mot de passe** affiche ce qui est tapé) → **Se connecter**. Pour changer de compte : bouton rond
**Compte** en haut → **Se déconnecter**.

---

# Partie A — Comprendre

Chaque notion est expliquée simplement, avec un exemple chiffré calculé comme le logiciel le calcule.

## A1. Types de clients

Chaque client a un **Type** : Cabinet dentaire, Médecin, Clinique, Laboratoire, Revendeur, Particulier. Le type
sert surtout à choisir automatiquement les prix : on relie chaque type à une **liste de prix**
(**Tiers › Clients** → **Listes de prix par type**). Un nouveau cabinet reçoit donc tout de suite les prix
« Cabinets » sans rien régler.

Ordre de priorité du prix d'un article : 1) la liste de prix choisie sur la fiche du client ; sinon 2) la liste
du type de client ; sinon 3) la liste par défaut ; sinon 4) le **Prix de vente HT** de la fiche produit (prix de base).

## A2. Listes de prix et prix par palier

**Pourquoi.** On ne vend pas au même prix à une clinique qui achète 500 boîtes par mois et à un petit cabinet.
Les paliers récompensent la quantité commandée en une fois : plus on achète, moins l'unité coûte.

**Comment.** Dans une liste, un même produit peut avoir plusieurs lignes, chacune avec une quantité
**À partir de**. Le logiciel prend la ligne dont le seuil est **le plus haut possible sans dépasser la quantité
de la ligne de commande**.

| Liste « Cabinets » — Gants nitrile M | À partir de | Prix HT |
|---|---|---|
| Palier 1 (de 1 à 9 boîtes) | 1 | 60,00 |
| Palier 2 (de 10 à 49 boîtes) | 10 | 55,00 |
| Palier 3 (50 boîtes et plus) | 50 | 50,00 |

| Quantité commandée | Palier retenu | Calcul | Total HT |
|---|---|---|---|
| 9 | dès 1 | 9 × 60,00 | 540,00 |
| 20 | dès 10 | 20 × 55,00 | 1 100,00 |
| 50 | dès 50 | 50 × 50,00 | 2 500,00 |

Le palier s'applique à **toute la ligne** (les 20 boîtes sont à 55,00, pas 9 à 60 et 11 à 55). Si la quantité
change sur le devis, le prix unitaire se recalcule tout seul.

## A3. Remises

- **Remise de ligne** : colonne **Remise %** sur devis, commandes, factures (et commandes fournisseur). Elle
  s'applique au montant de la ligne. Exemple : 10 boîtes × 60,00 = 600,00, remise 10 % → **540,00 HT**.
- **Remise globale** : en **Vente comptoir**, bouton **Remise** (F4) → **Tout le ticket** applique le même
  pourcentage à chaque ligne ; **Ligne choisie** ne touche qu'une ligne. Exemple : ticket 750,00 HT, remise 5 % sur
  tout le ticket → 712,50 HT. Sur les devis et commandes il n'existe pas de remise « en pied » : on met le même
  % sur chaque ligne.
- Le montant de chaque ligne est arrondi au centime (0,005 arrondi vers le haut), puis la TVA de la ligne est
  calculée et arrondie ; les totaux du document sont la somme des lignes arrondies.

## A4. TVA par taux

Taux disponibles : 20 %, 14 %, 10 %, 7 %, 0 % (exonéré). Chaque produit a son taux. Sur une facture qui mélange
plusieurs taux, le pied de document récapitule **par taux** (base HT et TVA).

Exemple (devis DV-1 du scénario) :

| Ligne | HT | Taux | TVA |
|---|---|---|---|
| 20 gants × 55,00 | 1 100,00 | 20 % | 220,00 |
| 5 articaïne × 260,00 | 1 300,00 | 7 % | 91,00 |
| 1 thermomètre × 450,00 | 450,00 | 20 % | 90,00 |
| **Récapitulatif 20 %** | base **1 550,00** | | **310,00** |
| **Récapitulatif 7 %** | base **1 300,00** | | **91,00** |
| **Total** | **2 850,00** | | **401,00** → TTC **3 251,00** |

Exonéré (0 %) : un article à 100,00 HT exonéré donne 0,00 de TVA et apparaît sur sa propre ligne « 0 % » du récapitulatif.

## A5. Droit de timbre

Taxe sur les **encaissements de factures en espèces** (écrans **Paiements**, **Vente comptoir**, et espèces
encaissées par le livreur). Les paiements par chèque, carte ou virement n'y sont pas soumis.

Règle appliquée par le logiciel (réglages : **Paramètres › Comptabilité et conformité**, onglet
**Conformité**, carte **Droit de timbre**) :
- désactivé tant qu'on ne coche pas **Appliquer le droit de timbre** ;
- **Taux (%)** proposé : 0,25 ;
- **Arrondi** : **Au centime** (par défaut), **Au dirham supérieur** ou **Au dirham le plus proche** ;
- **Minimum (MAD)** : vide par défaut (aucun minimum) ;
- **Ajouté au montant payé par le client** (coché par défaut) : le client paie la facture **plus** le timbre ;
  sinon le timbre est une charge de la société.

| Espèces affectées aux factures | Calcul | Timbre (au centime) | Le client remet |
|---|---|---|---|
| 1 215,40 | 1 215,40 × 0,25 % = 3,0385 | **3,04** | 1 218,44 |
| 4 531,20 | 4 531,20 × 0,25 % = 11,328 | **11,33** | 4 542,53 |
| 400,00 | 400,00 × 0,25 % = 1,00 | **1,00** | 401,00 |

Quand un livreur rapporte une somme globale (timbre compris), le logiciel la sépare en « montant de la facture »
+ « timbre » de sorte que les deux additionnés égalent exactement l'argent reçu.

## A6. Lot, DLC, numéro de série

- **Lot** : un groupe d'articles fabriqués ensemble (ex. `GNT-2702`). Il permet de retrouver à qui on a livré
  un lot rappelé par le fabricant (**Stock › Rappel de lot**).
- **DLC** (date limite) : date de péremption du lot. Un lot périmé ne peut plus être livré. Les alertes
  (**Stock › Alertes**, **Péremptions à venir**) préviennent à J-90, J-30 et J-0.
- **Numéro de série** : un identifiant **par unité** (ex. thermomètre `TH-0001`). 3 thermomètres reçus = 3 numéros saisis ou scannés.

## A7. FEFO

« Premier périmé, premier sorti ». Quand on réserve ou prépare une livraison, le logiciel propose d'abord le lot
dont la DLC est la plus proche. Exemple : en stock 9 boîtes du lot GNT-2702 (DLC 28/02/2027), 30 du lot
GNT-2709 (DLC 30/09/2027) et 29 du lot GNT-2712 (DLC 31/12/2027). Une commande de 50 boîtes prend
**9 GNT-2702 + 30 GNT-2709 + 11 GNT-2712**.

## A8. CUMP (coût unitaire moyen pondéré)

C'est la valeur d'achat moyenne d'un article en stock. À chaque entrée :
**nouveau CUMP = (quantité en stock × CUMP actuel + quantité reçue × coût d'achat) ÷ (nouvelle quantité)**,
tous entrepôts confondus.

Exemple : 10 unités en stock à 50,00 (valeur 500,00), on reçoit 20 unités à 56,00 (valeur 1 120,00) →
(500 + 1 120) ÷ 30 = 1 620 ÷ 30 = **54,00**. Les sorties (ventes, casse) ne changent pas le CUMP : elles sortent au
CUMP du moment. Si la facture fournisseur arrive à un prix différent de celui de la réception, l'écart corrige le
CUMP pour la part encore en stock (voir étape B7, gants 40,00 → 42,00).

## A9. Reliquat et écart de réception

- **Reliquat** : ce qui reste à recevoir sur une commande fournisseur après une livraison partielle.
  Commandé 100, reçu 60 → reliquat **40**. La commande passe en **Partiellement reçue**, puis en **Reçue** quand tout est arrivé.
- **Écart de réception** : ce qui ne correspond pas au bon du fournisseur : **Manquant** (annoncé 20, livré 18),
  **Endommagé** (2 boîtes abîmées refusées). Le motif est obligatoire ; seules les quantités acceptées entrent en stock.

## A10. Réservé / disponible

- **Physique** : ce qui est réellement dans l'entrepôt.
- **Réservé** : ce qui est promis à des commandes client confirmées mais pas encore livrées.
- **Disponible** = Physique − Réservé : ce qu'on peut encore promettre.

Exemple : 99 boîtes en stock, commande confirmée de 20 → Physique 99, Réservé 20, **Disponible 79**.

## A11. Avoir

Document qui annule tout ou partie d'une facture (retour de marchandise, geste commercial, erreur de prix).
Il porte sa propre TVA. Exemple : 2 boîtes à 55,00 = 110,00 HT + 22,00 TVA = **132,00 TTC** en moins pour le client.
Avec l'option **Remettre les articles en stock (retour client)**, les articles reviennent en stock ; sans, c'est un geste commercial.
Côté fournisseur, l'avoir fournisseur fonctionne de la même manière.

## A12. Encours et plafond de crédit

**Encours** d'un client = factures émises non payées + commandes confirmées pas encore facturées (TTC) −
avances non affectées − avoirs disponibles (jamais négatif).

**Plafond de crédit** : encours maximum autorisé. À la confirmation d'une commande, si encours + montant TTC de la
commande dépasse le plafond, la confirmation est refusée (fenêtre **Plafond de crédit dépassé**). Seul un
utilisateur habilité peut forcer, avec un motif enregistré. Plafond 0 = pas de limite.

Exemple : plafond 5 000,00, encours 3 119,00, nouvelle commande 4 942,00 TTC → 8 061,00 > 5 000,00 → refusé.

## A13. Session de caisse

Une journée (ou un service) de caisse : **ouverture** avec un **Fond de caisse** (espèces de départ), ventes,
puis **clôture** en comptant les espèces. Le logiciel calcule les **Espèces attendues** = fond + espèces
encaissées (timbre compris) − espèces rendues ; l'**Écart** = compté − attendu.
Exemple : fond 500,00 + 401,00 encaissés = 901,00 attendus ; compté 900,00 → **écart −1,00**.

---

# Partie B — Tester

## Scénario fil rouge (résumé)

| Élément | Valeurs |
|---|---|
| Produits | Gants nitrile M (boîte de 100) `GNT-NIT-M`, lot + DLC, TVA 20 %, prix 60 · Articaïne 4 % adrénalinée (boîte de 50 carpules) `ART-4-50`, lot + DLC, TVA 7 %, prix 260 · Thermomètre infrarouge sans contact `THERM-IR`, n° de série, TVA 20 %, prix 450 · Rouleaux de coton salivaire (sachet de 500) `COT-500`, sans suivi · Blouse médicale `BLS` (6 variantes taille × couleur) |
| Fournisseur | DentaPro SARL |
| Clients | Cabinet Dr Benali (Cabinet dentaire, plafond 5 000) · Clinique Atlas (Clinique, plafond 20 000) |
| Fil | CF-1 → R1 + R2 → FF-1 → AF-1 → stock → DV-1 → CC-1 → BL-1 → FA-1 → AV-1 → CC-3 → FA-2 → CC-2 → FA-3 → livraison → paiements → caisse → tableau de bord |

## B0. Relevé initial (avant de commencer)

| N° | Compte | Chemin | À faire | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 0.1 | admin | Vue d'ensemble › Tableau de bord | Noter **CA du mois**, **Marge brute du mois**, **Valeur du stock (CUMP)** | Valeurs notées (V0) | |
| 0.2 | compta | Comptabilité › TVA ; Comptabilité › Droit de timbre | Noter TVA collectée du mois et **Total du droit de timbre** du mois | Valeurs notées (T0) | |

## B1. Paramètres société et identité visuelle

Fichiers de test : dossier `_brand/altima/` du projet.

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 1.1 | admin | Paramètres › Société, carte **Identité légale** | Vérifier / saisir **Raison sociale**, **ICE**, **Identifiant fiscal (IF)**, **Registre de commerce (RC)**, **Patente**, **CNSS** (valeurs fictives) → **Enregistrer** | « Enregistré » ; valeurs conservées après rechargement | |
| 1.2 | admin | idem, carte **Coordonnées et banque** | **Adresse**, **Ville**, **Téléphone**, **E-mail**, **Banque**, **RIB** → **Enregistrer** | « Enregistré » | |
| 1.3 | admin | Paramètres › Société › **Identité visuelle** | **Logo principal (horizontal)** → `altima-logo-horizontal@2x.png` | Aperçu affiché, « Taille recommandée : 480 × 120 px (PNG transparent) » ; logo dans la barre du haut de l'ERP et l'en-tête du site public ; avant l'envoi du vertical, aussi sur la page de connexion et les PDF (repli) | |
| 1.4 | admin | idem | **Logo vertical / carré** → `altima-logo-vertical@2x.png` | Aperçu ; « 400 × 400 px » ; page de connexion et en-tête des nouveaux PDF | |
| 1.5 | admin | idem | **Logo pour fond sombre** → `altima-logo-inverse@2x.png` | Aperçu sur fond sombre ; utilisé en thème sombre | |
| 1.6 | admin | idem | **Symbole / mini-logo** → `altima-symbole@2x.png` | Aperçu ; menu latéral replié, en-tête sur téléphone, filigrane léger des PDF | |
| 1.7 | admin | idem | **Logo monochrome** → `altima-logo-monochrome@2x.png` | Aperçu ; en tête du ticket 80 mm | |
| 1.8 | admin | idem | **Favicon** → `favicon.ico` | Icône visible dans l'onglet du navigateur (ERP et site) | |
| 1.9 | admin | idem | **Icône d'application 180 px** → `altima-icone-app-180.png` ; **Icône d'application 512 px** → `altima-icone-app-512.png` | Aperçus ; raccourci « Ajouter à l'écran d'accueil » du téléphone avec l'icône Altima | |
| 1.10 | admin | idem, un emplacement rempli | **Remplacer** par un autre fichier, puis **Supprimer** | Remplacement immédiat ; après suppression, le repli s'affiche (logo principal, sinon nom de la société) — jamais d'image cassée | |
| 1.11 | admin | idem | Envoyer un fichier .txt ou .svg puis une image trop lourde | Refus : « Ce format de fichier n'est pas accepté ici » / « Fichier trop lourd » | |
| 1.11 bis | admin | Ventes › Factures, une facture validée | Ouvrir le PDF, changer le **Logo vertical / carré**, rouvrir le même PDF | PDF strictement identique (ancien logo) : le document validé est figé ; un nouveau document prend le nouveau logo | |
| 1.12 | admin | Paramètres › TVA et conditions, onglet **TVA** | Contrôler les taux | 20 % (badge **Par défaut**), 14 %, 10 %, 7 %, 0 % | |
| 1.13 | admin | idem, onglet **Numérotation** | Lire les préfixes | DV, CMD, BL, FA, AV, BC, BR, FF, ENC… format `FA-2026-00001` ; colonne **Prochain numéro** | |
| 1.14 | admin | Paramètres › Comptabilité et conformité › **Conformité** › **Droit de timbre** | **Appliquer le droit de timbre** coché ; **Taux (%)** 0,25 ; **Arrondi** Au centime ; **Minimum (MAD)** vide ; **Ajouté au montant payé par le client** coché → **Enregistrer** | Exemple affiché : 1 230,00 → 3,08 MAD | |
| 1.15 | tous | Page Connexion, puis formulaire utilisateur | Icône œil **Afficher le mot de passe** | Le mot de passe devient lisible puis se masque à nouveau | |

**Comment l'expliquer à Amine :** « Tu remplis une seule fois l'identité de la société et tes logos ; ils
apparaissent partout tout seuls : écrans, factures, site internet. Si un logo manque, le logiciel met le logo principal à la place. »

## B2. Utilisateurs et rôles

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 2.1 | admin | Paramètres › Utilisateurs et rôles, onglet **Utilisateurs** | Lire la liste | Les 8 comptes, chacun avec son rôle (Administrateur, Acheteur, Magasinier, Responsable stock, Commercial, Caissier, Comptable, Livreur) | |
| 2.2 | admin | idem → **Nouvel utilisateur** | **E-mail** recette.test@demo.ma ; **Nom** Test Recette ; **Mot de passe** (fourni séparément) ; **Langue** Français ; **Rôles** Commercial → **Enregistrer** | Utilisateur créé ; il se connecte et ne voit que les menus du Commercial | |
| 2.3 | admin | onglet **Rôles** | Ouvrir **Livreur** | **Permissions** : Livrer (ma tournée) | |
| 2.4 | livreur | — | Se connecter | Seul le menu **Livraisons › Ma tournée** est visible | |
| 2.5 | magasin | Stock › Niveaux de stock | Lire les colonnes | Pas de colonne **CUMP** ni **Valeur** (pas de valorisation pour le magasinier) | |
| 2.6 | caisse | — | Se connecter | Menus **Caisse et paiements** (Vente comptoir, Tickets de caisse…) ; pas de Paramètres | |
| 2.7 | admin | Utilisateurs → Test Recette | Désactiver le compte → **Enregistrer** | Connexion de recette.test@demo.ma refusée | |

**Comment l'expliquer à Amine :** « Chaque employé a un rôle qui décide de ce qu'il voit : le magasinier ne voit
pas les prix d'achat, le livreur ne voit que sa tournée. »

## B3. Catalogue

### B3a. Catégories, unités, site

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 3.1 | admin | Catalogue › Catégories (« Catégories et unités »), onglet **Catégories** | Consommables, Anesthésie, Diagnostic, Textile médical (**Ajouter** → **Nom** → **Enregistrer** ; réutiliser celles qui existent) | 4 catégories présentes | |
| 3.2 | admin | idem, Consommables | Cocher **Visible sur le site** ; image (photo de gants) ; description site « Gants, compresses et consommables de cabinet » → **Enregistrer** | La catégorie apparaît dans « Nos produits » sur https://altima.ma avec image et description | |
| 3.3 | admin | idem, Diagnostic | **Visible sur le site** décoché | Diagnostic absent du site | |
| 3.4 | admin | onglet **Unités** | BTE Boîte, PCE Pièce (créer si absentes) | Unités présentes | |

### B3b. Produits

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 3.5 | admin | Catalogue › Produits → **Nouveau produit** | **Nom** Rouleaux de coton salivaire (sachet de 500) ; **Catégorie** Consommables ; **Unité** Boîte ; **TVA** 20 % ; aucun suivi ; **SKU** COT-500 ; **Prix d'achat HT** 20 ; **Prix de vente HT** 35 → **Enregistrer** | Produit simple créé ; un EAN-13 interne est généré (aucun code saisi) | |
| 3.6 | admin | idem | **Nom** Gants nitrile M (boîte de 100) ; Consommables ; Boîte ; TVA 20 % ; **Suivi par lot** + **Date de péremption (DLC)** ; SKU GNT-NIT-M ; **Prix de vente HT** 60 ; **Ajouter un code…** 6119876500010 ; cocher **Mis en avant sur le site** | Fiche avec code-barres ; produit visible en avant sur le site | |
| 3.7 | admin | idem | Articaïne 4 % adrénalinée (boîte de 50 carpules) ; Anesthésie ; Boîte ; **TVA 7 %** ; lot + DLC ; ART-4-50 ; 260 ; 6119876500027 | Fiche créée | |
| 3.8 | admin | idem | Thermomètre infrarouge sans contact ; Diagnostic ; Pièce ; TVA 20 % ; **Numéros de série** ; THERM-IR ; 450 ; 6119876500034 | Fiche créée | |
| 3.9 | admin | idem → **Générer une grille** | Blouse médicale ; Textile médical ; Pièce ; TVA 20 % ; prix 120 ; **Attribut 1** Taille, **Valeurs** S, M, L ; **Attribut 2** Couleur, Blanc, Bleu → **Générer** → **Enregistrer** | « 6 variantes à créer » ; 6 variantes, chacune avec son SKU et son code-barres, prix 120,00 | |
| 3.10 | admin | Catalogue › Produits, COT-500 | **Prix de vente HT** 35 → 36 → **Enregistrer** | Nouveau prix enregistré (contrôlé au journal d'activité, étape 8.6) | |
| 3.11 | admin | Catalogue › Étiquettes | **Ajouter un produit…** ×3 (gants, articaïne, thermomètre) ; **Format** Planche A4 (24 étiquettes 70×37 mm) → **Générer le PDF** | PDF lisible, codes-barres scannables | |

**Comment l'expliquer à Amine :** « Chaque produit dit s'il faut suivre un lot et une date de péremption (gants,
anesthésiques) ou un numéro par appareil (thermomètre). Pour les vêtements, une grille crée d'un coup toutes les tailles et couleurs. »

## B4. Listes de prix et paliers

Attention : relier les types à ces listes change les prix des autres cabinets et cliniques de démonstration.
Noter les associations existantes (étape 4.1) pour les remettre à la fin de la recette.

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 4.1 | admin | Tiers › Clients → **Listes de prix par type** | Noter les associations actuelles | Noté | |
| 4.2 | admin | Catalogue › Listes de prix → **Nouvelle liste** | **Code** CAB ; **Nom** Cabinets → **Enregistrer** ; **Ajouter un prix** : gants 60 **À partir de** 1 ; gants 55 dès 10 ; gants 50 dès 50 ; articaïne 260 dès 1 ; thermomètre 450 dès 1 | 5 lignes ; colonnes **Produit**, **À partir de**, **Prix de base**, **Prix HT**, **Remise** | |
| 4.3 | admin | idem | **Code** CLI ; **Nom** Cliniques : gants 55 dès 1 ; gants 50 dès 50 ; articaïne 240 ; thermomètre 420 | 4 lignes ; Remise articaïne 7,7 % (240 vs 260) | |
| 4.4 | admin | Tiers › Clients → **Listes de prix par type** | **Cabinet dentaire** = Cabinets ; **Clinique** = Cliniques → **Enregistrer** | Associations enregistrées | |

**Comment l'expliquer à Amine :** « Les prix dépendent du type de client et de la quantité : 9 boîtes de gants à
60 DH, 20 boîtes à 55 DH, 50 boîtes à 50 DH. Le commercial n'a rien à calculer. »

## B5. Clients et fournisseurs

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 5.1 | admin | Tiers › Fournisseurs → **Nouveau fournisseur** | **Nom** DentaPro SARL ; **ICE** 003456789000045 ; **Ville** Casablanca ; **Condition de paiement** 60 jours → **Enregistrer** | Code FR… attribué ; **Solde** 0,00 | |
| 5.2 | admin | Tiers › Clients → **Nouveau client** | **Nom** Cabinet Dr Benali ; **Type** Cabinet dentaire ; **Condition de paiement** 30 jours ; **Liste de prix** vide ; **Plafond de crédit** 5 000 → **Enregistrer** | Code CL… ; Solde 0,00 | |
| 5.3 | admin | idem | **Nom** Clinique Atlas ; **Type** Clinique ; **ICE** 001234567000089 ; 60 jours ; plafond 20 000 ; adresse 25 boulevard Zerktouni, Casablanca ; contact Dr Amina Kettani → **Enregistrer** | Client créé avec ICE (nécessaire pour une facture en caisse) | |

**Comment l'expliquer à Amine :** « La fiche client porte ses conditions : délai de paiement, liste de prix,
plafond de crédit. Tout le reste en découle automatiquement. »

## B6. Commande fournisseur

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 6.1 | achats | Achats › Commandes fournisseur → **Nouvelle commande** | **Fournisseur** DentaPro SARL ; **Entrepôt** Dépôt Casablanca ; lignes (**Qté** / **P.U. HT**) : gants 100 × 40 ; articaïne 20 × 180 ; thermomètre 5 × 250 | Pied : **Total HT** 8 850,00 · **TVA** 1 302,00 (800 + 252 + 250) · **Total TTC** 10 152,00 MAD | |
| 6.2 | achats | idem | **Enregistrer** → **Confirmer** | Statut **Brouillon** puis **Confirmée** ; colonne **Reçu** 0 | |
| 6.3 | achats | idem | **Imprimer** → Français, puis **Bilingue (FR / AR)** | PDF du bon de commande avec logo et totaux | |

**Comment l'expliquer à Amine :** « On commande au fournisseur ; rien n'entre en stock tant que la marchandise n'est pas réellement reçue. »

## B7. Réception (partielle, écarts, reliquat) et facture fournisseur

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 7.1 | magasin | Achats › Commandes fournisseur → CF-1 → **Réceptionner** | **Emplacement de rangement** A-01 ; gants lot GNT-2702 DLC 28/02/2027 **Reçu** 30 ; gants lot GNT-2709 DLC 30/09/2027 **Reçu** 32, **Refusé** 2, **Écart** Endommagé, **Motif** « 2 boîtes écrasées » | 2 lignes gants rattachées à la commande (pas d'« excédent ») | |
| 7.2 | magasin | idem | Articaïne lot ART-2706 DLC 30/06/2027 **Reçu** 18 ; **Écart** Manquant ; **Motif** « BL fournisseur : 20 annoncées, 18 livrées » ; thermomètres TH-0001, TH-0002, TH-0003 | **N° de série (3/3)** ; **Progression (reçu / attendu)** 83 / 125 | |
| 7.3 | magasin | idem | **Valider** → **Confirmer** → fenêtre **Imprimer les étiquettes ?** → **Imprimer** → **Générer le PDF** | « Réception validée » ; étiquettes avec lot et DLC | |
| 7.4 | achats | CF-1 | Lire | **Partiellement reçue** ; **Reçu** 60 / 18 / 3 ; reliquat 40 / 2 / 2 (sans recharger la page) | |
| 7.5 | compta | Stock › Niveaux de stock | Lire gants, articaïne, thermomètre | 60 · CUMP 40,00 · 2 400,00 ; 18 · 180,00 · 3 240,00 ; 3 · 250,00 · 750,00 (total de ces 3 produits 6 390,00) | |
| 7.6 | magasin | CF-1 → **Réceptionner** (R2) | A-01 ; gants lot GNT-2712 DLC 31/12/2027 **Reçu** 40 ; articaïne ART-2706 2 ; TH-0004, TH-0005 → **Valider** → **Confirmer** → **Plus tard** | **Attendu** 40 / 2 / 2 ; CF-1 **Reçue** ; stock 100 / 20 / 5 ; valeur 8 850,00 | |
| 7.7 | compta | Réception R2 → **Facture fournisseur** → fenêtre « Facture fournisseur sur plusieurs réceptions » | Cocher R1 → **Créer la facture (2 réceptions)** ; **Réf. fournisseur** DP-2026-118 ; **P.U. HT** des lignes de gants = 42 | **Total HT** 9 050,00 · **TVA** 1 342,00 · **Total TTC** 10 392,00 | |
| 7.8 | compta | idem | **Valider** → **Confirmer** | Statut **Validé** ; **Reste dû** 10 392,00 | |
| 7.9 | compta | Achats › Écarts de prix d'achat | Lire | Gants : **Écart unitaire HT** 2,00 ; **CUMP avant → après** 40,00 → 42,00 ; **Revalorisation du stock** 200,00 ; **Écart de prix** 0,00 | |
| 7.10 | compta | Stock › Niveaux de stock | Lire | Gants CUMP **42,00**, valeur 4 200,00 ; total des 3 produits **9 050,00** | |
| 7.11 | compta | Achats › Avoirs fournisseur → **Nouvel avoir (remise)** | DentaPro ; **Type** Remise ; **Réf. avoir fournisseur** DP-AV-031 ; **Motif** « Remise commerciale » ; articaïne **Qté** 1, **P.U. HT** 100 → **Enregistrer** → **Valider** → **Imputer** → **Imputer** | 100,00 HT · 7,00 TVA · **107,00 TTC** ; FF-1 **Avoirs imputés** 107,00, **Reste dû 10 285,00**, statut **Partiellement payée** ; CUMP articaïne inchangé 180,00 | |
| 7.12 | compta | Tiers › Fournisseurs | Lire DentaPro | **Solde** 10 285,00 | |

**Comment l'expliquer à Amine :** « On reçoit ce qui arrive vraiment : 60 boîtes sur 100, le reste est attendu
plus tard. Les boîtes abîmées sont refusées et notées. Quand la facture arrive 2 DH plus cher, le coût moyen du stock est corrigé tout seul. »

## B8. Stock, mouvements, historique, journal d'activité

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 8.1 | stock | Stock › Niveaux de stock | Rechercher GNT-NIT-M, clic sur la ligne | **Physique** 100 / **Réservé** 0 / **Disponible** 100 ; détail par **Emplacement**, **Lot**, **DLC** : GNT-2702 30, GNT-2709 30, GNT-2712 40 | |
| 8.2 | stock | Stock › Mouvements (« Journal des mouvements ») | Filtrer sur GNT-NIT-M | Entrées R1 (+30, +30) et R2 (+40), chacune avec son document | |
| 8.3 | stock | Stock › Alertes, carte **Péremptions à venir** | Lire | Lot GNT-2702, DLC 28/02/2027 | |
| 8.4 | stock | Stock › Rappel de lot | **N° de lot ou de série (ou scannez un GS1)…** ART-2706 | **Réceptions (fournisseur)** DentaPro 18 puis 2 ; **Stock restant** 20 ; ne pas cliquer **Bloquer le lot** | |
| 8.5 | admin | Paramètres › Journal d'activité | Filtrer **Document ou numéro** = n° de FF-1 | Validation de FF-1 par compta, date, heure ; aucune ligne modifiable | |
| 8.6 | admin | idem | Filtrer sur le produit COT-500 | Modification du prix : ancienne valeur 35 → nouvelle 36, utilisateur admin | |

**Comment l'expliquer à Amine :** « Chaque boîte qui entre ou sort laisse une trace, avec le document et la
personne. Rien ne peut être effacé : on sait toujours qui a fait quoi. »

## B9. Transfert, ajustement, inventaire

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 9.1 | stock | Stock › Transferts → **Nouveau transfert** | **Depuis** / **Vers** Dépôt Casablanca ; gants lot GNT-2712 « A-01 · GNT-2712 » → **Destination** A-02 ; **Quantité** 10 → **Valider** → **Confirmer** | GNT-2712 : A-01 30, A-02 10 ; total gants inchangé 100 | |
| 9.2 | stock | Stock › Ajustements → **Nouvel ajustement** | **Motif** Casse ; articaïne A-01 lot ART-2706 ; **Sortie** ; **Quantité** 1 → **Valider** → **Confirmer** | Articaïne **19** ; CUMP 180,00 ; valeur −180,00 | |
| 9.3 | stock | Stock › Inventaires → **Nouvel inventaire** | **Portée** Inventaire tournant → **Démarrer** ; scanner A-01 ; gants lot GNT-2702 **Quantité** 29 → **Valider** → **Confirmer** | **Théorique** 30, **Compté** 29, **Écart** −1 ; gants **99** | |
| 9.4 | compta | Stock › Niveaux de stock | Lire | Gants 99 × 42 = 4 158,00 ; articaïne 19 × 180 = 3 420,00 ; thermomètre 5 × 250 = 1 250,00 → **8 828,00** | |

**Comment l'expliquer à Amine :** « Déplacer, casser ou recompter du stock passe toujours par un document validé :
le stock affiché correspond à ce qu'il y a réellement sur les étagères. »

## B10. Devis

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 10.1 | ventes | Ventes › Devis → **Nouveau devis** | **Client** Cabinet Dr Benali ; GNT-NIT-M **Qté** 9 | **P.U. HT** 60,00 (palier dès 1) | |
| 10.2 | ventes | idem | Qté gants → 20 ; ajouter ART-4-50 × 5 ; THERM-IR × 1 | **P.U. HT** gants passe à **55,00** ; **Total HT** 2 850,00 · **TVA** 401,00 · **Total TTC** 3 251,00 | |
| 10.3 | ventes | idem | **Enregistrer** → **Marquer comme envoyé** → **Accepter** ; **Imprimer** | Statuts Brouillon → Envoyé → Accepté ; PDF avec récapitulatif TVA 20 % (1 550,00 / 310,00) et 7 % (1 300,00 / 91,00) | |

**Comment l'expliquer à Amine :** « Le devis prend tout seul les prix du cabinet et le palier de quantité : à 20 boîtes, la boîte passe de 60 à 55 DH. »

## B11. Commande client et plafond

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 11.1 | ventes | DV-1 → **Transformer en commande** | **Entrepôt** Dépôt Casablanca → **Transformer en commande** → **Confirmer** | CC-1 **Confirmée** ; **Encours** Benali 3 251,00 ; devis **Transformé** | |
| 11.2 | ventes | Stock › Niveaux de stock | Lire | Gants 99 / **20** / **79** ; articaïne 19 / 5 / 14 ; thermomètre 5 / 1 / 4 | |

## B12. Bon de livraison (BL)

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 12.1 | ventes | Ventes › Commandes client → CC-1 → **Préparer la livraison** | Lire la colonne **Lot** | Gants **GNT-2702** (DLC la plus proche) 20 ; articaïne ART-2706 5 | |
| 12.2 | ventes | idem | « **Scannez chaque article préparé…** » : 20 gants, 5 articaïne, thermomètre TH-0001 | **Préparé** 26 / 26 | |
| 12.3 | ventes | idem | **Valider** → **Confirmer** ; **Imprimer** | BL-1 **Validé** ; GNT-2702 29 → 9 ; ART-2706 19 → 14 ; TH-0001 sorti ; réservé remis à 0 | |

## B13. Facture

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 13.1 | ventes | BL-1 → **Facturer** → **Émettre** | — | FA-1 **Émise** ; 2 850,00 / 401,00 / **3 251,00** ; **Échéance** date + 30 jours ; **Reste dû** 3 251,00 | |
| 13.2 | ventes | FA-1 → **Imprimer** (Français / Arabe / Bilingue) | — | Mentions légales société (ICE, IF, RC…) et ICE client absent (Benali n'en a pas) ; récapitulatif par taux | |
| 13.3 | ventes | FA-1 | Essayer de modifier une ligne | Impossible : une facture émise ne se modifie plus (correction par avoir) | |

## B14. Avoir, plafond et paiement (l'avoir passe avant l'encaissement pour que les soldes s'enchaînent)

### B14a. Avoir

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 14.1 | ventes | Ventes › Factures → FA-1 → **Créer un avoir** | Ligne gants **Qté** 2 ; **Motif** Geste commercial ; décocher **Remettre les articles en stock (retour client)** → **Créer** | Avoir brouillon 110,00 / 22,00 / **132,00** ; le commercial ne peut pas l'émettre | |
| 14.2 | compta | Ventes › Avoirs → avoir Benali → **Émettre l'avoir** | — | AV-1 **Émise** ; FA-1 **Avoirs** 132,00, **Reste dû 3 119,00** ; encours Benali 3 119,00 ; stock gants inchangé (79 après BL-1) | |

### B14b. Plafond de crédit

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 14.3 | ventes | Ventes › Commandes client → **Nouvelle commande** | Benali ; THERM-IR × 4 (450) ; ART-4-50 × 10 (260) → **Enregistrer** → **Confirmer** | 4 400,00 / 542,00 / **4 942,00** ; fenêtre **Plafond de crédit dépassé** : Encours 3 119,00 · opération 4 942,00 · après 8 061,00 · Plafond 5 000,00 ; pas de dérogation possible pour le commercial | |
| 14.4 | ventes | idem | **Annuler** → **Annuler la commande** | Statut **Annulé** ; encours inchangé 3 119,00 | |
| 14.5 | ventes | **Nouvelle commande** Benali | THERM-IR × 1 ; ART-4-50 × 2 → **Enregistrer** → **Confirmer** → **Préparer la livraison** (TH-0003, 2 × ART-2706) → **Valider** → **Facturer** → **Émettre** | 970,00 / 126,40 (90 + 36,40) / **1 096,40** ; FA-2 ; **Encours** Benali **4 215,40** | |

### B14c. Encaissements

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 14.6 | compta | Caisse et paiements › Paiements → **Nouvel encaissement** | **Client** Benali ; **Mode** Chèque ; **Montant** 3 000 ; **N° de chèque** 4521873 ; FA-1 **Imputé** 3 000 → **Enregistrer** | Pas de timbre (chèque) ; FA-1 reste 119,00, **Partiellement payée** | |
| 14.7 | compta | **Nouvel encaissement** | Benali ; **Mode** Espèces ; **Montant** 1 215,40 | « Droit de timbre : 3,04 à ajouter — total à recevoir 1 218,44 » ; imputation FA-1 119,00 + FA-2 1 096,40 ; **Avance** 0,00 | |
| 14.8 | compta | idem → **Enregistrer** ; Tiers › Clients → Benali → **Relevé** | — | FA-1 et FA-2 **Payée** ; « Solde final au … » **0,00** ; encours 0,00 | |

**Comment l'expliquer à Amine :** « Le client paie en plusieurs fois et de plusieurs façons ; chaque paiement
solde les factures les plus anciennes. En espèces, le timbre de 0,25 % est ajouté et isolé pour la déclaration. Et
si le client dépasse son plafond, la commande est bloquée avant de livrer. »

## B15. Livraison (commande Clinique Atlas)

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 15.1 | ventes | **Nouvelle commande** Clinique Atlas | Gants × 50 ; articaïne × 4 ; thermomètre × 1 → **Enregistrer** → **Confirmer** | Prix liste Cliniques : gants **50,00** (palier dès 50), articaïne 240, thermomètre 420 → 3 880,00 / 651,20 (500 + 67,20 + 84) / **4 531,20** | |
| 15.2 | ventes | **Préparer la livraison** | Scanner ; thermomètre TH-0002 | Lots proposés FEFO : **9 GNT-2702 + 30 GNT-2709 + 11 GNT-2712** ; ART-2706 4 ; 55 / 55 | |
| 15.3 | ventes | **Valider** → **Facturer** → **Émettre** | — | FA-3 4 531,20 TTC, échéance + 60 jours | |
| 15.4 | ventes | BL → **Expédier** (ou Livraisons › Expéditions → **Nouvelle expédition**) | Cocher le BL Atlas ; **Adresse** 25 boulevard Zerktouni ; **Ville** Casablanca ; **Contact** Dr Amina Kettani ; **Mode** Livreur interne ; **Livreur** (celui de livreur@demo.ma) → **Créer l'expédition** → **Marquer prête** ; **Bordereau** | **Montant à encaisser** proposé **4 542,53** (4 531,20 + timbre 11,33) ; statut À préparer → Prête | |
| 15.5 | livreur | Livraisons › Ma tournée | Carte Clinique Atlas → **Démarrer** → **Livrée** ; **Nom du réceptionnaire** ; **Signature** ; **Montant encaissé** 4 542,53 ; **Mode** Espèces → **Valider la livraison** | « Livraison enregistrée » | |
| 15.6 | compta | Livraisons › Remises des fonds → **Créer la remise** | **Remis** 4 542,53 → **Valider la remise** | **Attendu** 4 542,53 ; **Écart** 0,00 ; paiement **Montant** 4 531,20 + **Droit de timbre** 11,33 ; FA-3 **Payée** ; Atlas solde 0,00 | |
| 15.7 | ventes | Stock › Niveaux de stock | Lire | Gants **29** (GNT-2712 : 29) ; articaïne **8** ; thermomètres **2** (TH-0004, TH-0005) | |

**Comment l'expliquer à Amine :** « Le livreur voit sur son téléphone où aller et combien encaisser, fait signer le
client, puis remet l'argent au bureau. Le logiciel vérifie que la somme remise correspond à la somme encaissée. »

## B16. Caisse / point de vente

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 16.1 | caisse | Caisse et paiements › Vente comptoir | « Caisse fermée » → **Ouvrir la caisse** → **Fond de caisse** 500 → **Ouvrir la caisse** | Session ouverte | |
| 16.2 | caisse | idem | Scanner thermomètre (série TH-0004) ; gants quantité 5 ; client « Client comptoir (anonyme) » | Prix de base : 450 + 5 × 60 → **Total HT** 750,00 · **TVA** 150,00 · **Total à payer** 900,00 | |
| 16.3 | caisse | **Payer** (F9) ; **Document** Ticket | **Carte bancaire** 500 ; **+ Payer le reste avec un autre mode** → **Espèces**, **Montant reçu** 500 → **Encaisser** | **Droit de timbre** 1,00 ; total 901,00 ; **Monnaie à rendre 99,00** ; « Vente enregistrée » ; **Imprimer le ticket** | |
| 16.4 | caisse | **Nouvelle vente** → **Client** (F3) Clinique Atlas | Scanner thermomètre TH-0005 ; **Document** **Facture** ; **Carte bancaire** 504 → **Encaisser** | Prix liste Cliniques 420 → 420,00 / 84,00 / **504,00** ; facture au nom d'Atlas avec son ICE ; pas de timbre (carte) | |
| 16.5 | caisse | idem | **Document** Facture avec « Client comptoir (anonyme) » | Refus : « Facture : choisissez un client avec ICE (F3). » | |
| 16.6 | caisse | **Retour** (F8) | **Ticket ou facture** = n° du ticket 16.3 → gants **Qté** 1 ; **Motif** « Boîte abîmée » ; **Remettre en stock** coché ; **Rembourser sur la carte** | « Retour enregistré » ; avoir 60,00 / 12,00 / **72,00** ; **Imprimer l'avoir** ; gants +1 (lot GNT-2712) | |
| 16.7 | caisse | Sessions de caisse → session ouverte → **Clôturer la caisse** | **Espèces comptées** 900 | **Fond de caisse** 500,00 ; **Espèces attendues 901,00** ; carte 932,00 (500 + 504 − 72) ; **Écart −1,00** → « Caisse clôturée » | |

**Comment l'expliquer à Amine :** « Au comptoir, on scanne, on encaisse en carte ou en espèces, on donne un ticket
ou une facture si le client a un ICE. Le soir, on compte la caisse : le logiciel montre tout de suite s'il manque de l'argent. »

## B17. Tableau de bord et contrôles finaux

Augmentation attendue par rapport au relevé B0 (si tout est fait le même mois).

| N° | Compte | Chemin | Indicateur | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 17.1 | admin | Vue d'ensemble › Tableau de bord | **CA du mois** | **+ 8 700,00** = 2 850 + 970 + 3 880 + 750 + 420 − 110 (AV-1) − 60 (retour) | |
| 17.2 | admin | idem | Coût des ventes | **+ 6 338,00** = gants 74 × 42 (3 108) + articaïne 11 × 180 (1 980) + thermomètres 5 × 250 (1 250) | |
| 17.3 | admin | idem | **Marge brute du mois** | **+ 2 362,00** (27,15 % pour ce scénario seul) | |
| 17.4 | admin | idem, top produits | CA HT net des avoirs | Gants 3 730,00 · Articaïne 2 780,00 · Thermomètre 2 190,00 (somme 8 700,00) | |
| 17.5 | compta | Stock › Niveaux de stock | Stock final | Gants **25** (lot GNT-2712, CUMP 42,00, 1 050,00) ; articaïne **8** (ART-2706, 180,00, 1 440,00) ; thermomètres **0** → **2 490,00** | |
| 17.6 | compta | Comptabilité › TVA, **TVA collectée** | du mois | **+ 1 378,60** = 401 + 126,40 + 651,20 + 150 + 84 − 22 − 12 | |
| 17.7 | compta | idem, **TVA déductible** | du mois | **+ 0,00** : réglage « déduction au paiement » (défaut) et FF-1 non payée. 1 335,00 (1 342 − 7) une fois FF-1 réglée | |
| 17.8 | compta | Comptabilité › Droit de timbre | du mois | **+ 15,37** (Benali 3,04 ; Atlas 11,33 ; comptoir 1,00), 3 encaissements | |
| 17.9 | compta | Comptabilité › Journaux comptables | Équilibre | **Écart débit − crédit** 0,00 | |
| 17.10 | compta | Tiers › Clients / Fournisseurs → **Relevé** | Soldes | Benali 0,00 ; Atlas 0,00 ; DentaPro **10 285,00** | |

Contrôle des quantités : gants 100 − 1 (inventaire) − 20 − 50 − 5 + 1 (retour) = 25 ; articaïne 20 − 1 − 5 − 2 − 4 = 8 ;
thermomètres 5 − 5 = 0.

**Comment l'expliquer à Amine :** « Le tableau de bord résume la journée et le mois : ce qu'on a vendu, ce que
ça nous a coûté, ce qu'on a gagné et ce qui reste en stock. Tous les chiffres viennent des documents validés. »

## B18. Site vitrine

| N° | Compte | Chemin | Champs à remplir | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 18.1 | admin | Paramètres › Site vitrine | **Afficher les prix sur le site** décoché → **Enregistrer** ; ouvrir **Voir le site** | Aucun prix sur https://altima.ma ; gants « mis en avant » visibles | |
| 18.2 | admin | idem | **Afficher les prix sur le site** coché | Prix « à partir de … DH TTC » des produits mis en avant affichés ; décocher ensuite | |
| 18.3 | admin | idem | **Afficher les mentions légales sur le site** décoché (défaut) | Pied de page : nom, adresse, téléphone, e-mail, réseaux sociaux seulement ; **ICE / RC / IF absents** | |
| 18.4 | admin | idem | **Afficher les mentions légales sur le site** coché | ICE, RC, IF affichés au pied de page ; remettre décoché | |
| 18.5 | admin | idem, liste **Nos services** | **Ajouter un service** : **Titre** Livraison en 24 h à Casablanca ; **Description** « Commandes passées avant 12 h livrées le lendemain » ; **Icône** camion ; **Ordre** 1 ; **Visible** coché → **Enregistrer** | Service affiché sur le site à la 1re place | |
| 18.6 | admin | idem | 2e service « Formation à l'utilisation », **Ordre** 2 ; puis décocher **Visible** sur le 1er | Seul le 2e reste affiché | |
| 18.7 | admin | Paramètres › Site vitrine → **Voir le site** | Lire l'en-tête et l'onglet | Logo principal, favicon Altima ; aucun nom d'un autre client ou secteur | |

**Comment l'expliquer à Amine :** « Le site internet se règle depuis l'ERP : on choisit les catégories et produits
montrés, si on affiche les prix, et les services. Pas besoin d'un informaticien. »

## B19. Exports et imports Excel / PDF

| N° | Compte | Chemin | Action | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|---|
| 19.1 | admin | Catalogue › Produits → **Exporter** | Ouvrir `produits.xlsx` | Les produits du scénario avec SKU, prix, catégorie, code-barres | |
| 19.2 | admin | idem → **Importer** | Ajouter au fichier une ligne : **Nom du produit** Bavoirs dentaires (paquet de 500), **SKU** BAV-500, **Catégorie** Consommables, **Unité** Boîte ; prix 45 | **Rapport d'importation** : 1 créé, 0 erreur ; produit visible dans la liste | |
| 19.3 | admin | idem | Réimporter le même fichier avec un SKU en double ou une catégorie inconnue | Rapport : ligne en erreur avec motif ; rien d'autre n'est cassé | |
| 19.4 | compta | Tiers › Clients → Benali → **Relevé** → **Exporter en Excel** | — | Mouvements FA-1, FA-2, AV-1, paiements ; solde 0,00 | |
| 19.5 | compta | Comptabilité › Journaux comptables → **Exporter en Excel** / **Exporter en CSV** | — | Fichier équilibré (débit = crédit) | |
| 19.6 | compta | Comptabilité › TVA → **Exporter la TVA collectée** / **Exporter le relevé des déductions** | — | Totaux identiques à l'écran | |
| 19.7 | admin | Paramètres › Journal d'activité → **Exporter** | — | Fichier Excel des actions filtrées | |
| 19.8 | stock | Stock › Rappel de lot (ART-2706) → **Exporter en CSV** | — | Réceptions, stock restant, clients livrés (Benali, Atlas) | |
| 19.9 | ventes | FA-1, BL-1, DV-1, avoir AV-1 → **Imprimer** | Français, Arabe, Bilingue | PDF corrects, logo, totaux et récapitulatif TVA identiques à l'écran | |

**Comment l'expliquer à Amine :** « Tout ce qui est à l'écran se sort en Excel ou en PDF, pour le comptable ou
pour le client. Et on peut charger un catalogue entier depuis un fichier Excel. »

## Fin de recette

- Remettre les associations **Listes de prix par type** notées à l'étape 4.1.
- Désactiver ou supprimer les données de test si demandé (ne pas supprimer de document validé).

---

# Partie C — À valider par le comptable

| N° | Point | Ce qu'il faut confirmer | Avis du comptable |
|---|---|---|---|
| C1 | Numérotation | Format `FA-2026-00001`, une séquence par type de document et par année, sans trou pour les factures et avoirs ; numéro attribué seulement à l'émission (pas au brouillon) | |
| C2 | Arrondis de TVA | TVA calculée et arrondie **par ligne** (au centime, 0,005 vers le haut), total = somme des lignes ; récapitulatif par taux sur les factures. Acceptable ou faut-il arrondir par taux ? | |
| C3 | Droit de timbre | 0,25 % sur les encaissements en espèces seulement ; arrondi au centime ; pas de minimum ; ajouté au client ; aussi sur les espèces encaissées par le livreur. Taux, assiette, arrondi et minimum à confirmer ; remboursement en espèces (retour caisse) : timbre à rendre ou non ? | |
| C4 | Avoirs clients | Avoir avec sa TVA, émis seulement par un utilisateur habilité ; imputation sur facture ou remboursement ; effet sur le CA du mois | |
| C5 | Avoirs fournisseur | Remise sur articles en stock : baisse du CUMP ou écart de prix ; avoir sans effet stock (cas AF-1) | |
| C6 | Encours et plafond | Formule de l'encours (factures non payées + commandes confirmées non facturées − avances − avoirs) et blocage à la confirmation | |
| C7 | TVA déductible | Réglage « déduction au paiement » activé par défaut (TVA déductible prise le mois du paiement) ; régime des débits / encaissements | |
| C8 | Écarts de prix d'achat | Part en stock → revalorisation du CUMP ; part déjà vendue → compte d'écart | |
| C9 | Valorisation du stock | CUMP global tous entrepôts, 4 décimales ; sorties au CUMP du moment ; casse et inventaire valorisés au CUMP | |
| C10 | Exports comptables | Comptes du plan comptable (CGNC) et codes journaux proposés par défaut (Paramètres › Comptabilité et conformité) ; format attendu par le logiciel comptable du cabinet | |
| C11 | Mentions légales des factures | ICE, IF, RC, Patente, CNSS, capital, adresse de la société ; ICE du client ; échéance ; mode de paiement ; mention du timbre ; pénalités de retard (loi 69-21) | |
| C12 | Délais de paiement | Délai par défaut 60 jours (loi 69-21) ; amendes de retard informatives 3 % le 1er mois puis 0,85 % par mois | |
| C13 | Facture en caisse | Ticket sans ICE, facture seulement avec un client ayant un ICE | |
| C14 | Archivage PDF immuable | Conservation d'une copie PDF figée (avec empreinte) de chaque document validé, consultable telle qu'émise. En place : le PDF d'un document validé est figé à la validation (empreinte SHA-256) et toujours réimprimé à l'identique, même après un changement de logo ou d'adresse ; seuls les brouillons sont régénérés. **À faire valider par le comptable** (durée de conservation, export des archives) | |
| C15 | Clôture de période | Date de verrouillage : plus aucun document créé, modifié ou annulé avant cette date | |
| C16 | Écart de caisse | Traitement comptable des écarts de clôture de caisse (−1,00 dans le scénario) | |
| C17 | Remises des fonds livreur | Écart de remise, timbre sur les espèces collectées | |
