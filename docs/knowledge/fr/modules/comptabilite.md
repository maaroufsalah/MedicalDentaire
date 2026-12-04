---
module: comptabilite
titre: Comptabilité et conformité marocaine — droit de timbre, délais de paiement (loi 69-21), balance âgée, TVA (débits / encaissements), relevé des déductions, journaux et écritures (CGNC), clôture de période, préparation de la facture électronique
rôles: [comptable, administrateur, caissier]
mots-clés: [comptabilité, conformité, droit de timbre, timbre, espèces, loi 69-21, délai de paiement, échéance, 60 jours, balance âgée, ancienneté, non échu, tranche, retard de paiement, état trimestriel, amende, pénalité, TVA, TVA collectée, TVA déductible, TVA récupérable, régime des débits, régime des encaissements, prorata, relevé des déductions, DGI, IF, ICE, journal des ventes, journal des achats, journal de caisse, journal de banque, opérations diverses, écritures, export comptable, CSV, Excel, plan comptable, CGNC, compte, 3421, 4411, 7111, 6111, 4455, 34552, 5161, 5141, 4458, compte auxiliaire, pièce équilibrée, clôture, période clôturée, rouvrir, verrouillage, facture électronique, UBL]
langue: fr
mis_à_jour: 2026-12-03
---

# Comptabilité et conformité

> **Important.** Tous les taux, délais, tranches et comptes de ce module sont des **paramètres** proposés par défaut. Chaque règle ci-dessous est **à valider par le comptable** avant usage réel (Paramètres → Comptabilité et conformité).

## 1. À quoi il sert

- Calculer le **droit de timbre** sur les encaissements en espèces et en sortir l'état mensuel.
- Respecter la **loi 69-21** sur les délais de paiement : échéance sur chaque facture, **balance âgée** clients et fournisseurs, **état trimestriel des retards de paiement** fournisseurs.
- Préparer les déclarations de **TVA** : journal de la TVA collectée, journal de la TVA déductible et **relevé des déductions** au format attendu par la DGI.
- Produire les **journaux comptables** (ventes, achats, caisse, banque, opérations diverses) et exporter les **écritures** (CSV ou Excel) pour le logiciel du comptable.
- **Clôturer une période** : plus aucune pièce comptable datée dans cette période ne peut être créée, modifiée, validée ou annulée.

## 2. Concepts clés

