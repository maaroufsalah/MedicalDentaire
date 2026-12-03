---
module: role-comptable
titre: Guide du comptable
rôles: [comptable]
mots-clés: [droit de timbre, balance âgée, retards de paiement, loi 69-21, TVA collectée, TVA déductible, relevé des déductions, journaux comptables, export des écritures, CGNC, clôture de période, comptable, factures, avoirs, encaissements, règlements, imputation, avance, reste dû, retard, TVA, HT, TTC, sessions de caisse, valorisation, CUMP, audit, émettre un avoir, affecter un avoir, crédit client, rembourser, écart de prix d'achat, avoir fournisseur, avoirs imputés, encours, relances, niveau de relance, envoyer par e-mail]
langue: fr
mis_à_jour: 2026-12-03
---

# Guide du comptable

## Mon rôle
Le comptable prépare la conformité fiscale (TVA, droit de timbre, délais de paiement), exporte les écritures, clôture les périodes, contrôle les factures clients et fournisseurs, émet et affecte les avoirs clients préparés par les commerciaux, enregistre les avoirs fournisseur, rembourse le crédit client, suit les écarts de prix d'achat, les encaissements et règlements, surveille les impayés, vérifie les caisses et la valeur du stock.

## Ce que je peux faire
Le rôle de démonstration **Comptable** (nom technique Accounting) est fourni avec ces **Permissions**. Pour créer un rôle équivalent, l'administrateur passe par Paramètres → Utilisateurs & rôles → onglet **Rôles** → **Ajouter** et coche :

| Module | Permissions à cocher |
|---|---|
| Tableau de bord | Voir le tableau de bord |
| Tiers | Voir les tiers |
| Stock | Voir le stock, Voir la valorisation |
| Achats | Voir les achats, Factures fournisseur |
| Ventes | Voir les ventes, Facturer, Préparer des avoirs, Émettre et affecter des avoirs, Relancer les clients (factures échues) |
| E-mail | Envoyer des documents par e-mail |
| Paiements | Voir les paiements, Encaisser, Décaisser |
| Caisse | Voir la caisse |
| Audit | Voir le journal d'audit |
| Paramètres | Voir les paramètres |
| Comptabilité | Voir les états comptables et exporter, Clôturer une période |

Ajouter **Modifier les paramètres** seulement si le comptable doit gérer lui-même la TVA, les conditions de paiement et la numérotation.

## Ma première journée
1. Contrôler les mentions légales : Paramètres → Société (**ICE**, **Identifiant fiscal (IF)**, **Registre de commerce (RC)**, **Patente**, **CNSS**, **RIB**).
2. Contrôler la TVA et la numérotation : Paramètres → TVA & conditions, onglets **TVA**, **Conditions de paiement**, **Numérotation**.
3. Ouvrir Ventes → Factures : repérer les statuts **Brouillon**, **Émise**, **Partiellement payée**, **Payée**, et les colonnes **Total HT**, **TVA**, **Total TTC**, **Reste dû**.
4. Émettre une facture brouillon vérifiée : ouvrir la facture → **Émettre**. Le numéro légal (FA-…) est attribué et la facture devient définitive.
5. Enregistrer un encaissement : Caisse & paiements → Paiements → **Encaissement**. Choisir le client (par exemple Cabinet Dr Benali), le **Mode**, le **Montant** ; le logiciel impute sur les **Factures ouvertes** les plus anciennes d'abord. **Imputer automatiquement** ou ajuster à la main, puis **Enregistrer**.
6. Consulter Stock → Niveaux de stock : la **Valeur du stock (CUMP)** s'affiche avec la permission **Voir la valorisation**.
7. Ouvrir Ventes → Avoirs : repérer les avoirs en **Brouillon** préparés par les commerciaux, les contrôler, puis **Émettre l'avoir**.
8. Valider avec la direction les réglages de **Paramètres → Comptabilité & conformité** : onglet **Conformité** (droit de timbre, délai par défaut de 60 jours, tranches de la balance âgée, amende, **Régime de TVA**) et onglet **Comptes comptables**. Toutes les valeurs fournies sont des propositions **à valider par le comptable**.
9. Ouvrir Achats → Écarts de prix d'achat : comprendre comment les factures fournisseur ont corrigé le CUMP (colonnes **CUMP avant → après**, **Revalorisation du stock**, **Écart de prix**).

## Mes tâches quotidiennes
- **Impayés** : **Ventes → Relances** : factures échues avec **Jours de retard**, **Dernière relance** et **Niveau suggéré** ; cocher les factures → **Envoyer les relances** (un e-mail par client, **Joindre le relevé de compte (PDF)** si utile). Rien ne part automatiquement. Valider avec la direction les délais des niveaux (Paramètres → E-mail, onglet **Niveaux de relance**, par défaut 0 / 15 / 30 jours, **à valider par le comptable**).
- **Avoirs clients** : ouvrir l'avoir brouillon (Ventes → Avoirs) ou créer l'avoir depuis la facture (**Faire un avoir** → quantités, **Motif**, retour en stock si besoin), puis **Émettre l'avoir**. Le reste dû de la facture baisse ; le surplus devient du **Crédit disponible**.
- **Crédit client** : sur l'avoir, **Affecter** pour l'imputer sur d'autres factures ouvertes du client (les plus anciennes d'abord), ou **Rembourser** (Montant, Mode Espèces / Chèque / Virement, Référence). En espèces, ouvrir d'abord sa session de caisse.
- **Avoirs fournisseur** : Achats → Retours fournisseur → **Créer l'avoir** (retour), ou Achats → Factures fournisseur → **Avoir (remise)** ; saisir la **Réf. avoir fournisseur** et le **Motif**, puis **Valider**. Le surplus non imputé se répartit avec **Affecter**.
- **Écarts de prix d'achat** : à la validation d'une facture fournisseur à un prix différent de la réception, vérifier la ligne « Écart de prix : … » de la facture et la liste Achats → Écarts de prix d'achat.
- **Règlements fournisseur** : Caisse & paiements → Paiements → **Règlement fournisseur**, ou Achats → Factures fournisseur → **Régler**.
- **Contrôle des caisses** : Caisse & paiements → Sessions de caisse → **Voir la session** : **Espèces attendues**, **Espèces comptées**, **Écart**, mouvements.
- **Annulation d'un paiement erroné** : ouvrir le paiement → **Annuler le paiement**, avec **Motif de l'annulation**.
- **Audit** : Paramètres → Journal d'audit pour vérifier qui a fait quoi.
- **Chaque mois** : Comptabilité → TVA (**Exporter la TVA collectée**, **Relevé des déductions**) ; Comptabilité → Droit de timbre (**Exporter Excel**) ; Comptabilité → Journaux comptables (**Exporter CSV** vers le logiciel comptable) ; puis **Clôturer** le mois (Paramètres → Comptabilité & conformité, onglet **Clôture de période**).
- **Chaque trimestre** : Comptabilité → Retards de paiement, trimestre écoulé → **Exporter Excel**.
- **Relances et retards** : Comptabilité → Balance âgée (onglets **Clients** et **Fournisseurs**).

