> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 02 · Produits

Durée estimée : 20 min

## 1. À quoi ça sert

Le catalogue décrit ce que l'on vend : nom, catégorie, unité, TVA, prix de vente, code-barres, et surtout **la façon
de suivre chaque article**. Ce suivi est obligatoire pour les produits de santé.

**Vocabulaire**

- **SKU** : la référence interne du produit (ex. GNT-NIT-M).
- **EAN-13** : le code-barres du fabricant (13 chiffres). On le scanne pour retrouver le produit.
- **Lot** : numéro de fabrication commun à plusieurs boîtes. Exemple : les 30 boîtes du lot GNT-2702 viennent de la même fabrication.
  En cas de problème, on retrouve à qui le lot a été livré.
- **DLC** : date limite après laquelle un lot ne doit plus être vendu. Exemple : lot GNT-2702, DLC 28/02/2027.
- **Numéro de série** : identifiant unique d'**une seule** unité. Exemple : thermomètre TH-0001. On saisit un numéro par unité à chaque entrée et sortie.
- **Étiquettes** : planche A4 de codes-barres à coller sur les boîtes ou les rayons.

## 2. Avec quel compte

`admin@md-guide.test` (Administrateur). Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.

## 3. Étapes à refaire

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | **Catalogue › Catégories** (titre « Catégories et unités »), onglet **Catégories** | **Ajouter** → **Nom** Consommables → **Enregistrer** ; idem Anesthésie, Diagnostic | 3 catégories | |
| 2 | idem, onglet **Unités** | **Ajouter** → **Code** BTE, **Nom** Boîte → **Enregistrer** ; idem PCE, Pièce | 2 unités | |
| 3 | **Catalogue › Produits** → **Nouveau produit** | **Informations générales** : **Nom** Gants nitrile M (boîte de 100) ; **Catégorie** Consommables ; **Unité** Boîte ; **TVA** TVA 20 % | | |
| 4 | idem | **Traçabilité** : cocher **Suivi par lot** et **Date de péremption (DLC)** | | |
| 5 | idem | **Variantes et codes-barres** : **SKU** GNT-NIT-M ; **Prix de vente HT** 60 ; **Ajouter un code…** 6119876500010 + Entrée ; **Enregistrer** (en haut) | La fiche s'ouvre avec son code-barres | |
| 6 | **Catalogue › Produits** → **Nouveau produit** | Articaïne 4 % adrénalinée (boîte de 50 carpules) ; Anesthésie ; Boîte ; **TVA 7 %** ; **Suivi par lot** + **DLC** ; SKU ART-4-50 ; **Prix de vente HT** 260 ; code 6119876500027 → **Enregistrer** | Fiche enregistrée | |
| 7 | idem | Thermomètre infrarouge sans contact ; Diagnostic ; Pièce ; TVA 20 % ; cocher seulement **Numéros de série** ; SKU THERM-IR ; **Prix de vente HT** 450 ; code 6119876500034 → **Enregistrer** | Fiche enregistrée | |
| 8 | **Catalogue › Produits** | Regarder la liste | Les 3 produits, avec leur SKU | |
| 9 | **Catalogue › Étiquettes** | **Ajouter un produit…** : les 3 produits ; **Format** Planche A4 (24 étiquettes 70×37 mm) ; **Générer le PDF** | Le PDF s'ouvre dans un nouvel onglet | |

Remarque : le scénario parle de « prix de base » ; l'écran l'appelle **Prix de vente HT**. C'est le même prix.

## 4. Résultat attendu

| Produit | SKU | Code-barres | Suivi | TVA | Prix de vente HT |
|---|---|---|---|---|---|
| Gants nitrile M (boîte de 100) | GNT-NIT-M | 6119876500010 | lot + DLC | 20 % | 60,00 |
| Articaïne 4 % adrénalinée (boîte de 50 carpules) | ART-4-50 | 6119876500027 | lot + DLC | 7 % | 260,00 |
| Thermomètre infrarouge sans contact | THERM-IR | 6119876500034 | n° de série | 20 % | 450,00 |

3 catégories, 2 unités, un PDF d'étiquettes. Aucun stock pour l'instant.

## 5. Ce qu'il faut montrer à Amine

1. Le suivi lot + DLC ou numéro de série se choisit produit par produit : c'est la base de la traçabilité.
2. Le code-barres du fabricant est enregistré : tout le reste du parcours se fait au scan.
3. Les étiquettes code-barres sortent en PDF prêt à imprimer.
