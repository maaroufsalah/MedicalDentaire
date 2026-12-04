---
module: tresorerie-paiements
titre: Paiements et sessions de caisse — encaissements, règlements fournisseurs, imputation, avances, fond de caisse, clôture et écart
rôles: [administrateur, caissier, commercial, acheteur, comptable]
mots-clés: [droit de timbre, timbre, période clôturée, clôture comptable, paiement, encaissement, règlement fournisseur, décaissement, espèces, chèque, virement, carte, contre-remboursement, numéro de chèque, échéance, imputation, facture ouverte, reste dû, avance, non imputé, annulation, chèque impayé, caisse, session de caisse, fond de caisse, dépense, apport, retrait, remboursement, clôture, espèces attendues, espèces comptées, écart, remboursement client, rembourser, crédit client, crédit disponible, avoir client, avoir fournisseur, avoirs imputés, relevé fournisseur, relevé client, solde, annulation de remboursement, remise des fonds, livreur, transporteur, frais transporteur, commission, écart de remise]
langue: fr
mis_à_jour: 2026-12-04
---

# Paiements et sessions de caisse

## 1. À quoi il sert

Ce module enregistre l'argent qui entre et qui sort :
- les **encaissements** des clients (chèque, virement, espèces, carte, contre-remboursement) ;
- les **règlements fournisseurs** ;
- les **remboursements** de crédit client (avoir non utilisé rendu au client) ;
- le **tiroir-caisse** du comptoir, sous forme de **sessions de caisse** : ouverture avec un fond, mouvements de la journée, clôture avec comptage et calcul de l'écart.

Chaque paiement est **imputé** sur les factures ouvertes du tiers. Ce qui n'est pas imputé reste une **avance** sur le compte. Tout se trouve dans le menu **Caisse et paiements** (entrées **Paiements** et **Sessions de caisse**). La vente au comptoir elle-même est décrite dans [caisse-comptoir.md](caisse-comptoir.md).

## 2. Concepts clés

- **Encaissement** : argent reçu d'un client. Numéro `ENC-2026-00001`, `ENC-2026-00002`…
- **Règlement fournisseur** (affiché **Décaissement** dans la colonne **Sens**) : argent payé à un fournisseur. Numéro `DEC-2026-…`.
- **Mode** : **Espèces**, **Chèque**, **Virement**, **Carte bancaire**, **Contre-remboursement**. **Contre-remboursement** est le mode des encaissements créés pour les expéditions confiées à un transporteur (voir 3.11).
- **Référence / N° de chèque** : obligatoire pour un chèque ou un virement. Un chèque peut aussi avoir une **Échéance du chèque**.
- **Factures ouvertes** : factures client émises (ou factures fournisseur validées) dont le reste dû est supérieur à zéro.
- **Imputation** : la part du paiement imputée sur une facture précise. Un paiement peut couvrir plusieurs factures.
- **Avance** (colonne **Non imputé**) : la part du paiement qui n'est imputée sur aucune facture. Elle diminue le solde du tiers.
- **Crédit client** : la part des avoirs client émis qui n'est ni imputée sur une facture ni remboursée (**Crédit disponible** sur l'avoir).
- **Remboursement client** : paiement **sortant** vers un client, qui consomme son crédit disponible. Il figure dans la liste des paiements et au relevé du client (« Remboursement »).
- **Avoir fournisseur** : diminue ce que vous devez à un fournisseur ; imputé sur ses factures (**Avoirs imputés**) ou gardé en crédit disponible pour ses prochaines factures.
- **Caisse** : un tiroir-caisse physique (ex. « Caisse comptoir Casablanca », code `CAISSE-1`), rattaché à un entrepôt.
- **Session de caisse** : la période entre l'ouverture et la clôture d'une caisse. Numéro `CS-2026-00001`. Une seule session ouverte à la fois par caisse.
- **Fond de caisse** : les espèces présentes dans le tiroir à l'ouverture.
- **Mouvement de caisse** : toute entrée ou sortie d'espèces dans la session : **Vente**, **Encaissement**, **Dépense**, **Apport**, **Retrait**, **Remboursement**.
- **Espèces attendues** : ce que le tiroir devrait contenir selon le logiciel.
- **Espèces comptées** : ce que vous comptez réellement à la clôture.
- **Écart** = Espèces comptées − Espèces attendues.