## Calculs utiles
- **TVA** : 1 000 DH HT à 20 % → TVA 200 DH → 1 200 DH TTC.
- **Imputation** : la Clinique Atlas doit 1 200 DH (facture de mars) et 800 DH (facture d'avril). Elle paie 2 500 DH : 1 200 DH sur mars, 800 DH sur avril, **500 DH en avance**.
- **Avoir** : facture de 1 200 DH TTC, avoir de 240 DH TTC → reste dû 960 DH.
- **Crédit client et remboursement** : Clinique Atlas, facture de 1 200,00 MAD payée, avoir de 300,00 MAD → crédit disponible 300,00. **Affecter** 200,00 sur la facture suivante de 1 000,00 → reste dû 800,00, crédit 100,00. **Rembourser** 100,00 en espèces → crédit 0,00.
- **Écart de prix d'achat** : 100 unités reçues à 10,00 MAD, 60 vendues, facture à 11,00 MAD → CUMP 11,00 MAD, revalorisation du stock 40,00 MAD, écart de prix 60,00 MAD.
- **Avoir de remise fournisseur** : même réception, remise de 0,50 MAD par unité sur 100 → CUMP 9,50 MAD, revalorisation −20,00 MAD, écart −30,00 MAD.
- **Droit de timbre** : 1 230,00 MAD encaissés en espèces × 0,25 % = 3,08 ; le client remet 1 233,08 (voir [comptabilité](../modules/comptabilite.md) §4.1).
- **TVA aux encaissements** : facture de 13 070,00 TTC (2 000,00 de TVA à 20 % + 70,00 à 7 %), payée 6 535,00 → TVA du mois du paiement 1 000,00 + 35,00.
- **Retard fournisseur** : 20 000,00 payés 46 jours après l'échéance → 2 mois → amende indicative 20 000,00 × 3,85 % = 770,00 (taux à valider).
- **Solde client** = restes dus − avances − crédit disponible ; **solde fournisseur** = restes dus − avances versées − avoirs fournisseur disponibles.

- **Relance groupée** : Clinique Atlas doit FA-2026-00041 (12 450,00 MAD, 33 jours de retard) et FA-2026-00052 (3 520,00 MAD, 13 jours) → un seul e-mail de **Niveau 1**, « Total restant dû : 15 970,00 MAD ».

## Pièges fréquents
- **« Seule une facture émise peut faire l'objet d'un avoir. »** : émettre d'abord la facture.
- **« Impossible de créditer plus que facturé. »** : la somme des avoirs ne peut pas dépasser la facture.
- **« Montant imputé supérieur au reste dû de la facture. »** : réduire l'imputation, le reste devient une avance.
- **Chèque ou virement** : le numéro est obligatoire ; renseigner aussi l'**Échéance du chèque**.
- **Facture émise** : jamais modifiable ni supprimable ; seules les factures brouillon se suppriment.
- **« Ouvrez votre session de caisse pour rembourser en espèces. »** : ouvrir sa session ou rembourser par chèque ou virement.
- **« Le montant dépasse le crédit disponible (… MAD). »** : réduire le montant du remboursement.
- **« L'avoir n'est pas émis. »** : émettre l'avoir avant de l'affecter ou de le rembourser.
- **Surplus d'avoir fournisseur** : le remboursement par le fournisseur n'est pas encore géré ; garder le crédit pour ses prochaines factures.
- **« Période clôturée jusqu'au … »** : le document est daté dans un mois clôturé ; travailler dans la période ouverte (avoir daté du jour) ou demander la réouverture à l'administrateur.
- **Changement de régime de TVA** : exporter et archiver les relevés déjà déclarés avant de changer, les états sont recalculés.
- **Plafond de crédit** : le comptable ne peut pas déroger au plafond (droit « Dérogation plafond », administrateur) ; encaisser un règlement fait baisser l'encours du client.

## Pour aller plus loin
- [Trésorerie et paiements](../modules/tresorerie-paiements.md)
- [Ventes](../modules/ventes.md)
- [Achats et réception](../modules/achats-reception.md) (écarts de prix, avoirs fournisseur)
- [Caisse et comptoir](../modules/caisse-comptoir.md)
- [Comptabilité et conformité](../modules/comptabilite.md)
- [Paramètres](../modules/parametres.md)
- [Tableau de bord](../modules/tableau-de-bord.md)
- [E-mails et relances](../modules/emails-relances.md)