- **Droit de timbre** : taxe sur les paiements en espèces des factures. Taux par défaut 0,25 % (à valider). Il est enregistré à part sur l'encaissement : il ne diminue jamais ce qui est imputé sur la facture.
- **À la charge du client / de la société** : par défaut, le droit est **ajouté** à ce que paie le client. Le paramètre peut le mettre à la charge de la société.
- **Échéance** : date limite de paiement d'une facture. Elle vient de la condition de paiement du tiers ; sans condition, du **délai par défaut** (60 jours, à valider).
- **Balance âgée** : soldes ouverts à une date, répartis par ancienneté de l'échéance : **Non échu**, puis des tranches (par défaut 1–30, 31–60, 61–90, > 90 jours).
- **Retard de paiement** : facture fournisseur payée après son échéance, ou encore impayée à la fin du trimestre alors que l'échéance est passée.
- **Régime de TVA** : **débits** (TVA due à la facturation) ou **encaissements** (TVA due à l'encaissement). Paramètre de la société.
- **Déduction au mois du paiement** : la TVA déductible des achats est prise à la date où la facture fournisseur est payée (paramètre activé par défaut, à valider).
- **Écriture** : ligne comptable (date, journal, n° de pièce, compte, compte auxiliaire, libellé, débit, crédit). Les lignes d'une même **pièce** sont toujours équilibrées.
- **Compte auxiliaire** : code du client (CL…) ou du fournisseur (FR…) porté sur la ligne 3421 ou 4411.
- **Date de clôture** : « Clôturé jusqu'au » : tout ce qui est daté ce jour-là ou avant est verrouillé.

## 3. Procédures pas à pas

### 3.1 Régler les paramètres de conformité (administrateur)
1. Menu **Paramètres → Comptabilité et conformité**, onglet **Conformité**.
2. Carte **Droit de timbre** : cochez **Appliquer le droit de timbre**, vérifiez **Taux (%)**, **Arrondi**, **Minimum (MAD)** et **Ajouté au montant payé par le client**. L'exemple sous la carte montre le droit sur 1 230,00 MAD.
3. Carte **Délais de paiement (loi 69-21)** : **Délai par défaut (jours)**, **Tranches de la balance âgée (jours)** (ex. `30, 60, 90`), taux de l'amende indicative.
4. Carte **TVA** : **Régime de TVA** (Débits ou Encaissements) et **Déduction au mois du paiement**.
5. Cliquez **Enregistrer**.

### 3.2 Vérifier les comptes comptables (administrateur, avec le comptable)
1. **Paramètres → Comptabilité et conformité**, onglet **Comptes comptables**.
2. Chaque ligne indique l'**Utilisation** (ex. « Clients », « TVA facturée 20 % », « Trésorerie — Espèces »), le **Compte** et la valeur **Par défaut**.
3. Modifiez un compte dans la colonne **Compte** (un badge **Modifié** apparaît), puis **Enregistrer**. **Valeurs par défaut** remet toutes les valeurs proposées.

### 3.3 Encaisser en espèces avec droit de timbre
- **Écran Paiements** : **Caisse et paiements → Paiements → Encaissement**, mode **Espèces**. Sous le montant s'affiche « Droit de timbre : … à ajouter — total à recevoir … ». Enregistrez : le détail du paiement montre la ligne **Droit de timbre**.
- **Vente comptoir** : en espèces, les lignes **Droit de timbre** et **Total à payer** apparaissent au-dessus de **Monnaie à rendre** ; le ticket imprime le droit de timbre (voir [caisse-comptoir.md](caisse-comptoir.md)).

### 3.4 Sortir l'état du droit de timbre
1. **Comptabilité → Droit de timbre**.
2. Choisissez le **Mois** et l'**Année**.
3. Lisez les totaux (**Encaissements**, **Montant encaissé**, **Total du droit de timbre**) puis **Exporter en Excel**.

### 3.5 Consulter la balance âgée
1. **Comptabilité → Balance âgée**.
2. Onglet **Clients** ou **Fournisseurs**, date **À la date du**.
3. Chaque ligne donne, par tiers, le **Non échu**, chaque tranche et le **Total**. Cliquez le nom pour ouvrir la fiche.
4. **Exporter en Excel** : onglet « Synthèse » (par tiers) et onglet « Détail » (par facture, avec les jours de retard).

### 3.6 Préparer l'état trimestriel des retards de paiement
1. **Comptabilité → Retards de paiement**.
2. Choisissez le **Trimestre** et l'**Année** (par défaut le trimestre précédent).
3. Chaque ligne : fournisseur, ICE, facture, **Échéance**, **Date(s) de paiement**, **Jours de retard**, **Payé en retard**, **Non payé**, **Amende indicative**, **Situation**.
4. **Exporter en Excel**.

### 3.7 Préparer la déclaration de TVA
1. **Comptabilité → TVA**.
2. Choisissez la période (**Période** : Ce mois, Mois dernier, Ce trimestre, Trimestre dernier… ou les dates **Du** / **Au**).
3. Onglet **TVA collectée** : totaux par taux puis **Exporter la TVA collectée**.
4. Onglet **TVA déductible** : totaux par taux puis **Exporter le relevé des déductions** (fichier Excel au format de la DGI).
5. Le badge en haut rappelle le régime et la base de calcul (« base : factures de la période » ou « base : paiements de la période »).

### 3.8 Exporter les écritures pour le comptable
1. **Comptabilité → Journaux comptables**.
2. Choisissez la période, puis l'onglet **Tous**, **Ventes**, **Achats**, **Caisse**, **Banque** ou **Opérations diverses**.
3. Vérifiez les tuiles **Débit**, **Crédit** et **Écart débit − crédit** (toujours 0,00).
4. **Exporter en CSV** (logiciel comptable) ou **Exporter en Excel**. L'export suit l'onglet choisi.

### 3.9 Clôturer un mois
1. **Paramètres → Comptabilité et conformité**, onglet **Clôture de période**.
2. **Clôturer** → **Clôturer jusqu'au (inclus)** (par défaut le dernier jour du mois précédent), **Motif** facultatif → **Clôturer**.
3. Le badge affiche « Clôturé jusqu'au … » ; la ligne apparaît dans l'historique.

### 3.10 Rouvrir une période (administrateur uniquement)
1. Même onglet, **Rouvrir** → **Rouvrir à partir du** (date) et **Motif** (obligatoire) → **Rouvrir**.
2. La date de clôture recule à la veille de la date choisie ; l'opération est tracée (historique et journal d'activité).

