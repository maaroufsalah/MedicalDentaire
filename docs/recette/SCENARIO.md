> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# Scénario fil rouge — référence chiffrée de la recette

Référence unique des données et des résultats attendus. Les scripts Playwright (`frontend/e2e/demo/`), le guide
(`docs/demo/`) et `ANOMALIES.md` s'y alignent. Données entièrement fictives.

## 0. Environnement

| Élément | Valeur |
|---|---|
| URL | http://localhost:14133 (accès interne par tunnel SSH au tenant « Démo Guide », voir `docs/DEPLOY.md`) — public : https://altima.ma (Altima Solutions) |
| Entreprise de démonstration | tenant **« Démo Guide »** (slug `guide`), séparé du tenant de démo des tests E2E |
| Remise à zéro | `ssh nocido /opt/medicaldentaire/app/deploy/reset-demo.sh` (recrée l'état de départ ci-dessous) |
| Comptes | domaine `@md-guide.test` (jamais délivré) ; mot de passe unique : ligne « guide » de `/opt/medicaldentaire/recette-accounts.txt` |
| Dates | DLC fixes ci-dessous ; le guide est valable jusqu'à fin février 2027 (ensuite, décaler les DLC d'autant) |

**État de départ (après reset-demo)** : tenant vide de toute donnée métier ; un compte `admin@md-guide.test`
(Administrateur) ; rôles standard Magasinier, Responsable stock, Acheteur, Commercial, Caissier, Comptable (pas de
rôle Livreur : il est créé dans le guide) ; taux de TVA 20 / 14 / 10 / 7 / 0 % ; conditions de paiement ; plan
comptable par défaut ; entrepôt `CAS` « Dépôt Casablanca » (QUAI réception, A-01 défaut, A-02, B-01, QUAR
quarantaine) ; caisse `CAISSE-1`. Aucun produit, tiers, liste de prix ni document.

## 1. Administrateur (`admin@md-guide.test`)

- Société : **MD Distribution SARL**, ICE `002345678000012`, IF `45678912`, RC `Casablanca 456789`, Patente
  `34567812`, CNSS `7654321`, adresse 12 rue des Orangers, Casablanca, logo `frontend/e2e/demo/assets/logo-md.png`.
- TVA : taux par défaut 20 %. Droit de timbre : **activé, 0,25 %, arrondi au centime, ajouté au montant payé par le client**.
- Numérotation : conserver les préfixes proposés (noter les numéros obtenus dans le guide).
- Rôle créé : **Livreur** (permission « Livrer (ma tournée) » seulement).
- Utilisateurs créés : `magasin@` (Magasinier), `stock@` (Responsable stock), `achats@` (Acheteur), `ventes@`
  (Commercial), `caisse@` (Caissier), `compta@` (Comptable), `livreur@` (Livreur) — tous `@md-guide.test`.

## 2. Produits (admin)

Catégories créées : Consommables (gants), Anesthésie (articaïne), Diagnostic (thermomètre). Unités : `BTE` Boîte, `PCE` Pièce.

| Produit | SKU | EAN-13 | Suivi | TVA | Prix de base HT |
|---|---|---|---|---|---|
| Gants nitrile M (boîte de 100) | `GNT-NIT-M` | `6119876500010` | lot + DLC | 20 % | 60 |
| Articaïne 4 % adrénalinée (boîte de 50 carpules) | `ART-4-50` | `6119876500027` | lot + DLC | 7 % | 260 |
| Thermomètre infrarouge sans contact | `THERM-IR` | `6119876500034` | n° de série | 20 % | 450 |

Étiquettes : imprimer les étiquettes code-barres des 3 produits (PDF).

## 3. Prix (admin)

- Types de clients : **Cabinet dentaire** → liste « Cabinets » ; **Clinique** → liste « Cliniques ».
- Liste **Cabinets** : gants 60 (dès 1), **55 (dès 10)**, **50 (dès 50)** ; articaïne 260 ; thermomètre 450.
- Liste **Cliniques** : gants 55 (dès 1), 50 (dès 50) ; articaïne 240 ; thermomètre 420.

## 4. Tiers (admin)

- Fournisseur **DentaPro SARL** (ICE `003456789000045`, Casablanca, 60 jours).
- Client **Cabinet Dr Benali** : type Cabinet, 30 jours, **plafond de crédit 5 000 DH**.
- Client **Clinique Atlas** : type Clinique, 60 jours, plafond 20 000 DH.

