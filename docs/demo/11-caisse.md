> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 11 · Caisse (vente comptoir)

Durée estimée : 15 min

## 1. À quoi ça sert

La **vente comptoir** sert au client qui vient sur place : on scanne, on encaisse, le stock sort et la facture est
faite en une seule étape. La caisse s'ouvre avec un fond de caisse et se clôture en comptant les espèces.

**Vocabulaire**

- **Session de caisse** : de l'ouverture à la clôture. Toutes les ventes du comptoir y sont rattachées.
- **Fond de caisse** : les espèces dans le tiroir à l'ouverture (ici 500,00).
- **Client de passage** : « Client comptoir (anonyme) ». Il paie le **prix de base** (gants 60,00).
- **Paiement mixte** : une partie en carte, le reste en espèces.
- **Droit de timbre** : seulement sur la part en espèces. Exemple : 400,00 × 0,25 % = 1,00 → 401,00 à payer en espèces.
- **Monnaie à rendre** : le client donne 500,00 pour 401,00 → on rend 99,00.
- **Écart de caisse** : espèces comptées − espèces attendues. Exemple : 900,00 − 901,00 = −1,00.

## 2. Avec quel compte

`caisse@md-guide.test` (Caissier). Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.

## 3. Étapes à refaire

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | **Caisse et paiements › Vente comptoir** | Écran « Caisse fermée » → **Ouvrir la caisse** → **Fond de caisse** 500 → **Ouvrir la caisse** | Caisse CAISSE-1 ouverte | |
| 2 | idem | Champ « **Scannez un article…** » : code TH-0004 (`(01)06119876500034(21)TH-0004`) | Thermomètre 450,00, série TH-0004 | |
| 3 | idem | Scanner les gants (6119876500010) ; quantité **5** | Gants 5 × **60,00** = 300,00 (prix de base, client « Client comptoir (anonyme) ») | |
| 4 | idem | Lire le récapitulatif | **Total HT** 750,00 · **TVA** 150,00 · **Total à payer** 900,00 MAD | |
| 5 | idem | Mode **Carte bancaire**, 500 → **+ Payer le reste avec un autre mode** → mode **Espèces**, **Montant reçu** 500 | **Droit de timbre** 1,00 ; **Total à payer** 901,00 ; **Monnaie à rendre** 99,00 | |
| 6 | idem | **Encaisser** (ou touche F9) | « Vente enregistrée » : Total TTC 900,00, droit de timbre 1,00, monnaie 99,00 | |
| 7 | idem | **Nouvelle vente** | Panier vide | |
| 8 | idem | **Session** | **Fond de caisse** 500,00 ; **Espèces attendues** **901,00** ; « Carte bancaire: 500,00 » | |
| 9 | idem | **Clôturer la caisse** → **Espèces comptées** 900 | **Écart** **−1,00** | |
| 10 | idem | **Clôturer la caisse** | Message « Caisse clôturée » | |

## 4. Résultat attendu

| Élément | Valeur |
|---|---|
| Vente | thermomètre TH-0004 450,00 + gants 5 × 60,00 = 300,00 → HT **750,00**, TVA **150,00**, TTC **900,00** |
| Paiement | carte 500,00 + espèces 400,00 + droit de timbre 1,00 = 401,00 en espèces |
| Monnaie rendue | 500,00 − 401,00 = **99,00** |
| Espèces attendues | fond 500,00 + 401,00 = **901,00** |
| Espèces comptées | 900,00 → **écart −1,00** (enregistré automatiquement) |
| Stock après ce module | gants **24** (GNT-2712) ; articaïne 8 ; thermomètre **1** (TH-0005) |

## 5. Ce qu'il faut montrer à Amine

1. Une vente comptoir se fait en quelques secondes au scan, avec le numéro de série pour le thermomètre.
2. Le paiement mixte carte + espèces calcule tout seul le droit de timbre (sur les espèces seulement) et la monnaie.
3. À la clôture, l'écart de caisse est calculé et enregistré : impossible de « perdre » 1,00 sans que cela se voie.