## 4. Règles métier et calculs

### 4.1 Droit de timbre (exemple 1) — à valider par le comptable
Formule : droit = montant encaissé × taux ÷ 100, arrondi selon le paramètre, au moins le minimum s'il est renseigné.

Encaissement en espèces de **1 230,00 MAD** par la Clinique Atlas, taux 0,25 % :
- calcul brut : 1 230,00 × 0,25 % = 3,075 ;
- arrondi **Au centime** : **3,08 MAD** ; **Au dirham supérieur** : 4,00 ; **Au dirham le plus proche** : 3,00.

Avec « Ajouté au montant payé par le client » (défaut) :
- facture imputée : 1 230,00 ; droit de timbre : 3,08 ; **le client remet 1 233,08** ; la caisse reçoit 1 233,08.
- En vente comptoir : ticket de 1 230,00, le client donne 1 300,00 → **Total à payer** 1 233,08 → **Monnaie à rendre 66,92**.

Si le droit est à la charge de la société : le client paie 1 230,00, la caisse reçoit 1 230,00 et le droit (3,08) est une charge de la société.

Le droit de timbre s'applique aux encaissements clients en **Espèces** : écrans Paiements et Vente comptoir, et argent encaissé par un livreur (espèces) ou un transporteur (contre-remboursement), enregistré à la remise des fonds. Il ne s'applique pas aux chèques, virements ni cartes. Pour un livreur, le montant à encaisser comprend déjà le droit quand il est ajouté au montant payé par le client (voir [livraisons.md](livraisons.md) §4.1 et §4.4) — à valider.

### 4.2 Échéance de chaque facture (loi 69-21) — à valider
- Échéance = date de la facture + condition de paiement du tiers (champ **Condition de paiement** de la fiche client ou fournisseur).
- Sans condition : date + **Délai par défaut** (60 jours). Exemple : facture fournisseur du 01/07/2026 → échéance **30/08/2026**.
- Les factures déjà émises sans échéance ont reçu « date + 60 jours » lors de la mise à jour.

### 4.3 Balance âgée (exemple 2) — à valider
Solde d'une facture à la date choisie = TTC − paiements datés jusqu'à cette date − avoirs imputés jusqu'à cette date.
Jours de retard = date choisie − échéance ; 0 ou moins → **Non échu**.

Cabinet Dr Benali au **31/12/2026**, tranches 30 / 60 / 90 :

| Facture | Échéance | Solde | Jours de retard | Tranche |
|---|---|---|---|---|
| FA-…-101 | 15/01/2027 | 5 000,00 | −15 | Non échu |
| FA-…-095 | 10/12/2026 | 2 400,00 | 21 | 1–30 j |
| FA-…-080 | 15/10/2026 | 1 800,00 | 77 | 61–90 j |
| FA-…-060 (3 000,00, payé 1 000,00 le 20/12) | 01/08/2026 | 2 000,00 | 152 | > 90 j |

Total : **11 200,00** = 5 000,00 + 2 400,00 + 0,00 (31–60) + 1 800,00 + 2 000,00.

### 4.4 TVA : débits ou encaissements avec paiement partiel (exemple 3) — à valider
Facture du **20/03/2026** à la Clinique Atlas : ligne à 20 % (HT 10 000,00, TVA 2 000,00) + ligne à 7 % (HT 1 000,00, TVA 70,00) → TTC **13 070,00**. Paiement de **6 535,00** le **10/04/2026**.

- **Régime des débits** : TVA collectée de **mars** = 2 000,00 (20 %) + 70,00 (7 %) = **2 070,00** ; avril : 0.
- **Régime des encaissements** : mars : 0 ; **avril** = prorata du paiement :
  - TVA 20 % = 6 535,00 × 2 000,00 ÷ 13 070,00 = **1 000,00** ; HT 20 % = 5 000,00 ;
  - TVA 7 % = 6 535,00 × 70,00 ÷ 13 070,00 = **35,00** ; HT 7 % = 500,00 ;
  - contrôle : 5 000,00 + 1 000,00 + 500,00 + 35,00 = 6 535,00.