## 5. Achats (`achats@`)

Commande fournisseur **CF-1** à DentaPro, confirmée :

| Ligne | Qté | PU HT | HT | TVA |
|---|---|---|---|---|
| Gants | 100 | 40,00 | 4 000,00 | 800,00 |
| Articaïne | 20 | 180,00 | 3 600,00 | 252,00 |
| Thermomètre | 5 | 250,00 | 1 250,00 | 250,00 |
| **Total** | | | **8 850,00** | **1 302,00** → TTC **10 152,00** |

## 6. Réception (`magasin@`, puis `achats@` / `compta@` pour la facture)

**Réception R1 (partielle, au scan, emplacement A-01)** :
- Gants : 30 lot `GNT-2702` DLC **2027-02-28** + 32 lot `GNT-2709` DLC 2027-09-30, dont **2 « Endommagé »**
  (lot GNT-2709) → acceptés **60** (reliquat 40).
- Articaïne : 18 lot `ART-2706` DLC 2027-06-30 ; écart **« Manquant » 2** (le BL fournisseur annonçait 20) → acceptés 18.
- Thermomètres : 3 numéros de série `TH-0001`, `TH-0002`, `TH-0003`.
- Étiquettes de réception imprimées. Reliquat attendu : gants 40, articaïne 2, thermomètres 2.
- CUMP après R1 : gants 40,00 (60 × 40 = 2 400) ; articaïne 180,00 (3 240) ; thermomètre 250,00 (750).

**Réception R2 (reliquat)** : gants 40 lot `GNT-2712` DLC 2027-12-31 ; articaïne 2 lot `ART-2706` ; thermomètres
`TH-0004`, `TH-0005`. CUMP inchangés (même prix) : stock 100 / 20 / 5, valeur **8 850,00**. Commande CF-1 : Reçue.

**Facture fournisseur FF-1** (n° fournisseur `DP-2026-118`) : gants 100 × **42,00** (écart de prix +2,00/u),
articaïne 20 × 180, thermomètres 5 × 250 → HT **9 050,00**, TVA **1 342,00**, TTC **10 392,00**.
Écart de prix gants : +200,00, tout le stock est encore présent → **CUMP gants 42,00** (4 200 / 100). Valeur du stock **9 050,00**.

**Avoir fournisseur AF-1** (type Remise, n° `DP-AV-031`) : 100,00 HT sur l'articaïne, TVA 7 % 7,00 → **107,00 TTC**.
Pas d'effet sur le stock ni sur le CUMP. Solde dû à DentaPro : 10 392,00 − 107,00 = **10 285,00** ; FF-1 au statut « Partiellement payée » une fois l'avoir imputé.

## 7. Stock (`stock@`)

1. Niveaux : gants physique 100 / réservé 0 / disponible 100 ; articaïne 20 ; thermomètres 5.
2. Transfert : 10 gants lot GNT-2712 de A-01 vers A-02.
3. Ajustement : −1 articaïne lot ART-2706 (« Casse ») → articaïne 19 (perte 180,00 au CUMP).
4. Inventaire au scan (gants) : lot GNT-2702 compté **29** au lieu de 30 → écart −1 → gants **99**.
5. Alertes DLC : le lot GNT-2702 (DLC 2027-02-28) apparaît dans les alertes.
6. Rappel de lot : recherche du lot ART-2706 (traçabilité : où est le stock, à qui il a été livré) — consultation seulement.

## 8. Ventes (`ventes@` ; avoir émis par `compta@`)

**Devis DV-1 Cabinet Dr Benali** (liste Cabinets) : gants 20 × **55** (palier dès 10) = 1 100 ; articaïne 5 × 260 =
1 300 ; thermomètre 1 × 450 → HT **2 850,00**, TVA 220 + 91 + 90 = **401,00**, TTC **3 251,00**.
→ **Commande CC-1** : réservations gants 20 (physique 99 / réservé 20 / disponible 79), articaïne 5, thermomètre 1.
→ **BL-1 au scan (FEFO)** : gants pris dans le lot le plus proche de sa DLC, GNT-2702 (29 → 9) ; articaïne ART-2706 (19 → 14) ; thermomètre `TH-0001`.
→ **Facture FA-1** : 3 251,00 TTC, échéance +30 j.
→ **Avoir partiel AV-1** : 2 gants × 55 = 110,00 HT, TVA 22,00, **132,00 TTC**, sans retour en stock (geste commercial). Encours Benali **3 119,00**.

