---
module: role-comptable
titre: Guide du comptable
rôles: [comptable]
mots-clés: [comptable, factures, avoirs, encaissements, règlements, imputation, avance, reste dû, retard, TVA, HT, TTC, sessions de caisse, valorisation, CUMP, audit]
langue: fr
mis_à_jour: 2026-12-03
---

# Guide du comptable

## Mon rôle
Le comptable contrôle les factures clients et fournisseurs, émet les avoirs, suit les encaissements et règlements, surveille les impayés, vérifie les caisses et la valeur du stock.

## Ce que je peux faire
Le rôle de démonstration **Comptable** (nom technique Accounting) est fourni avec ces **Permissions**. Pour créer un rôle équivalent, l'administrateur passe par Paramètres → Utilisateurs & rôles → onglet **Rôles** → **Ajouter** et coche :

| Module | Permissions à cocher |
|---|---|
| Tableau de bord | Voir le tableau de bord |
| Tiers | Voir les tiers |
| Stock | Voir le stock, Voir la valorisation |
| Achats | Voir les achats, Factures fournisseur |
| Ventes | Voir les ventes, Facturer, Émettre des avoirs |
| Paiements | Voir les paiements, Encaisser, Décaisser |
| Caisse | Voir la caisse |
| Audit | Voir le journal d'audit |
| Paramètres | Voir les paramètres |

Ajouter **Modifier les paramètres** seulement si le comptable doit gérer lui-même la TVA, les conditions de paiement et la numérotation.

## Ma première journée
1. Contrôler les mentions légales : Paramètres → Société (**ICE**, **Identifiant fiscal (IF)**, **Registre de commerce (RC)**, **Patente**, **CNSS**, **RIB**).
2. Contrôler la TVA et la numérotation : Paramètres → TVA & conditions, onglets **TVA**, **Conditions de paiement**, **Numérotation**.
3. Ouvrir Ventes → Factures : repérer les statuts **Brouillon**, **Émise**, **Partiellement payée**, **Payée**, et les colonnes **Total HT**, **TVA**, **Total TTC**, **Reste dû**.
4. Émettre une facture brouillon vérifiée : ouvrir la facture → **Émettre**. Le numéro légal (FA-…) est attribué et la facture devient définitive.
5. Enregistrer un encaissement : Caisse & paiements → Paiements → **Encaissement**. Choisir le client (par exemple Cabinet Dr Benali), le **Mode**, le **Montant** ; le logiciel impute sur les **Factures ouvertes** les plus anciennes d'abord. **Imputer automatiquement** ou ajuster à la main, puis **Enregistrer**.
6. Consulter Stock → Niveaux de stock : la **Valeur du stock (CUMP)** s'affiche avec la permission **Voir la valorisation**.

## Mes tâches quotidiennes
- **Impayés** : Ventes → Factures → **En retard uniquement**, puis relance.
- **Avoirs** : ouvrir une facture émise → **Faire un avoir** → quantités par ligne, **Motif**, cocher **Remettre les articles en stock (retour client)** si la marchandise revient → **Émettre l'avoir**. Le reste dû de la facture baisse.
- **Règlements fournisseur** : Caisse & paiements → Paiements → **Règlement fournisseur**, ou Achats → Factures fournisseur → **Régler**.
- **Contrôle des caisses** : Caisse & paiements → Sessions de caisse → **Voir la session** : **Espèces attendues**, **Espèces comptées**, **Écart**, mouvements.
- **Annulation d'un paiement erroné** : ouvrir le paiement → **Annuler le paiement**, avec **Motif de l'annulation**.
- **Audit** : Paramètres → Journal d'audit pour vérifier qui a fait quoi.

## Calculs utiles
- **TVA** : 1 000 DH HT à 20 % → TVA 200 DH → 1 200 DH TTC.
- **Imputation** : la Clinique Atlas doit 1 200 DH (facture de mars) et 800 DH (facture d'avril). Elle paie 2 500 DH : 1 200 DH sur mars, 800 DH sur avril, **500 DH en avance**.
- **Avoir** : facture de 1 200 DH TTC, avoir de 240 DH TTC → reste dû 960 DH.

## Pièges fréquents
- **« Seule une facture émise peut faire l'objet d'un avoir. »** : émettre d'abord la facture.
- **« Impossible de créditer plus que facturé. »** : la somme des avoirs ne peut pas dépasser la facture.
- **« Montant imputé supérieur au reste dû de la facture. »** : réduire l'imputation, le reste devient une avance.
- **Chèque ou virement** : le numéro est obligatoire ; renseigner aussi l'**Échéance du chèque**.
- **Facture émise** : jamais modifiable ni supprimable ; seules les factures brouillon se suppriment.

## Pour aller plus loin
- [Trésorerie et paiements](../modules/tresorerie-paiements.md)
- [Ventes](../modules/ventes.md)
- [Achats et réception](../modules/achats-reception.md)
- [Caisse et comptoir](../modules/caisse-comptoir.md)
- [Paramètres](../modules/parametres.md)
- [Tableau de bord](../modules/tableau-de-bord.md)