- Chaque part est arrondie au centime ; le taux le plus élevé absorbe l'éventuel centime d'écart pour que le total égale exactement le paiement.
- Un avoir imputé sur la facture n'est pas un encaissement : en régime des encaissements, il ne porte pas de TVA (la part non payée n'est jamais collectée). Un remboursement d'avoir au client diminue la TVA collectée du mois du remboursement.
- **TVA déductible** : par défaut prise au mois du **paiement** de la facture fournisseur (même prorata). Si **Déduction au mois du paiement** est désactivée et le régime est « Débits », elle est prise à la date de la facture fournisseur (avoirs fournisseur en moins).

### 4.5 D'une facture aux écritures (exemple 4) — comptes à valider
Facture **FA-2026-00042**, Cabinet Dr Benali (compte auxiliaire **CL00012**) : marchandises HT 10 000,00 + frais de livraison HT 50,00, TVA 20 % 2 010,00, TTC **12 060,00**.

Journal des ventes (VTE), pièce FA-2026-00042 :

| Compte | Auxiliaire | Débit | Crédit |
|---|---|---|---|
| 3421 Clients | CL00012 | 12 060,00 | |
| 7111 Ventes de marchandises | | | 10 000,00 |
| 7127 Frais de livraison facturés | | | 50,00 |
| 4455 TVA facturée 20 % | | | 2 010,00 |
| **Total** | | **12 060,00** | **12 060,00** |

Encaissement en espèces de la facture (journal de caisse CAI), droit de timbre 0,25 % ajouté : 12 060,00 × 0,25 % = **30,15**.

| Compte | Auxiliaire | Débit | Crédit |
|---|---|---|---|
| 5161 Caisse | | 12 090,15 | |
| 3421 Clients | CL00012 | | 12 060,00 |
| 4458 État — droit de timbre | | | 30,15 |

Autres pièces : facture fournisseur (ACH) D 6111 HT / D 34552 TVA / C 4411 TTC ; règlement fournisseur D 4411 / C banque ou caisse ; avoir client et avoir fournisseur : écritures inverses ; dépense de caisse D 6125 / C 5161 ; remise des fonds d'un transporteur D 5141 (versé) + D 6142 (frais) / C 3488 ; réévaluation de stock d'un écart de prix d'achat (OD) D 3111 / C 6114.
**Règle** : chaque pièce est contrôlée (total débit = total crédit). Si une pièce n'est pas équilibrée, l'export est refusé avec le numéro de la pièce.

