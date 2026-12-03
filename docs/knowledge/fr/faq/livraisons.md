---
module: livraisons
titre: FAQ Livraisons — questions complexes avec exemples chiffrés
rôles: [caissier, comptable, magasinier, commercial, livreur, administrateur]
mots-clés: [remise des fonds, contre-remboursement, commission, frais transporteur, écart de remise, motif de l'écart, remis, attendu, avance, reste dû, montant à encaisser, retour en stock, avoir brouillon, livreur, espèces, chèque, caisse, transporteur, Atlas Express]
langue: fr
mis_à_jour: 2026-12-03
---

# FAQ Livraisons

Les montants et les noms sont fictifs. Le fonctionnement détaillé est dans [../modules/livraisons.md](../modules/livraisons.md).

## 1. Le transporteur a viré moins que prévu : comment enregistrer la remise des fonds ?

**Le transporteur.** Atlas Express : **Frais par défaut HT** 35,00 MAD ; **Commission contre-remboursement** 1,5 % du montant encaissé, fixe 0,00, minimum 10,00 MAD.

**Les expéditions.** Trois expéditions confiées à Atlas Express sont **Livrées**, avec ces montants encaissés :

| Expédition | Client | Facture | Encaissé |
|---|---|---|---|
| EXP-2026-00041 | Clinique Atlas | FA-2026-00120 (1 200,00 TTC, émise) | 1 200,00 |
| EXP-2026-00042 | Cabinet Dr Benali | pas encore facturé | 480,00 |
| EXP-2026-00043 | Pharmacie Al Amal | FA-2026-00121 (300,00 TTC, émise) | 300,00 |

**Étape 1 — la commission.** Commission = maximum(minimum ; fixe + 1,5 % × encaissé).
- 1 200,00 × 1,5 % = 18,00 → **18,00** ;
- 480,00 × 1,5 % = 7,20 → inférieur au minimum → **10,00** ;
- 300,00 × 1,5 % = 4,50 → inférieur au minimum → **10,00**.

**Étape 2 — les frais transporteur** = frais de livraison 35,00 + commission :
- 35,00 + 18,00 = **53,00** ;
- 35,00 + 10,00 = **45,00** ;
- 35,00 + 10,00 = **45,00**.

**Étape 3 — le Remis proposé** = Attendu − Frais transporteur :
- 1 200,00 − 53,00 = **1 147,00** ;
- 480,00 − 45,00 = **435,00** ;
- 300,00 − 45,00 = **255,00**.

**Étape 4 — le virement réel.** Atlas Express a viré 1 832,00 MAD au lieu de 1 837,00 MAD : il manque 5,00 MAD sur la troisième expédition. Le caissier saisit **250,00** dans **Remis** pour EXP-2026-00043.
Écart = Remis + Frais − Attendu = 250,00 + 45,00 − 300,00 = **− 5,00**. Le **Motif de l'écart** est obligatoire, par exemple « Virement Atlas Express inférieur de 5,00 MAD, réclamation en cours ». Il choisit **Caisse** : **Aucune (trésorerie)** et saisit la **Référence du virement**.

**La remise des fonds RDF-2026-00007 :**

| Expédition | Attendu | Frais transporteur | Remis | Écart |
|---|---|---|---|---|
| EXP-2026-00041 | 1 200,00 | 53,00 | 1 147,00 | 0,00 |
| EXP-2026-00042 | 480,00 | 45,00 | 435,00 | 0,00 |
| EXP-2026-00043 | 300,00 | 45,00 | 250,00 | − 5,00 |
| **Total** | **1 980,00** | **143,00** | **1 832,00** | **− 5,00** |

Contrôle : 1 832,00 + 143,00 − 1 980,00 = − 5,00.

**Étape 5 — Valider la remise.** Un encaissement client est créé par expédition, pour **Remis + Frais transporteur**, en mode **Contre-remboursement** :

| Client | Encaissement | Effet |
|---|---|---|
| Clinique Atlas | 1 147,00 + 53,00 = **1 200,00** | Imputé sur FA-2026-00120 → reste dû 0,00, facture **Payée** |
| Cabinet Dr Benali | 435,00 + 45,00 = **480,00** | Pas de facture émise → **avance** de 480,00, à imputer après facturation (**Imputer** sur le paiement) |
| Pharmacie Al Amal | 250,00 + 45,00 = **295,00** | Imputé sur FA-2026-00121 → reste dû **5,00**, facture **Partiellement payée** |

Total des encaissements : 1 200,00 + 480,00 + 295,00 = **1 975,00** = 1 832,00 reçus + 143,00 de frais gardés par le transporteur.

**Pourquoi l'encaissement est-il plus élevé que l'argent reçu ?** Parce que chaque client a payé la totalité au transporteur ; c'est le transporteur qui a gardé ses frais (143,00 au total, tracés sur la remise). Les 5,00 MAD manquants ne sont pas considérés comme payés : ils restent **dus sur la facture de Pharmacie Al Amal** jusqu'à leur règlement (versement du transporteur ou du client, enregistré comme un encaissement normal).

Comment enregistrer en comptabilité les 143,00 MAD de frais et commission (charge de transport, TVA sur la facture du transporteur) : **À valider par le comptable**.

## 2. Mon livreur rentre avec des espèces et un chèque : où va l'argent ?

**Situation.** Livreur Démo a livré deux expéditions :
- EXP-2026-00050, Cabinet Dr Benali : encaissé **120,00 MAD**, mode **Espèces** ;
- EXP-2026-00051, Clinique Atlas : encaissé **162,00 MAD**, mode **Chèque**, N° de chèque 0045812.

Le caissier crée la remise depuis **Fonds à remettre**, choisit **Caisse** : la session ouverte de `CAISSE-1`.
- Frais transporteur : **0,00** (livreur interne).
- Remis proposé = Attendu : 120,00 et 162,00. Le livreur rend bien les deux → écart 0.

**Valider la remise** crée :
- un encaissement de **120,00 MAD en espèces** pour Cabinet Dr Benali → mouvement **Encaissement** dans la session de `CAISSE-1` : espèces attendues + 120,00 ;
- un encaissement de **162,00 MAD par chèque** pour Clinique Atlas → il n'entre pas dans les espèces attendues.

Si le livreur n'avait rendu que 100,00 MAD d'espèces : Remis 100,00, écart 100,00 + 0,00 − 120,00 = **− 20,00**, motif obligatoire ; l'encaissement serait de 100,00 MAD et 20,00 MAD resteraient dus par Cabinet Dr Benali.

## 3. Comment est calculé le montant à encaisser proposé ?

**Situation.** Expédition pour Clinique Atlas avec deux BL :
- BL-2026-00060, déjà facturé sur FA-2026-00130 (900,00 TTC), dont 300,00 déjà payés → reste dû **600,00** ;
- BL-2026-00061, pas encore facturé : 4 unités livrées d'une ligne de commande de 10 unités dont le total TTC est 720,00 → 4 × 720,00 ÷ 10 = **288,00** ;
- frais de livraison facturés au client : 35,00 HT, article « Frais de livraison » à 20 % → **42,00** TTC.

Montant proposé = 600,00 + 288,00 + 42,00 = **930,00 MAD**.

Si FA-2026-00130 couvrait aussi un autre BL qui n'est pas dans cette expédition, son reste dû compterait quand même en entier.

## 4. Retour en stock d'une expédition déjà facturée : que se passe-t-il ?

**Situation.** EXP-2026-00070 pour Cabinet Dr Benali est en **Échec** (cabinet fermé définitivement). Elle contient BL-2026-00080 : 5 boîtes de gants, lot L2409, emplacement A-01-02, déjà facturées sur FA-2026-00140 (émise). Aucune facture brouillon ne contient ce BL.

**Retour en stock** :
1. Les 5 boîtes rentrent en stock dans le lot L2409, emplacement A-01-02 (mouvement **Retour client** avec la référence EXP-2026-00070).
2. BL-2026-00080 passe en **Retournée** : il ne peut plus être facturé.
3. Un **avoir en brouillon** est créé sur FA-2026-00140 pour les 5 boîtes, **sans remise en stock** (elles sont déjà revenues).
4. Le comptable ou l'administrateur l'émet : le reste dû de la facture baisse d'autant (ou devient du crédit client si elle était payée).

Les frais de livraison facturés ne sont pas crédités automatiquement.

Si une facture **brouillon** contenait encore BL-2026-00080, le retour serait refusé : supprimez d'abord le brouillon.