**Plafond** : nouvelle commande Benali thermomètres 4 × 450 + articaïne 10 × 260 = 4 400 HT / **4 942,00 TTC** →
encours 3 119 + 4 942 = 8 061 > 5 000 → **confirmation refusée (plafond dépassé)**. Commande annulée.

**Commande CC-3 Benali (dans le plafond)** : thermomètre 1 × 450 + articaïne 2 × 260 = 970 HT, TVA 90 + 36,40 →
**1 096,40 TTC** → BL (`TH-0003`, ART-2706) → facture **FA-2**. Encours Benali **4 215,40** (≤ 5 000).

## 9. Livraisons (`ventes@` / `livreur@` / `compta@`)

**Commande CC-2 Clinique Atlas** (liste Cliniques) : gants 50 × **50** (palier dès 50) = 2 500 ; articaïne 4 × 240 =
960 ; thermomètre 1 × 420 → HT **3 880,00**, TVA 500 + 67,20 + 84 = **651,20**, TTC **4 531,20**.
BL FEFO gants : 9 de GNT-2702 + 30 de GNT-2709 + 11 de GNT-2712 ; thermomètre `TH-0002` ; facture **FA-3**.
Expédition avec le livreur interne, paiement à la livraison 4 531,20. Tournée → « Livré » avec preuve (nom du réceptionnaire).
Espèces encaissées : 4 531,20 + droit de timbre 0,25 % **11,33** = **4 542,53**.
Remise des fonds : 4 542,53 remis → paiement 4 531,20 affecté à FA-3, timbre 11,33. Écart de remise 0. Atlas soldé.

## 10. Paiements (`compta@` ou `caisse@`)

Encaissement Benali 4 215,40 : **chèque 3 000,00** + **espèces 1 215,40** (timbre 3,04 → le client remet 1 218,44),
affectés à **FA-1 (3 119,00)** et **FA-2 (1 096,40)**. Relevé de compte Benali : solde **0,00**.

## 11. Caisse (`caisse@`)

Ouverture CAISSE-1, fond **500,00**. Vente comptoir (client de passage, prix de base) : thermomètre `TH-0004` (scan
série) 450 + gants 5 × 60 = 300 → HT **750,00**, TVA **150,00**, TTC **900,00**. Paiement mixte : carte 500,00 +
espèces 400,00 + timbre 1,00 = 401,00 (client donne 500, rendu 99,00).
Clôture : attendu en espèces 500 + 401 = **901,00** ; compté **900,00** → **écart −1,00**.

## 12. Analyse (admin / `compta@`)

| Indicateur | Attendu |
|---|---|
| CA HT (FA-1 + FA-2 + FA-3 + POS − AV-1) | 2 850 + 970 + 3 880 + 750 − 110 = **8 340,00** |
| Coût des ventes au CUMP | gants 75 × 42 = 3 150 ; articaïne 11 × 180 = 1 980 ; thermomètres 4 × 250 = 1 000 → **6 130,00** |
| Marge brute | **2 210,00** (26,5 %) |
| Top produits (CA HT) | Gants 3 900 (3 790 après avoir) · Articaïne 2 780 · Thermomètre 1 770 |
| Stock final | gants **24** (lot GNT-2712), articaïne **8**, thermomètres **1** (`TH-0005`) |
| Valeur du stock | 24 × 42 + 8 × 180 + 1 × 250 = **2 698,00** |
| TVA collectée | 401 + 126,40 + 651,20 + 150 − 22 = **1 306,60** |
| TVA déductible du mois | **0,00** : règle marocaine « déduction au paiement » (paramètre par défaut) et FF-1 non payée. Sur la base des factures : 1 342 − 7 = 1 335,00 |
| Droit de timbre (mois) | 3,04 + 11,33 + 1,00 = **15,37** |
| Clients | Benali 0,00 ; Atlas 0,00 |
| Fournisseur DentaPro | 10 285,00 dû |

Contrôle de cohérence du stock (quantités) : gants 100 − 1 (inventaire) − 20 − 50 − 5 = 24 ; articaïne 20 − 1 − 5 − 2
− 4 = 8 ; thermomètres 5 − 1 − 1 − 1 − 1 = 1.