## 3. Procédures pas à pas

### 3.1 Enregistrer un encaissement client
1. Menu **Caisse et paiements › Paiements**.
2. Cliquez **Nouvel encaissement**.
3. Choisissez le **Client** (ex. Clinique Atlas). La liste **Factures ouvertes** s'affiche, la plus ancienne échéance en premier.
4. Choisissez le **Mode** (Chèque est proposé par défaut), saisissez le **Montant** et la **Date**.
5. Pour un chèque, saisissez le **N° de chèque** (obligatoire) et, si besoin, l'**Échéance du chèque**. Pour un virement, saisissez la **Référence** (obligatoire).
6. Le montant est réparti automatiquement sur les factures, les plus anciennes d'abord. Vous pouvez modifier chaque montant dans la colonne **Imputé**, ou cliquer **Imputer automatiquement** pour revenir à la répartition proposée.
7. En bas, vérifiez **Imputé** et **Avance** (le reste non imputé). Si **Dépassement** s'affiche en rouge, vous avez imputé plus que le montant : corrigez.
8. Cliquez **Enregistrer**. Le message « Paiement ENC-2026-… enregistré » confirme.

**Droit de timbre (mode Espèces).** Si le droit de timbre est activé (**Paramètres → Comptabilité et conformité**), le formulaire affiche sous le montant « Droit de timbre : … à ajouter — total à recevoir … ». Le montant saisi reste celui imputé sur les factures ; le droit est enregistré à part et apparaît dans le détail du paiement (ligne **Droit de timbre**). Voir [comptabilite.md](comptabilite.md) §4.1.

Raccourci : depuis une facture client émise (**Ventes › Factures**), le bouton **Encaisser** ouvre ce formulaire déjà rempli avec le client, la facture et son reste dû.

### 3.2 Enregistrer un règlement fournisseur
1. Menu **Caisse et paiements › Paiements**, puis **Nouveau décaissement**.
2. Choisissez le **Fournisseur** (ex. Dentalis Maroc). Ses factures fournisseur validées et non soldées apparaissent.
3. Choisissez le **Mode** (Virement par défaut), le **Montant**, la **Référence**, puis ajustez l'imputation comme pour un encaissement.
4. Cliquez **Enregistrer**.

