> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 06 · Réception, coût moyen (CUMP), facture et avoir fournisseur

Durée estimée : 35 min

C'est le module le plus riche de la démo. Il montre ce qui se passe vraiment à l'entrepôt : une livraison
incomplète, deux lots pour le même produit, des boîtes abîmées, un manque déclaré au fournisseur, des numéros de
série, puis la facture du fournisseur à un prix différent de la commande.

## 1. À quoi ça sert

La **réception** enregistre la marchandise qui arrive du fournisseur. On la fait **au scan**, carton par carton :
le logiciel note le produit, le lot, la DLC ou le numéro de série, la quantité et l'emplacement de rangement. À la
validation, le stock augmente et le **coût moyen** des produits est recalculé. Ensuite, le comptable saisit la
**facture du fournisseur** et, s'il y en a, ses **avoirs**.

### Vocabulaire

- **Réception partielle** : on ne reçoit qu'une partie de la commande. On valide ce qui est arrivé ; le reste est attendu plus tard.
- **Reliquat** : ce qui reste à recevoir sur la commande. Exemple : 100 gants commandés, 60 acceptés → reliquat 40.
  Un reliquat **n'est pas un écart** : c'est une livraison qui n'est pas encore arrivée.
- **Lot** : numéro de fabrication. Un même produit peut arriver en plusieurs lots dans un même carton de livraison.
  Exemple : 30 boîtes de gants du lot GNT-2702 + 32 boîtes du lot GNT-2709, pour la même ligne de commande.
- **DLC** : date limite de vente du lot. Elle sert plus tard à faire sortir d'abord le lot qui périme le plus tôt (FEFO).
- **Numéro de série** : un numéro par unité. Exemple : 3 thermomètres → TH-0001, TH-0002, TH-0003.
- **Écart** : un problème constaté à la réception, déclaré par le magasinier, avec un motif :
  - **Endommagé** : la marchandise est arrivée abîmée et on la refuse. Exemple : 32 boîtes reçues, 2 écrasées → **Refusé** 2 → 30 acceptées.
    Les boîtes refusées **n'entrent pas en stock**.
  - **Manquant** : le fournisseur annonçait plus que ce qui est arrivé. Exemple : son bon de livraison annonce 20 articaïnes, il n'y en a que 18.
    On le déclare pour garder une trace (réclamation). Les 2 restent attendues sur la commande.
  - **Excédent** (calculé tout seul) et **Non conforme** existent aussi, mais ne servent pas dans cette démo.