### 4.6 Retard de paiement fournisseur (exemple 5) — amende indicative à valider
Facture **DI-778** de Dental Import SARL du 01/07/2026, échéance **30/08/2026**, payée 20 000,00 le **15/10/2026**.
- Jours de retard = 15/10 − 30/08 = **46 jours** → la facture figure dans l'état du **4e trimestre 2026** (paiement du trimestre).
- Amende indicative : mois de retard = 46 ÷ 30 arrondi au supérieur = 2 ; taux = 3 % (1er mois) + 0,85 % (mois suivant) = 3,85 % → 20 000,00 × 3,85 % = **770,00 MAD**.
- Une facture échue et non payée au 31/12/2026 figure aussi, en « Non payée », pour son reste dû (jours de retard comptés jusqu'à la fin du trimestre).

### 4.7 Clôture de période
- Période clôturée jusqu'au 30/11/2026 : une facture du 28/11 ne peut plus être annulée, un avoir ne peut pas être émis à une date de novembre, un paiement ne peut pas être saisi au 25/11.
- Un **paiement du 02/12** sur cette facture de novembre reste possible : régler une ancienne facture ne la modifie pas comptablement.
- Les **brouillons** restent modifiables ; à l'émission, une facture prend la date du jour.

## 5. Statuts et transitions

| Élément | États | Passage |
|---|---|---|
| Période | Ouverte → Clôturée | **Clôturer** (date ≥ dernière clôture, au plus aujourd'hui) |
| Période | Clôturée → Ouverte | **Rouvrir** (administrateur, motif obligatoire) |
| Ligne de retard | Payée en retard / Non payée | selon les paiements à la fin du trimestre |

## 6. Permissions

| Action | Permission | Rôles de démonstration |
|---|---|---|
| Voir et exporter les états (Journaux comptables, TVA, Balance âgée, Retards de paiement, Droit de timbre) | Voir et exporter les états comptables | Comptable, Administrateur |
| Voir les paramètres de conformité, les comptes et l'historique des clôtures | Voir les paramètres | Comptable, Administrateur |
| Modifier les paramètres et les comptes | Modifier les paramètres | Administrateur |
| Clôturer une période | Clôturer une période | Comptable, Administrateur |
| Rouvrir une période | Rouvrir une période clôturée | Administrateur uniquement |
| Voir le droit de timbre à l'encaissement | Voir les paiements | Caissier, Commercial, Comptable, Administrateur |

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| « Période clôturée jusqu'au … : … ne peut plus être créé, modifié, validé ou annulé. » | Le document est daté dans une période clôturée | Datez le document dans la période ouverte, ou demandez à l'administrateur de **Rouvrir** |
| « Cette date est déjà clôturée » | La date choisie est avant ou égale à la clôture actuelle | Choisissez une date plus récente |
| « La clôture ne peut pas dépasser la date du jour. » | Date de clôture dans le futur | Choisissez aujourd'hui ou avant |
| « Cette date n'est pas dans une période clôturée. » | Réouverture après la date de clôture | Choisissez une date ≤ la date de clôture |
| « Export refusé : la pièce … n'est pas équilibrée » | Écriture incohérente (cas anormal) | Signalez le numéro de pièce au support |
| « Tranches invalides… » | Tranches non croissantes ou mal saisies | Saisissez par ex. `30, 60, 90` |
| « Un compte ou un code journal ne contient que des lettres, des chiffres ou des points. » | Espace ou caractère spécial dans un compte | Corrigez le compte |
| « Période invalide… » | Date de fin avant la date de début, ou plus de deux ans | Corrigez les dates |

## 8. Liens avec les autres modules

- [tresorerie-paiements.md](tresorerie-paiements.md) : encaissements (droit de timbre), paiements, remises des fonds.
- [caisse-comptoir.md](caisse-comptoir.md) : droit de timbre à la caisse et sur le ticket.
- [ventes.md](ventes.md) et [achats-reception.md](achats-reception.md) : factures, avoirs, échéances, écarts de prix d'achat.
- [tiers.md](tiers.md) : condition de paiement, ICE, IF, codes clients et fournisseurs (comptes auxiliaires).
- [parametres.md](parametres.md) : page **Comptabilité et conformité**, conditions de paiement, taux de TVA.
- [livraisons.md](livraisons.md) : frais de livraison facturés, remises des fonds et frais des transporteurs.

**Facture électronique DGI** : le modèle de facture contient déjà l'essentiel (ICE / IF / RC du vendeur et de l'acheteur, numéro, dates, échéance, lignes, TVA par taux, totaux, lien avoir → facture). La transmission électronique (UBL) n'est pas encore faite.

## 9. FAQ

**Le droit de timbre s'applique-t-il à un paiement par chèque ?**
Non, seulement aux encaissements en **Espèces**, y compris l'argent encaissé par un livreur ou un transporteur (règle à valider par le comptable).

**Le client refuse de payer le droit de timbre en plus.**
Le paramètre **Ajouté au montant payé par le client** décide pour toute la société. Désactivé, le droit est à la charge de la société (charge comptable 6167). Voir exemple 1.

**Pourquoi la facture reste « Partiellement payée » à la caisse alors que le client a donné le montant du ticket ?**
Le droit de timbre est ajouté : il faut **Total à payer** (ticket + droit). Avec seulement le montant du ticket, la part imputée est réduite pour que montant + droit tiennent dans l'argent remis.

**Le droit de timbre d'un paiement annulé apparaît-il dans l'état ?**
Non : seuls les encaissements valides du mois sont listés.

**Ma balance âgée fournisseurs ne montre pas une avance que j'ai versée.**
La balance âgée liste les factures ouvertes. Les avances et avoirs non imputés se voient dans le relevé du tiers ; imputez-les pour réduire les soldes.

**Je change le régime de TVA en cours d'année : que se passe-t-il ?**
Les journaux de TVA sont recalculés selon le nouveau régime pour toutes les périodes consultées. Exportez et archivez les relevés de chaque période déclarée avant de changer.

**Pourquoi le journal de banque contient-il un compte 3488 ?**
Les fonds encaissés par un transporteur passent par ce compte d'attente : D 3488 à l'encaissement, puis C 3488 à la remise des fonds (avec les frais du transporteur en 6142).

**Puis-je corriger une facture d'un mois clôturé ?**
Non. Émettez un avoir daté dans la période ouverte, ou demandez la réouverture à l'administrateur (motif obligatoire).

**Le comptable veut d'autres numéros de compte.**
Onglet **Comptes comptables** : modifiez puis **Enregistrer**. Les exports suivants utilisent les nouveaux comptes.
