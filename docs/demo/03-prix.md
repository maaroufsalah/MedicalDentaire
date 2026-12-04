> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 03 · Prix

Durée estimée : 10 min

## 1. À quoi ça sert

Tous les clients ne paient pas le même prix. Une **liste de prix** donne les prix HT pour un groupe de clients. On
relie ensuite chaque **type de client** à sa liste : un cabinet dentaire reçoit les prix « Cabinets », une clinique
les prix « Cliniques ». Le commercial n'a rien à calculer : le bon prix arrive tout seul sur le devis.

**Vocabulaire**

- **Prix de base** : le prix de vente HT de la fiche produit (gants 60,00).
- **Palier de quantité** : prix dégressif selon la quantité. La colonne **À partir de** donne la quantité minimale.
  Exemple liste Cabinets : 9 boîtes de gants → 60,00 l'une ; 20 boîtes → 55,00 l'une (palier dès 10) ; 50 boîtes → 50,00.
- **Type de client** : Cabinet dentaire, Clinique… Il décide de la liste appliquée.

## 2. Avec quel compte

`admin@md-guide.test` (Administrateur). Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.

## 3. Étapes à refaire

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | **Catalogue › Listes de prix** | **Nouvelle liste** → **Code** CAB ; **Nom** Cabinets → **Enregistrer** | Liste Cabinets créée | |
| 2 | idem, liste Cabinets choisie à gauche | **Ajouter un prix** → **Produit** gants ; **Prix HT** 60 ; **À partir de** 1 → **Enregistrer**. Puis gants 55 dès 10 ; gants 50 dès 50 ; articaïne 260 dès 1 ; thermomètre 450 dès 1 | 5 lignes ; colonnes **Produit**, **À partir de**, **Prix de base**, **Prix HT**, **Remise** | |
| 3 | idem | **Nouvelle liste** → **Code** CLI ; **Nom** Cliniques → **Enregistrer** | Liste Cliniques créée | |
| 4 | idem, liste Cliniques | Gants 55 dès 1 ; gants 50 dès 50 ; articaïne 240 ; thermomètre 420 | 4 lignes | |
| 5 | **Tiers › Clients** | **Listes de prix par type** → **Cabinet dentaire** = Cabinets ; **Clinique** = Cliniques → **Enregistrer** | Les deux types sont reliés à leur liste | |

Remarque : le type « Cabinet » du scénario s'appelle **Cabinet dentaire** à l'écran.

## 4. Résultat attendu

| Produit | Cabinets | Cliniques | Prix de base |
|---|---|---|---|
| Gants | 60,00 (dès 1) · **55,00 (dès 10)** · **50,00 (dès 50)** | 55,00 (dès 1) · 50,00 (dès 50) | 60,00 |
| Articaïne | 260,00 | 240,00 | 260,00 |
| Thermomètre | 450,00 | 420,00 | 450,00 |

Cabinet dentaire → Cabinets ; Clinique → Cliniques.

## 5. Ce qu'il faut montrer à Amine

1. Les prix par type de client : un nouveau client reçoit automatiquement les bons prix.
2. Les paliers de quantité : le prix baisse tout seul quand la quantité augmente (on le verra au module 08 : 20 gants à 55,00).
3. La colonne **Remise** montre l'écart avec le prix de base : on voit tout de suite l'avantage donné à chaque groupe.