- **Emplacement** : l'endroit où l'on range (ici A-01). Le quai QUAI n'est qu'une proposition.
- **Étiquettes de réception** : une étiquette par article reçu, avec le lot et la DLC, à coller sur les boîtes.
- **CUMP (coût unitaire moyen pondéré)** : le coût d'achat moyen d'un produit en stock. Il sert à calculer la marge.
  Formule à chaque entrée :

  > **CUMP = (valeur du stock + valeur de l'entrée) / (quantité en stock + quantité entrée)**

  Exemple : 10 boîtes à 100,00 en stock, on en reçoit 20 à 115,00 → (1 000 + 2 300) / 30 = **110,00**.
- **Facture fournisseur** : la facture envoyée par le fournisseur. Elle se crée **à partir des réceptions**. Une
  facture peut regrouper plusieurs réceptions (ici R1 + R2).
- **Écart de prix d'achat** : le fournisseur facture à un autre prix que celui de la réception. Pour les unités encore
  en stock, la différence corrige le CUMP (on parle de **revalorisation du stock**). Pour les unités déjà vendues,
  elle va en écart de prix.
- **Avoir fournisseur** : document du fournisseur qui diminue ce qu'on lui doit (ici une remise commerciale).
  On l'**impute** sur sa facture.

## 2. Avec quel compte

| Étapes | Compte |
|---|---|
| Réceptions R1 et R2 | `magasin@md-guide.test` (Magasinier) — il ne voit pas les coûts |
| Contrôle du CUMP, facture FF-1, avoir AF-1 | `compta@md-guide.test` (Comptable) |

Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.
Pour changer de compte : **Compte › Se déconnecter**, puis se reconnecter.

Codes à coller dans les champs de scan : voir [00-vue-ensemble.md §8](00-vue-ensemble.md#8-saisir-les-codes-sans-lecteur-de-codes-barres).

## 3. Étapes à refaire

### 3.1 Réception R1 (partielle) — `magasin@`

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | **Achats › Commandes fournisseur** → ligne DentaPro | **Réceptionner** | Une réception **Brouillon** s'ouvre, une carte par ligne avec **Attendu** : gants 100, articaïne 20, thermomètre 5 | |
| 2 | Réception R1 | **Emplacement de rangement** → **A-01** | Les lignes seront rangées en A-01 | |
| 3 | idem | **Scannez les articles reçus…** → code gants lot GNT-2702 ; **Reçu** 30 | Carte gants : **Lot** GNT-2702, **DLC** 28/02/2027, **Reçu** 30 | |
| 4 | idem | Scanner le code gants lot GNT-2709 ; **Reçu** 32 | Une 2ᵉ carte s'ouvre pour ce lot, **rattachée à la même ligne de commande** (aucun message d'excédent) ; DLC 30/09/2027 | |
| 5 | idem, carte GNT-2709 | **Refusé** 2 | L'**Écart** passe tout seul à **Endommagé** ; le **Motif** devient obligatoire | |
| 6 | idem | **Motif** → « 2 boîtes écrasées à la livraison » (bouton **Photo** facultatif) | Motif enregistré | |
| 7 | idem | Scanner le code articaïne lot ART-2706 ; **Reçu** 18 | Carte articaïne, lot ART-2706, DLC 30/06/2027 | |
| 8 | idem, carte articaïne | **Écart** → **Manquant** ; **Motif** → « BL fournisseur : 20 annoncées, 18 livrées » | Écart Manquant enregistré | |
| 9 | idem | Scanner TH-0001, TH-0002, TH-0003 (ou champ **Ajouter un n° de série…**) | Carte thermomètre : **N° de série (3/3)**, **Reçu** 3 | |
| 10 | idem | Contrôler avant de valider | Toutes les cartes en **A-01** ; bandeau **Progression (reçu / attendu)** : **83 / 125** (30 + 32 + 18 + 3, boîtes refusées comprises) ; seules les cartes GNT-2709 (Endommagé) et articaïne (Manquant) ont un écart | |
| 11 | idem | **Valider** → « Valider la réception ? » → **Confirmer** | Message « Réception validée » ; fenêtre **Imprimer les étiquettes ?** : **81** étiquettes proposées (60 + 18 + 3) | |
| 12 | Fenêtre étiquettes | **Imprimer** | Écran **Étiquettes** prérempli avec les lots GNT-2702, GNT-2709, ART-2706, leurs DLC et quantités | |
| 13 | Écran **Étiquettes** | **Générer le PDF** | Le PDF des étiquettes s'ouvre | |
| 14 | **Achats › Réceptions** → R1 | Ouvrir R1 | Statut **Validé** ; GNT-2709 **Endommagé** ; articaïne **Manquant**, reçu 18 ; GNT-2702 et thermomètres **sans écart** | |
| 15 | **Achats › Commandes fournisseur** → CF-1 | Ouvrir la commande (sans recharger la page) | Statut **Partiellement reçue** ; colonne **Reçu** : gants **60**, articaïne **18**, thermomètre **3** (à jour tout de suite) | |

**Ce qui s'est passé pour chaque produit après R1**

| Produit | Arrivé | Refusé | Accepté (en stock A-01) | Écart déclaré | Reliquat sur la commande |
|---|---|---|---|---|---|
| Gants | 30 (GNT-2702) + 32 (GNT-2709) = 62 | 2 (GNT-2709) | **60** (30 + 30) | Endommagé 2 | **40** |
| Articaïne | 18 (ART-2706) | 0 | **18** | Manquant 2 (trace pour le fournisseur) | **2** |
| Thermomètre | 3 (TH-0001 à 0003) | 0 | **3** | aucun | **2** |

Points à remarquer :

- Les gants et les thermomètres ne sont **pas** marqués « Manquant » : il en manque, mais c'est une livraison
  partielle. Le reste devient simplement le **reliquat**.
- Le « Manquant » de l'articaïne est une déclaration du magasinier. Il ne ferme pas la ligne : les 2 articaïnes
  restent attendues et arrivent en R2.

### 3.2 Contrôle du CUMP après R1 — `compta@`

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 16 | **Compte › Se déconnecter** → connexion `compta@` → **Stock › Niveaux de stock** | Lire les colonnes **Physique**, **Réservé**, **Disponible**, **CUMP**, **Valeur** | Gants 60 · 40,00 · 2 400,00 ; articaïne 18 · 180,00 · 3 240,00 ; thermomètre 3 · 250,00 · 750,00 ; carte **Valeur du stock (CUMP)** **6 390,00** MAD | |

### 3.3 Réception R2 (le reliquat) — `magasin@`

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 17 | Connexion `magasin@` → **Achats › Commandes fournisseur** → CF-1 | **Réceptionner** | Nouvelle réception R2 : **Attendu** gants **40**, articaïne **2**, thermomètre **2** | |
| 18 | Réception R2 | **Emplacement de rangement** A-01 ; scanner gants lot GNT-2712 → **Reçu** 40 | Carte GNT-2712, DLC 31/12/2027 | |
| 19 | idem | Scanner 2 fois l'articaïne lot ART-2706 | Articaïne **Reçu** 2 | |
| 20 | idem | Scanner TH-0004 et TH-0005 | **N° de série (2/2)** | |
| 21 | idem | **Valider** → **Confirmer** → fenêtre étiquettes : **Plus tard** | « Réception validée » | |
| 22 | **Achats › Commandes fournisseur** → CF-1 | Ouvrir | Statut **Reçue** ; **Reçu** 100 / 20 / 5 | |
| 23 | Connexion `compta@` → **Stock › Niveaux de stock** | Lire | Gants 100 · 40,00 · 4 000,00 ; articaïne 20 · 180,00 · 3 600,00 ; thermomètre 5 · 250,00 · 1 250,00 ; **Valeur du stock (CUMP)** **8 850,00** | |

Les étiquettes de R2 peuvent être imprimées plus tard avec le bouton **Étiquettes** de la réception validée.

### 3.4 Facture fournisseur FF-1 (regroupe R1 + R2) — `compta@`

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 24 | **Achats › Réceptions** → R2 (DentaPro, Validé) | **Facture fournisseur** | Fenêtre « Facture fournisseur sur plusieurs réceptions » : « Ce fournisseur a d'autres réceptions validées pas encore facturées. Cochez celles que couvre sa facture. » ; R2 est déjà cochée | |
| 25 | Fenêtre | Cocher aussi **R1** → **Créer la facture (2 réceptions)** | Facture **Brouillon** : une ligne par lot reçu (3 lignes gants : 30 GNT-2702, 30 GNT-2709, 40 GNT-2712 ; 2 lignes articaïne : 18 et 2 ; 2 lignes thermomètre : 3 et 2) ; **Total HT** 8 850,00 · **TVA** 1 302,00 · **Total TTC** 10 152,00 | |
| 26 | Facture brouillon | **Réf. fournisseur** → DP-2026-118 | | |
| 27 | idem | **P.U. HT** des 3 lignes de gants → **42** (au lieu de 40) | **Total HT** 9 050,00 · **TVA** 1 342,00 · **Total TTC** 10 392,00 MAD | |
| 28 | idem | **Valider** → « Valider la facture fournisseur ? » → **Confirmer** | Statut **Validé** ; **Reste dû** 10 392,00 MAD | |
| 29 | **Achats › Écarts de prix d'achat** | Lire les lignes | Une ligne par lot de gants ; **Écart unitaire HT** 2,00 ; **CUMP avant → après** jusqu'à **42,00** ; **Revalorisation du stock** 200,00 au total (60 + 60 + 80) ; **Écart de prix** 0,00 (tout le stock est encore là) | |
| 30 | **Stock › Niveaux de stock** | Lire (sans recharger la page) | Gants **CUMP 42,00**, valeur 4 200,00 ; **Valeur du stock (CUMP)** **9 050,00** MAD | |

Point connu (mineur) : la facture FF-1 n'affiche pas de lien vers les écarts de prix quand tout l'écart est passé
dans le CUMP. Passez par le menu **Achats › Écarts de prix d'achat** (étape 29).

### 3.5 Avoir fournisseur AF-1 — `compta@`

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 31 | **Achats › Avoirs fournisseur** | **Nouvel avoir (remise)** → **Fournisseur** DentaPro SARL ; **Type** **Remise** ; **Réf. avoir fournisseur** DP-AV-031 ; **Motif** « Remise commerciale sur l'articaïne » | | |
| 32 | idem | Scanner l'articaïne (6119876500027) ; **Qté** 1 ; **P.U. HT** 100 | La ligne s'ajoute ; **Total HT** 100,00 · **TVA** 7,00 · **Total TTC** 107,00 MAD | |
| 33 | idem | **Enregistrer** → **Valider** → « Valider cet avoir fournisseur ? » → **Confirmer** | **Disponible** 107,00 MAD ; lien **Écart de prix** −100,00 MAD | |
| 34 | idem | **Imputer** → fenêtre **Imputer …** (répartition automatique sur FF-1) → **Imputer** | Carte **Factures soldées par cet avoir** : FF-1, 107,00 | |
| 35 | **Stock › Niveaux de stock** | Lire l'articaïne | CUMP **180,00** inchangé ; valeur du stock toujours **9 050,00** | |
| 36 | **Achats › Factures fournisseur** → FF-1 | Ouvrir | Statut **Partiellement payée** ; **Avoirs imputés** 107,00 MAD ; **Reste dû** **10 285,00** MAD | |
| 37 | **Tiers › Fournisseurs** | Lire la colonne **Solde** | DentaPro SARL : **10 285,00** | |

À éviter dans ce scénario : le bouton **Avoir (remise)** affiché sur la facture FF-1. Cet avoir serait rattaché aux
réceptions et baisserait le CUMP de l'articaïne ; les chiffres de la suite ne tomberaient plus juste.

## 4. Résultat attendu

### Quantités

| Produit | Commandé | R1 accepté | R2 | Total en stock | Lots / séries en A-01 |
|---|---|---|---|---|---|
| Gants | 100 | 60 | 40 | **100** | GNT-2702 : 30 · GNT-2709 : 30 · GNT-2712 : 40 |
| Articaïne | 20 | 18 | 2 | **20** | ART-2706 : 20 |
| Thermomètre | 5 | 3 | 2 | **5** | TH-0001 à TH-0005 |

Commande CF-1 : **Confirmée** → **Partiellement reçue** (après R1) → **Reçue** (après R2).

### CUMP pas à pas

Formule : **CUMP = (valeur du stock + valeur de l'entrée) / (quantité en stock + quantité entrée)**.

**Gants**

| Étape | Stock avant (qté · valeur) | Entrée | Calcul | Stock après (qté · valeur) | CUMP |
|---|---|---|---|---|---|
| R1 | 0 · 0,00 | 60 × 40,00 = 2 400,00 | (0 + 2 400) / (0 + 60) | 60 · 2 400,00 | **40,00** |
| R2 | 60 · 2 400,00 | 40 × 40,00 = 1 600,00 | (2 400 + 1 600) / (60 + 40) | 100 · 4 000,00 | **40,00** |
| FF-1 (écart de prix +2,00) | 100 · 4 000,00 | 100 × 2,00 = +200,00 (pas de quantité en plus) | (4 000 + 200) / 100 | 100 · 4 200,00 | **42,00** |

Les 2 boîtes refusées n'entrent ni dans la quantité ni dans la valeur.

**Articaïne**

| Étape | Stock avant | Entrée | Calcul | Stock après | CUMP |
|---|---|---|---|---|---|
| R1 | 0 · 0,00 | 18 × 180,00 = 3 240,00 | 3 240 / 18 | 18 · 3 240,00 | **180,00** |
| R2 | 18 · 3 240,00 | 2 × 180,00 = 360,00 | (3 240 + 360) / 20 | 20 · 3 600,00 | **180,00** |
| FF-1 | facturé au même prix | 0,00 | — | 20 · 3 600,00 | **180,00** |
| AF-1 (remise 100,00 HT) | sans effet sur le stock | — | — | 20 · 3 600,00 | **180,00** |

**Thermomètre** : R1 3 × 250,00 = 750,00 ; R2 + 2 × 250,00 → 5 · 1 250,00 ; CUMP **250,00** du début à la fin.

**Valeur totale du stock** : 6 390,00 (après R1) → 8 850,00 (après R2) → **9 050,00** (après FF-1 et après AF-1).

### Facture, avoir et solde fournisseur

| Document | HT | TVA | TTC |
|---|---|---|---|
| Commande CF-1 | 8 850,00 | 1 302,00 | 10 152,00 |
| Facture FF-1 (réf. DP-2026-118, gants à 42,00) | **9 050,00** | **1 342,00** | **10 392,00** |
| Avoir AF-1 (réf. DP-AV-031, remise articaïne) | 100,00 | 7,00 | **107,00** |
| **Solde dû à DentaPro** | | | 10 392,00 − 107,00 = **10 285,00** |

Détail FF-1 : gants 100 × 42,00 = 4 200,00 (TVA 840,00) ; articaïne 20 × 180,00 = 3 600,00 (TVA 252,00) ;
thermomètres 5 × 250,00 = 1 250,00 (TVA 250,00).
FF-1 : statut **Partiellement payée**, **Reste dû 10 285,00**.

Notez les numéros attribués : R1 ______ · R2 ______ · FF-1 ______ · AF-1 ______

## 5. Ce qu'il faut montrer à Amine

1. **La réception au scan reflète la réalité du quai** : deux lots pour une même ligne, des boîtes abîmées refusées,
   un manque déclaré, des numéros de série. La livraison incomplète devient un reliquat, sans fausse alerte.
2. **Le coût moyen est juste** : il est recalculé à chaque réception, puis corrigé quand le fournisseur facture plus
   cher (40,00 → 42,00). La marge de la fin de démo repose sur ce chiffre.
3. **Une facture fournisseur peut couvrir plusieurs réceptions**, et l'avoir du fournisseur se déduit de ce qu'on lui
   doit : DentaPro attend 10 285,00, ni plus ni moins.
