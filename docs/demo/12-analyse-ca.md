> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 12 · Analyse du chiffre d'affaires et contrôles de fin

Durée estimée : 15 min

## 1. À quoi ça sert

On vérifie que toute l'histoire se retrouve dans les chiffres : chiffre d'affaires, marge, stock, TVA, droit de
timbre, ce que doivent les clients et ce qu'on doit au fournisseur. Tous les chiffres sont recalculables à la main
à partir des modules précédents.

**Vocabulaire**

- **CA HT (chiffre d'affaires)** : ventes facturées hors taxes, **moins les avoirs**. Exemple : 2 850 + 970 + 3 880 + 750 − 110 = 8 340,00.
- **Coût des ventes** : quantités vendues × CUMP. Exemple gants : 75 × 42,00 = 3 150,00.
- **Marge brute** : CA HT − coût des ventes. **Taux de marge** = marge / CA HT.
- **Valeur du stock (CUMP)** : quantités restantes × CUMP.
- **TVA collectée** : TVA sur les ventes (à reverser à l'État).
- **TVA déductible** : TVA sur les achats, à récupérer. Au Maroc, par défaut, elle se déduit **au mois du paiement**
  de la facture fournisseur.
- **Journal comptable** : liste des écritures ; le total des débits doit égaler le total des crédits.

## 2. Avec quel compte

| Étapes | Compte |
|---|---|
| Tableau de bord, stock final | `admin@md-guide.test` (Administrateur) |
| Journaux, TVA, droit de timbre, relevés | `compta@md-guide.test` (Comptable) |

Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.

## 3. Étapes à refaire

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | Connexion `admin@` → **Vue d'ensemble › Tableau de bord** | Lire les cartes | **CA du mois** **8 340,00** MAD ; **Marge brute du mois** **2 210,00** MAD, « Taux de marge : 26,5 % », « Coût des ventes : 6 130,00 MAD » ; **Valeur du stock (CUMP)** **2 698,00** MAD | |
| 2 | idem | « Les 10 produits les plus vendus du mois », colonne **CA HT** | Gants **3 790,00** (net de l'avoir) · Articaïne **2 780,00** · Thermomètre **1 770,00** ; total 8 340,00 = CA du mois | |
| 3 | **Stock › Niveaux de stock** | Lire | **Valeur du stock (CUMP)** 2 698,00 ; gants **24** (CUMP 42,00, valeur 1 008,00) ; articaïne **8** (180,00 ; 1 440,00) ; thermomètre **1** (250,00 ; 250,00) | |
| 4 | idem → ligne gants | Lire le détail | Lot **GNT-2712** = 24 | |
| 5 | Connexion `compta@` → **Comptabilité › Journaux comptables** | Lire | **Écart débit − crédit** **0,00** | |
| 6 | idem | Onglet **Ventes** | Débit = Crédit = **9 910,60** | |
| 7 | idem | Onglet **Achats** | Débit = Crédit = **10 499,00** | |
| 8 | **Comptabilité › TVA** | Onglet **TVA collectée** | **Total HT** **8 340,00** ; **TVA collectée** **1 306,60** | |
| 9 | idem | Onglet **TVA déductible** | **Total HT** **0,00** ; **TVA déductible** **0,00** (voir l'explication ci-dessous) | |
| 10 | **Comptabilité › Droit de timbre** (mois en cours) | Lire | **Encaissements** 3 ; **Total du droit de timbre** **15,37** (Benali 3,04 ; Atlas 11,33 ; comptoir 1,00) | |
| 11 | **Tiers › Clients** → Cabinet Dr Benali → **Relevé** | Lire | Solde final **0,00** | |
| 12 | **Tiers › Clients** → Clinique Atlas → **Relevé** | Lire | Solde final **0,00** | |
| 13 | **Tiers › Fournisseurs** → DentaPro SARL → **Relevé** | Lire | **10 285,00** MAD dus | |

### Pourquoi la TVA déductible est à 0,00

Le réglage **Déduction au mois du paiement** est actif par défaut (règle marocaine) : la TVA d'une facture
fournisseur n'est déduite que le mois où cette facture est **payée**. À la fin de la démo, FF-1 n'est pas payée (seul
l'avoir AF-1 a été imputé). La TVA déductible du mois est donc **0,00**.

Une fois FF-1 réglée (ou si le réglage est désactivé), on obtiendrait : 1 342,00 (FF-1) − 7,00 (AF-1) = **1 335,00**
pour 8 950,00 HT (9 050,00 − 100,00). Si l'écran affiche 1 335,00, vérifiez ce réglage dans **Paramètres ›
Comptabilité et conformité** avant de noter KO.

## 4. Résultat attendu

| Indicateur | Calcul | Attendu |
|---|---|---|
| CA HT | FA-1 2 850 + FA-2 970 + FA-3 3 880 + comptoir 750 − AV-1 110 | **8 340,00** |
| Coût des ventes | gants 75 × 42 = 3 150 ; articaïne 11 × 180 = 1 980 ; thermomètres 4 × 250 = 1 000 | **6 130,00** |
| Marge brute | 8 340 − 6 130 | **2 210,00** (26,5 %) |
| Top produits (CA HT, net des avoirs) | gants 1 100 + 2 500 + 300 − 110 ; articaïne 1 300 + 520 + 960 ; thermomètre 450 + 450 + 420 + 450 | Gants **3 790,00** · Articaïne **2 780,00** · Thermomètre **1 770,00** |
| Stock final | gants 100 − 1 − 20 − 50 − 5 ; articaïne 20 − 1 − 5 − 2 − 4 ; thermomètres 5 − 4 | gants **24** (GNT-2712) · articaïne **8** · thermomètre **1** (TH-0005) |
| Valeur du stock | 24 × 42 + 8 × 180 + 1 × 250 | **2 698,00** |
| TVA collectée | 401 + 126,40 + 651,20 + 150 − 22 | **1 306,60** |
| TVA déductible du mois | FF-1 pas encore payée (déduction au paiement) | **0,00** (1 335,00 une fois FF-1 payée) |
| Droit de timbre du mois | 3,04 + 11,33 + 1,00 | **15,37** |
| Clients | Benali, Atlas | **0,00** et **0,00** |
| Fournisseur DentaPro | 10 392 − 107 | **10 285,00** dû |

Remarque : le coût des ventes compte 75 boîtes de gants vendues. Les 2 boîtes de l'avoir AV-1 ne sont pas revenues en
stock (geste commercial) : elles restent dans le coût.

## 5. Ce qu'il faut montrer à Amine

1. Le tableau de bord donne tout de suite le CA, la marge et la valeur du stock, et ces chiffres se recalculent à la main.
2. La comptabilité suit sans ressaisie : journaux équilibrés, TVA collectée, droit de timbre du mois prêt pour la déclaration.
3. Les soldes sont justes partout : les deux clients à 0,00, le fournisseur à 10 285,00, le stock au lot près (24 gants du lot GNT-2712, un seul thermomètre TH-0005).