### 3.3 Consulter et filtrer les paiements
1. Menu **Caisse et paiements › Paiements**.
2. Filtrez par sens (**Tous les sens**, Encaissement, Décaissement), par mode (**Tous les modes**…) et par période (**Du** / **Au**). La recherche accepte le numéro, le nom du tiers ou la référence.
3. Les colonnes affichent notamment le **Montant** et le **Non imputé** (en orange s'il reste une avance).
4. Cliquez une ligne pour voir le détail : mode, référence, échéance, statut, notes et la liste des **Imputations** (ou « Non imputé (avance sur compte) »).

### 3.4 Imputer une avance à une facture
1. Ouvrez le paiement qui a un **Non imputé** (avance).
2. Cliquez **Imputer** : les factures ouvertes du tiers s'affichent, la plus ancienne échéance en premier, avec l'avance déjà répartie.
3. Ajustez les montants si besoin (le total ne peut pas dépasser le non imputé), puis **Imputer**.

Effets : les imputations s'ajoutent au paiement, les factures passent en **Partiellement payée** ou **Payée**, le non imputé diminue. L'action est inscrite au journal d'activité.

### 3.5 Annuler un paiement
1. Ouvrez le paiement depuis la liste.
2. Cliquez **Annuler le paiement**.
3. Saisissez le **Motif de l'annulation** (obligatoire), par exemple « Chèque impayé ».
4. Cliquez **Confirmer l'annulation**.

Effets : le paiement passe en **Annulé**, chaque facture imputée retrouve son reste dû, le motif est ajouté aux notes et l'action est inscrite au journal d'activité. Si le paiement était en espèces dans une session encore ouverte, un mouvement **Remboursement** retire le montant des espèces attendues. Annuler un encaissement client demande le droit **Encaisser** ; annuler un règlement fournisseur demande le droit **Décaisser**.

### 3.6 Rembourser un client

1. Depuis l'avoir (**Ventes › Avoirs** → ouvrez l'avoir émis → **Rembourser**) ou depuis la fiche client (**Tiers › Clients** → ouvrez le client → **Rembourser** : les avoirs disponibles sont utilisés, les plus anciens d'abord).
2. Dans la fenêtre « Rembourser le client », saisissez le **Montant** (au plus le crédit disponible, rappelé en haut), le **Mode** (**Espèces**, **Chèque** ou **Virement**), la **Date**, la **Référence** (**N° de chèque** pour un chèque ; obligatoire pour un chèque ou un virement) et des **Notes** si besoin.
3. Cliquez **Rembourser**. Le message « Remboursement … enregistré. » confirme.

En **Espèces**, votre session de caisse doit être ouverte : « Le remboursement en espèces sort de votre session de caisse ouverte. » Un mouvement **Remboursement** diminue alors les espèces attendues.

Le remboursement apparaît dans **Caisse et paiements › Paiements** comme un paiement client sortant. Il est inscrit au journal d'activité. Pour l'annuler : ouvrez-le, **Annuler le paiement** avec un motif ; le crédit revient sur l'avoir et le relevé du client affiche « Annulation de remboursement ».

### 3.7 Créer une caisse
1. Menu **Caisse et paiements › Sessions de caisse**.
2. Cliquez **Nouvelle caisse**.
3. Saisissez le **Code** (ex. `CAISSE-2`), le **Nom** et l'**Entrepôt** dont sortira le stock vendu au comptoir. Laissez **Actif** coché.
4. Cliquez **Enregistrer**. Pour modifier une caisse, cliquez l'icône crayon sur sa carte.

### 3.8 Ouvrir une session de caisse
1. Menu **Caisse et paiements › Sessions de caisse**. Chaque caisse est une carte marquée **Ouverte** ou **Fermée**.
2. Sur une caisse fermée, cliquez **Ouvrir la caisse** (le même bouton existe sur l'écran **Vente comptoir**).
3. Comptez les espèces du tiroir et saisissez le **Fond de caisse** (0 est accepté).
4. Cliquez **Ouvrir la caisse**. Le message « Session CS-2026-… ouverte » confirme.

### 3.9 Saisir une dépense, un apport ou un retrait
1. Ouvrez la session : sur la carte de la caisse, **Voir la session** (ou bouton **Session** depuis la Vente comptoir).
2. Cliquez **Mouvement**.
3. Choisissez le **Type** : **Dépense** (achat payé en espèces, ex. fournitures), **Apport** (espèces ajoutées, ex. monnaie), **Retrait** (espèces sorties, ex. dépôt à la banque).
4. Saisissez le **Montant** et le **Motif** (tous deux obligatoires), puis **Enregistrer**.

### 3.10 Clôturer la caisse
1. Dans la session, cliquez **Clôturer la caisse**.
2. Le logiciel affiche les **Espèces attendues**.
3. Comptez le tiroir et saisissez les **Espèces comptées**. L'**Écart** se calcule en direct : vert à zéro, rouge si négatif (manque), orange si positif (excédent).
4. Ajoutez une note si besoin (ex. « Pièce de 5 MAD rendue en trop »), puis **Clôturer la caisse**.
5. La session passe en **Clôturée** ; l'écart est enregistré et visible dans la liste des sessions.

### 3.11 Encaissements issus d'une remise des fonds (livraisons)
Les encaissements des livraisons payées à la livraison ne se saisissent pas ici : ils sont créés automatiquement par **Livraisons → Remises des fonds → Valider la remise** (voir [livraisons.md](livraisons.md), section 3.10).
- Un encaissement par expédition, pour **Remis + Frais transporteur** (ce que le client a payé ; le transporteur a gardé ses frais).
- Mode : **Espèces** ou **Chèque** comme déclaré par le livreur ; **Contre-remboursement** pour un transporteur.
- Imputation sur les factures émises ouvertes de l'expédition, la plus ancienne d'abord. Ce qui reste (ou tout, si les bons ne sont pas encore facturés) devient une **avance** à imputer plus tard avec **Imputer** (voir 3.4).
- Les espèces entrent dans la session de caisse choisie sur la remise (mouvement **Encaissement**). Sans caisse choisie, la règle de 4.5 s'applique.
- Un **écart** (argent manquant) reste dû sur la facture du client.

Ces paiements apparaissent ensuite dans **Paiements** comme les autres. Exemple chiffré : [../faq/livraisons.md](../faq/livraisons.md).

## 4. Règles métier et calculs

### 4.1 Imputation automatique
- Les factures ouvertes sont triées par **échéance** (date de la facture si elle n'a pas d'échéance), puis par numéro.
- Le montant remplit chaque facture jusqu'à son reste dû, de la plus ancienne à la plus récente.
- Ce qui dépasse le total des restes dus devient une **avance**.
- On ne peut pas imputer sur une facture plus que son reste dû, ni imputer au total plus que le montant du paiement.
- Seules les factures émises (client) ou validées (fournisseur) peuvent recevoir un paiement.

**Exemple.** Clinique Atlas a trois factures ouvertes :

| Facture | Échéance | Reste dû |
|---|---|---|
| FA-2026-00010 | 15/10/2026 | 3 600,00 MAD |
| FA-2026-00014 | 15/11/2026 | 2 400,00 MAD |
| FA-2026-00019 | 30/11/2026 | 1 800,00 MAD |

Elle remet un chèque de **5 000,00 MAD** :
- FA-2026-00010 : 3 600,00 → reste 0,00, statut **Payée** ;
- FA-2026-00014 : 5 000,00 − 3 600,00 = **1 400,00** → reste 1 000,00, statut **Partiellement payée** ;
- FA-2026-00019 : 0,00 → inchangée ;
- Avance : 0,00 MAD.

Avec un chèque de **8 000,00 MAD**, les trois factures (7 800,00 MAD) sont soldées et **200,00 MAD** restent en avance (colonne **Non imputé**).

### 4.2 Solde d'un tiers
Solde client = total des restes dus de ses factures émises − total de ses avances − crédit disponible de ses avoirs. Exemple : factures non payées 2 640,00 MAD, avance 2 000,00 MAD, avoir disponible 140,00 MAD → solde **500,00 MAD**.

Solde fournisseur = total des restes dus de ses factures validées − avances versées − crédit disponible de ses avoirs fournisseur. Le reste dû d'une facture fournisseur = Total TTC − payé − avoirs imputés.

### 4.3 Relevés client et fournisseur
- Le **relevé client** montre les factures, les encaissements, les avoirs, les **Remboursements** (au débit, ils augmentent ce que le client doit puisqu'ils consomment son crédit) et les **Annulations de remboursement**.
- Le **relevé fournisseur** montre les factures, les règlements et les lignes **Avoir fournisseur**, qui diminuent ce que vous devez.
- Le remboursement par un fournisseur d'un surplus d'avoir (le fournisseur vous rend de l'argent) n'est pas encore géré : gardez ce crédit disponible pour ses prochaines factures (**Achats › Avoirs fournisseur** → **Imputer**).

### 4.4 Remboursement d'un crédit client
- Montant ≤ crédit disponible. Modes possibles : Espèces, Chèque, Virement.
- En espèces, il faut une session de caisse ouverte à votre nom ; le montant sort du tiroir (mouvement **Remboursement**).
- Exemple : Clinique Atlas a 100,00 MAD de crédit disponible. **Rembourser** 100,00 MAD en espèces → espèces attendues de la session −100,00 MAD, crédit disponible 0,00, relevé : « Remboursement 100,00 » au débit.

### 4.5 Paiements en espèces et tiroir
- Un encaissement en **Espèces** saisi dans **Paiements** est rattaché à la session ouverte **par vous** (mouvement **Encaissement**). Si vous n'avez pas de session ouverte, il est enregistré sans toucher à un tiroir.
- Une remise des fonds validée met les espèces dans la session choisie sur la remise ; avec **Aucune (trésorerie)**, la règle ci-dessus s'applique (votre session ouverte, sinon trésorerie seule).
- Un règlement fournisseur en espèces crée un mouvement **Dépense** dans votre session ouverte.
- Un remboursement client en espèces crée un mouvement **Remboursement** dans votre session ouverte (obligatoire).
- Comme une dépense ou un retrait, un règlement fournisseur ou un remboursement en espèces ne peut pas dépasser les espèces attendues de votre session : *exemple* fond de caisse 100,00, règlement fournisseur de 150,00 en espèces → refusé (« Pas assez d'espèces dans la caisse. ») ; 100,00 passe et les espèces attendues tombent à 0,00.
- Les ventes en espèces du comptoir créent un mouvement **Vente** (montant dû seulement, la monnaie rendue n'est pas comptée).
- Chèque, virement et carte ne changent pas les espèces attendues. Payés au comptoir, ils sont tout de même rattachés à la session : le bloc **Ventes et encaissements par mode** de la session montre tous les modes.

### 4.5 bis Droit de timbre sur les espèces (à valider par le comptable)
- Concerne les **encaissements clients en Espèces** : écrans Paiements et Vente comptoir, et espèces collectées par un livreur ou un transporteur (contre-remboursement), à la validation de la remise des fonds (voir [livraisons.md](livraisons.md) §4.4). Pas de droit sur les chèques, virements, cartes ni règlements fournisseurs.
- Droit = montant × taux (0,25 % par défaut), arrondi selon le paramètre.
- Ajouté au montant payé par le client (par défaut) : la session de caisse reçoit montant + droit.

*Exemple* : encaissement de 1 230,00 MAD de la Clinique Atlas en espèces → droit 3,08 → le client remet **1 233,08 MAD** ; la facture est réduite de 1 230,00 ; les espèces attendues augmentent de 1 233,08. L'état mensuel se trouve dans **Comptabilité → Droit de timbre**.
- L'annulation d'un paiement en espèces rend aussi le droit de timbre (mouvement **Remboursement** du montant total encaissé).

### 4.6 Espèces attendues et écart
Espèces attendues = Fond de caisse + Ventes + Encaissements + Apports − Dépenses − Retraits − Remboursements.

**Exemple.** Session CS-2026-00012 sur `CAISSE-1` :

| Ligne | Montant |
|---|---|
| Fond de caisse | 500,00 MAD |
| Ventes comptoir en espèces (3 ventes : 133,20 + 450,00 + 86,40) | + 669,60 MAD |
| Encaissement espèces de Cabinet Dr Benali | + 300,00 MAD |
| Dépense « fournitures de bureau » | − 45,00 MAD |
| Retrait « dépôt banque » | − 400,00 MAD |
| **Espèces attendues** | **1 024,60 MAD** |

Une vente de 1 200,00 MAD payée par carte ce jour-là n'entre pas dans ce calcul.
À la clôture, le caissier compte **1 021,40 MAD** : Écart = 1 021,40 − 1 024,60 = **− 3,20 MAD** (manque, affiché en rouge).

### 4.7 Autres règles
- Une seule session **Ouverte** par caisse ; plusieurs caisses peuvent être ouvertes en même temps.
- Le fond de caisse ne peut pas être négatif.
- Une **Dépense** ou un **Retrait** ne peut pas dépasser les espèces attendues du moment.
- Seuls **Dépense**, **Apport** et **Retrait** se saisissent à la main ; Vente, Encaissement et Remboursement sont créés automatiquement (Remboursement : annulation d'un paiement en espèces ou remboursement d'un avoir client en espèces).
- Une session clôturée ne se rouvre pas et ne reçoit plus de mouvement.
- Un paiement en espèces dont la session est déjà clôturée ne peut plus être annulé (son annulation devrait sortir l'argent d'un tiroir déjà compté). Un paiement par carte, chèque ou virement rattaché à une session clôturée reste annulable.
- Le journal des paiements ne s'efface jamais : une erreur se corrige par une annulation avec motif.
- **Période clôturée** : un paiement, un mouvement de caisse ou une remise des fonds ne peut pas être saisi ni annulé à une date située dans une période clôturée (**Paramètres → Comptabilité et conformité**, onglet **Clôture de période**). Payer aujourd'hui une facture d'un mois clôturé reste possible.

## 5. Statuts et transitions

**Paiement**
- **Validé** : à l'enregistrement.
- **Validé → Annulé** : par **Annuler le paiement** (motif obligatoire). Irréversible.

**Facture (côté paiement)**
- **Émise → Partiellement payée → Payée** au fil des imputations.
- L'annulation d'un paiement fait revenir la facture au statut correspondant à son nouveau reste dû.

**Caisse** (carte) : **Ouverte** si une session est en cours, sinon **Fermée**.

**Session de caisse**
- **Ouverte** : à l'ouverture avec fond de caisse.
- **Ouverte → Clôturée** : par **Clôturer la caisse** avec les espèces comptées. Irréversible.

## 6. Permissions

| Permission (libellé à l'écran) | Ce qu'elle permet | Rôles de démonstration |
|---|---|---|
| Voir les paiements | Accéder à **Paiements**, voir le détail et les factures ouvertes | Administrateur, Commercial, Acheteur, Caissier, Comptable |
| Encaisser | Bouton **Nouvel encaissement** ; **Imputer** et **Annuler le paiement** d'un encaissement client | Administrateur, Commercial, Caissier |
| Décaisser | Bouton **Nouveau décaissement** ; **Imputer** et **Annuler le paiement** d'un règlement fournisseur ; **Rembourser** un client et annuler un remboursement | Administrateur, Acheteur, Comptable |
| Voir la caisse | Accéder à **Sessions de caisse** et au détail d'une session | Administrateur, Caissier |
| Ouvrir / fermer la caisse | **Ouvrir la caisse**, **Mouvement**, **Clôturer la caisse** | Administrateur, Caissier |
| Gérer les caisses | **Nouvelle caisse**, modifier une caisse | Administrateur |
| Voir les tiers | Choisir le client ou le fournisseur dans le formulaire de paiement | Tous les rôles de démonstration |

Sans **Voir les tiers**, le formulaire affiche : « Encaissez depuis la facture (Ventes → Factures → Encaisser) : la liste des partenaires n'est pas accessible avec vos droits. » Le magasinier (Warehouse) n'a aucun droit sur les paiements ni la caisse.

**Valider la remise** (Livraisons → Remises des fonds) demande le droit **Gérer les remises des fonds** et le droit **Encaisser**. Voir [livraisons.md](livraisons.md), section 6.

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Bouton **Enregistrer** grisé | Chèque ou virement sans numéro, montant à zéro, tiers non choisi, ou **Dépassement**. | Saisissez le N° de chèque / la Référence, un montant, le tiers ; réduisez les imputations. |
| Montant imputé supérieur au reste dû de la facture. | Une imputation dépasse le reste dû (souvent : la facture a été payée entre-temps). | Rechargez la page, cliquez **Imputer automatiquement**. |
| Période clôturée jusqu'au … : … ne peut plus être créé, modifié, validé ou annulé. | La date du paiement (ou du paiement à annuler) est dans une période clôturée. | Saisissez le paiement à une date de la période ouverte ; pour annuler, demandez la réouverture à l'administrateur. |
| Seule une facture émise peut faire l'objet d'un avoir. | Imputation sur une facture brouillon ou annulée (même message que pour les avoirs). | Émettez d'abord la facture dans **Ventes › Factures**. |
| Choisissez un client ou un fournisseur. | Aucun tiers sélectionné. | Choisissez le tiers. |
| Déjà annulé. | Le paiement est déjà en Annulé. | Rien à faire. |
| Ce paiement en espèces appartient à une session de caisse clôturée : il ne peut plus être annulé. Enregistrez une sortie de caisse dans la session en cours. | Annulation d'un paiement en espèces d'une session clôturée. | Enregistrez la correction dans la session du jour (**Retrait** avec motif) et prévenez l'administrateur. |
| La session de caisse est fermée : ouvrez la caisse. | Mouvement ou vente sur une session clôturée. | Ouvrez une nouvelle session. |
| Les montants imputés dépassent le reste non imputé du paiement. | **Imputer** plus que le non imputé. | Réduisez les montants. |
| Une session est déjà ouverte sur cette caisse. | Deux ouvertures de la même caisse (deux postes en même temps). | Utilisez la session existante (**Voir la session**) ou créez une deuxième caisse. |
| Pas assez d'espèces dans la caisse. | Dépense, retrait, règlement fournisseur ou remboursement client en espèces supérieur aux espèces attendues de votre session ouverte. | Vérifiez le montant ; faites d'abord un Apport si de l'argent a été ajouté, ou réglez par chèque ou virement. |
| Le montant ne peut pas être négatif. | Fond de caisse négatif. | Saisissez 0 ou le montant réel. |
| Ouvrez votre session de caisse pour rembourser en espèces. | Remboursement en espèces sans session ouverte à votre nom. | Ouvrez la caisse, ou remboursez par chèque ou virement. |
| Le montant dépasse le crédit disponible (… MAD). | Remboursement supérieur au crédit disponible. | Réduisez le montant. |
| Mode de remboursement : espèces, chèque ou virement. | Carte ou contre-remboursement choisi pour un remboursement. | Choisissez Espèces, Chèque ou Virement. |
| L'avoir n'est pas émis. | Remboursement d'un avoir encore en brouillon. | Faites émettre l'avoir (comptable ou administrateur). |

## 8. Liens avec les autres modules

- [Ventes](ventes.md) : le bouton **Encaisser** d'une facture émise ouvre l'encaissement prérempli ; les statuts Partiellement payée / Payée viennent des imputations ; les avoirs client donnent du crédit à imputer ou à rembourser.
- [Achats et réception](achats-reception.md) : les factures fournisseur validées sont réglées par **Nouveau décaissement** ; les avoirs fournisseur réduisent leur reste dû.
- [Tiers](tiers.md) : le solde client ou fournisseur tient compte des avances et du crédit disponible ; relevés ; bouton **Rembourser** sur la fiche client.
- [Vente comptoir](caisse-comptoir.md) : chaque vente au comptoir crée des paiements rattachés à la session ouverte.
- [Livraisons](livraisons.md) : **Valider la remise** crée les encaissements des livraisons (espèces, chèque ou **Contre-remboursement**), avec avance si les bons ne sont pas facturés ; les frais et commissions des transporteurs sont tracés sur la remise (traitement comptable **À valider par le comptable**).
- [Paramètres](parametres.md) : droits des rôles, numérotation (ENC, DEC, CS), journal d'activité (paiements, annulations, ouvertures et clôtures de caisse, mouvements).
- [Tableau de bord](tableau-de-bord.md) : chiffres d'encaissement.
- [Comptabilité et conformité](comptabilite.md) : droit de timbre, journaux de caisse et de banque, clôture de période.
- Rôles : [caissier](../roles/caissier.md), [comptable](../roles/comptable.md), [commercial](../roles/commercial.md), [acheteur](../roles/acheteur.md), [administrateur](../roles/administrateur.md).
- FAQ détaillée : [Caisse et paiements](../faq/caisse-et-paiements.md), [Livraisons](../faq/livraisons.md).

## 9. FAQ

**Un client paie deux factures avec un seul chèque : dois-je faire deux encaissements ?**
Non. Un seul encaissement, réparti sur les deux factures dans la colonne **Imputé**.

**Je veux payer la facture la plus récente en premier.**
Videz les montants proposés et saisissez vous-même l'imputation facture par facture avant d'enregistrer.

**Comment rendre à un client le crédit d'un avoir ?**
Avec **Rembourser** (depuis l'avoir ou la fiche client). Voir 3.6 et [../faq/caisse-et-paiements.md](../faq/caisse-et-paiements.md).

**Le fournisseur doit me rembourser un avoir : comment l'enregistrer ?**
Ce cas n'est pas encore géré. Gardez le crédit et imputez-le sur ses prochaines factures (**Imputer** sur l'avoir fournisseur).

**Le client paie plus que ce qu'il doit.**
Le surplus est enregistré comme **Avance** (colonne **Non imputé**) et diminue son solde.

**Un chèque est revenu impayé.**
Annulez le paiement avec le motif « Chèque impayé » : la facture retrouve son reste dû. Voir la FAQ détaillée.

**Une avance peut-elle payer une facture émise plus tard ?**
Oui : ouvrez le paiement, **Imputer**, choisissez la facture. Voir 3.4.

**Peut-on modifier un paiement ?**
Non. Annulez-le avec un motif et ressaisissez-le correctement.

**Pourquoi les espèces attendues n'incluent-elles pas mes ventes par carte ?**
Les espèces attendues ne comptent que l'argent liquide du tiroir. La carte, le chèque et le virement n'y entrent pas ; ils apparaissent dans **Ventes et encaissements par mode**.

**Le transporteur a encaissé pour nous : comment saisir le paiement du client ?**
Ne le saisissez pas à la main. Faites la remise des fonds dans **Livraisons → Remises des fonds** : **Valider la remise** crée l'encaissement en **Contre-remboursement**. Voir [livraisons.md](livraisons.md).

**Qui peut voir l'écart de caisse ?**
Toute personne ayant **Voir la caisse** : il figure dans la liste des sessions et dans le détail de la session clôturée.
