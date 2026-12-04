> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 04 · Tiers (fournisseur et clients)

Durée estimée : 10 min

## 1. À quoi ça sert

Les **tiers** sont les clients et les fournisseurs. Leur fiche porte les conditions commerciales : délai de paiement,
liste de prix, plafond de crédit.

**Vocabulaire**

- **Condition de paiement** : délai pour payer. Exemple : facture du 3 décembre à 30 jours → échéance le 2 janvier.
- **Encours** : ce que le client doit ou va devoir (factures non payées + commandes confirmées pas encore facturées).
- **Plafond de crédit** : encours maximum autorisé. Exemple : plafond 5 000,00, encours 3 119,00 → une commande de
  4 942,00 TTC porterait l'encours à 8 061,00 : elle est refusée (module 08).
- **Solde** : ce que le tiers doit aujourd'hui (0,00 au départ).

## 2. Avec quel compte

`admin@md-guide.test` (Administrateur). Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.

## 3. Étapes à refaire

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | **Tiers › Fournisseurs** | **Nouveau fournisseur** → carte **Identification** : **Nom** DentaPro SARL ; **ICE** 003456789000045 ; **Ville** Casablanca. Carte **Conditions commerciales** : **Condition de paiement** 60 jours → **Enregistrer** | Fiche DentaPro enregistrée | |
| 2 | **Tiers › Clients** | **Nouveau client** → **Nom** Cabinet Dr Benali ; **Type** Cabinet dentaire ; **Condition de paiement** 30 jours ; **Liste de prix** laissée vide ; **Plafond de crédit** 5 000 → **Enregistrer** | Fiche enregistrée | |
| 3 | idem | **Nouveau client** → Clinique Atlas ; **Type** Clinique ; 60 jours ; liste vide ; **Plafond de crédit** 20 000 → **Enregistrer** | Fiche enregistrée | |
| 4 | **Tiers › Clients** | Regarder la liste | Les 2 clients avec leur **Type** et un **Solde** de 0,00 | |

Remarque (point connu, mineur) : le champ **Liste de prix** laissé vide affiche « — Aucun — ». C'est normal : la
liste du type de client (Cabinets ou Cliniques) s'applique quand même.

## 4. Résultat attendu

| Tiers | Type | Paiement | Plafond de crédit | Solde |
|---|---|---|---|---|
| DentaPro SARL (fournisseur) | — | 60 jours | — | 0,00 |
| Cabinet Dr Benali | Cabinet dentaire | 30 jours | 5 000,00 | 0,00 |
| Clinique Atlas | Clinique | 60 jours | 20 000,00 | 0,00 |

## 5. Ce qu'il faut montrer à Amine

1. Le plafond de crédit est saisi une fois et sera contrôlé tout seul à chaque commande.
2. Le délai de paiement donne l'échéance de chaque facture (suivi des retards, loi 69-21).
3. Pas besoin de choisir la liste de prix client par client : le type suffit.
