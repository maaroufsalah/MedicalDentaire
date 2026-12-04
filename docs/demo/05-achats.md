> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 05 · Achats (commande fournisseur)

Durée estimée : 10 min

## 1. À quoi ça sert

La **commande fournisseur** dit ce que l'on achète, à quel prix et pour quel entrepôt. Une fois **confirmée**, elle
peut être réceptionnée (module 06). Elle s'imprime en bon de commande (français, arabe ou bilingue).

**Vocabulaire**

- **HT / TVA / TTC** : TTC = HT + TVA. Exemple : 100 boîtes de gants × 40,00 = 4 000,00 HT ; TVA 20 % = 800,00 ; TTC 4 800,00.
- **Brouillon → Confirmée** : en brouillon, la commande se modifie ; confirmée, elle attend la marchandise.
- **Reçu** : quantité déjà arrivée (0 au départ).

## 2. Avec quel compte

`achats@md-guide.test` (Acheteur). Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.

## 3. Étapes à refaire

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | **Achats › Commandes fournisseur** | **Nouvelle commande** → **Fournisseur** : taper « DentaPro » → DentaPro SARL | **Entrepôt** « Dépôt Casablanca » proposé ; **Date** aujourd'hui | |
| 2 | idem | **Scannez un produit pour l'ajouter…** : 6119876500010 (ou **Ou choisir un produit…**) ; **Qté** 100 ; **P.U. HT** 40 | Ligne gants : **Total HT** 4 000,00 | |
| 3 | idem | Articaïne (6119876500027) : **Qté** 20 ; **P.U. HT** 180 | Total HT 3 600,00, TVA 7 % | |
| 4 | idem | Thermomètre (6119876500034) : **Qté** 5 ; **P.U. HT** 250 | Total HT 1 250,00 | |
| 5 | idem | Lire le pied de la commande | **Total HT** 8 850,00 · **TVA** 1 302,00 · **Total TTC** 10 152,00 MAD | |
| 6 | idem | **Enregistrer** | Statut **Brouillon** | |
| 7 | idem | **Confirmer** → fenêtre « Confirmer la commande ? » → **Confirmer** | Statut **Confirmée** ; colonne **Reçu** à 0 | |
| 8 | idem | **Imprimer** (flèche : **Français**, **Arabe**, **Bilingue (FR / AR)**) | Le bon de commande PDF s'ouvre | |
| 9 | **Achats › Commandes fournisseur** | Regarder la liste | La commande DentaPro, Confirmée, 10 152,00 | |

## 4. Résultat attendu

Commande **CF-1** à DentaPro SARL, statut **Confirmée** :

| Ligne | Qté | P.U. HT | Total HT | TVA |
|---|---|---|---|---|
| Gants | 100 | 40,00 | 4 000,00 | 800,00 (20 %) |
| Articaïne | 20 | 180,00 | 3 600,00 | 252,00 (7 %) |
| Thermomètre | 5 | 250,00 | 1 250,00 | 250,00 (20 %) |
| **Total** | | | **8 850,00** | **1 302,00** → TTC **10 152,00** |

Notez le numéro attribué par le logiciel : ________

## 5. Ce qu'il faut montrer à Amine

1. La commande se remplit au scan, la TVA de chaque produit (20 % ou 7 %) est appliquée toute seule.
2. Le bon de commande s'imprime en arabe ou en bilingue.
3. Une commande confirmée devient la référence de la réception : le magasinier saura exactement ce qu'il attend.
