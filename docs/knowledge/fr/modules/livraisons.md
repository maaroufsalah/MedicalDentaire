---
module: livraisons
titre: Livraisons — expéditions, tournées, ma tournée, transporteurs et remises des fonds (contre-remboursement)
rôles: [livreur, magasinier, commercial, caissier, comptable, administrateur]
mots-clés: [livraison, expédition, EXP, bon de livraison, BL, expédier, tournée, feuille de route, ma tournée, livreur, transporteur, numéro de suivi, suivi, colis, poids, créneau, bordereau, bordereau d'expédition, frais de livraison, facturer les frais, montant à encaisser, droit de timbre, contre-remboursement, COD, commission, remise des fonds, RDF, fonds à remettre, écart de remise, motif de l'écart, preuve de livraison, signature, photo, réceptionnaire, échec, reprogrammer, retour en stock, retournée, en retard, annuler l'expédition]
langue: fr
mis_à_jour: 2026-12-03
---

# Livraisons

## 1. À quoi il sert

Le module **Livraisons** organise le transport de la marchandise jusqu'au client, une fois le bon de livraison validé dans **Ventes**. Il permet :
- de créer une **expédition** pour un ou plusieurs bons de livraison d'un même client ;
- de la confier à un **livreur** de l'entreprise ou à un **transporteur** (ex. Atlas Express, Rapide Colis) ;
- d'organiser les **tournées** des livreurs et d'imprimer leur **feuille de route** ;
- au livreur, de suivre **Ma tournée** sur son téléphone, d'appeler le client et de confirmer chaque livraison avec une signature ou une photo ;
- de suivre l'argent encaissé à la livraison (**contre-remboursement**) jusqu'à sa **remise des fonds** à l'entreprise ;
- de facturer, si besoin, des **frais de livraison** au client ;
- de traiter les échecs : reprogrammer, ou remettre la marchandise en stock.

Menu **Livraisons** : **Expéditions**, **Tournées**, **Ma tournée** (livreur uniquement), **Remises des fonds**, **Transporteurs**. Un utilisateur livreur arrive directement sur **Ma tournée** à la connexion.

## 2. Concepts clés

- **Expédition** : le transport d'un ou plusieurs bons de livraison validés d'un même client vers une adresse, à une date. Numéro `EXP-2026-00001`, `EXP-2026-00002`… (numérotation réglable dans **Paramètres**, comme les autres documents).
- **Mode** : **Livreur interne** (un salarié de l'entreprise) ou **Transporteur** (société de transport externe).
- **Livreur** : utilisateur du logiciel qui livre pour l'entreprise. Il ne voit que ses propres expéditions dans **Ma tournée**.
- **Transporteur** : société externe (ex. Atlas Express). Elle a des **frais par défaut** et peut prélever une **commission** sur l'argent qu'elle encaisse pour vous.
- **Créneau** : **Journée**, **Matin (9h-12h)**, **Après-midi (14h-18h)**, **Soir (18h-20h)**.
- **N° de suivi** : numéro donné par le transporteur. Si le transporteur a un modèle d'URL de suivi, le numéro devient cliquable.
- **Montant à encaisser** : l'argent que le livreur ou le transporteur doit récupérer auprès du client à la livraison (contre-remboursement). Le logiciel propose un montant (**Proposé**), modifiable.
- **Frais de livraison HT** : coût de la livraison. S'il est **facturé au client**, il apparaît sur sa facture ; sinon c'est seulement un coût pour l'entreprise.
- **Tournée** : l'ensemble des expéditions d'un livreur pour une date, dans un ordre de passage.
- **Feuille de route** : le document PDF de la tournée, que le livreur emporte et que le client signe.
- **Bordereau d'expédition** : le document PDF qui accompagne les colis d'une expédition.
- **Preuve de livraison** : le **Nom du réceptionnaire** et une **Signature** dessinée à l'écran ou une **Photo**.
- **Remise des fonds** : le moment où le livreur ou le transporteur rend à l'entreprise l'argent encaissé chez les clients. Numéro `RDF-2026-00001`.
- **Écart de remise** : différence entre ce qui est rendu (plus les frais du transporteur) et ce qui a été encaissé. Un écart négatif = de l'argent manque.
- **En retard** : une expédition encore **À préparer**, **Prête** ou **En cours de livraison** alors que sa **Date prévue** est passée. Ce n'est pas un statut mais un repère.

## 3. Procédures pas à pas

### 3.1 Paramétrer un transporteur
1. Menu **Livraisons → Transporteurs** → nouveau transporteur.
2. Saisissez le **Nom** (ex. Atlas Express) et le **Téléphone**.
3. **Modèle d'URL de suivi** : l'adresse de suivi du transporteur avec `{tracking}` à la place du numéro (ex. `https://suivi.atlas-express.ma/colis/{tracking}`). Le numéro de suivi devient alors un lien.
4. **Frais par défaut HT** (ex. 35,00 MAD) : proposés dans chaque nouvelle expédition confiée à ce transporteur.
5. **Commission contre-remboursement** : **% du montant**, **Montant fixe** et **Minimum** (ex. 1,5 %, 0,00, minimum 10,00 MAD). Voir 4.3.
6. **Intégration** : **Manuelle**. Aujourd'hui, le numéro de suivi est saisi à la main et les statuts sont mis à jour à la main. Les connexions directes avec les transporteurs viendront plus tard.
7. Enregistrez.

### 3.2 Choisir l'article « Frais de livraison »
Nécessaire pour facturer des frais de livraison aux clients.
1. **Livraisons → Transporteurs** → **Paramètres de livraison**.
2. Choisissez l'**Article « Frais de livraison »** (un article de service du catalogue, avec sa TVA).
3. Enregistrez.

Sans cet article, les frais ne sont pas ajoutés aux factures et **Facturer les frais** affiche une erreur (voir 7).

### 3.3 Créer une expédition
Deux chemins :
- **Livraisons → Expéditions → Nouvelle expédition**, puis choisissez le client et un ou plusieurs **bons de livraison validés** de ce client ;
- depuis un bon de livraison **Validé** (**Ventes → Bons de livraison**), bouton **Expédier** : le bon est déjà sélectionné.

Ensuite :
1. Vérifiez l'**Adresse** (reprise de l'adresse de livraison du client, sinon de son adresse de facturation), le **Complément d'adresse**, la **Ville** et le **Code postal**.
2. Vérifiez le **Contact** et le **Téléphone** (repris du premier contact du client).
3. Choisissez la **Date prévue** et le **Créneau**.
4. Choisissez le **Mode** :
   - **Livreur interne** → choisissez le **Livreur** ;
   - **Transporteur** → choisissez le **Transporteur** et saisissez le **N° de suivi** quand vous l'avez.
5. Saisissez le nombre de **Colis** et le **Poids (kg)**.
6. **Frais de livraison HT** : proposé avec les frais par défaut du transporteur ; modifiable. Cochez **Facturer les frais au client** si le client doit les payer.
7. **Montant à encaisser** : le montant **Proposé** est calculé automatiquement (voir 4.1). Corrigez-le si nécessaire (ex. 0 si le client paie par virement à 30 jours).
8. **Notes** (facultatif), puis **Créer l'expédition**.

L'expédition est créée au statut **À préparer** avec son numéro EXP-….

### 3.4 Faire avancer une expédition
Sur la page de l'expédition :
1. Colis prêts → **Marquer prête** (retour possible avec **Remettre à préparer**).
2. Départ → **Démarrer la livraison** : statut **En cours de livraison**. Il faut un livreur (mode Livreur interne) ou un transporteur (mode Transporteur).
3. Livraison faite → **Confirmer la livraison** : saisissez le montant encaissé (et, pour un livreur interne, la preuve : voir 3.7).
4. Livraison impossible → **Signaler un échec** avec un **motif** obligatoire (ex. « Cabinet fermé »).
5. Avant le départ, **Modifier** (en **À préparer**, **Prête** ou **Échec**) ou **Annuler l'expédition** (en **À préparer** ou **Prête** seulement). Une expédition annulée libère ses bons de livraison.

Chaque changement de statut est noté dans l'**historique** de l'expédition : statut, date et heure, utilisateur, note.

### 3.5 Imprimer le bordereau d'expédition
Sur l'expédition, **Bordereau**, puis la langue : **FR**, **AR** ou **bilingue**. Le bordereau contient : l'adresse **Livrer à** et le contact, les numéros de BL, la date et le créneau, le livreur ou le transporteur, le n° de suivi, les colis, le poids, le montant à encaisser, les articles avec leurs lots et numéros de série (**sans prix**), et les cases de signature livreur / client.

### 3.6 Organiser une tournée
1. **Livraisons → Tournées**.
2. Choisissez la **date** et le **livreur** : ses expéditions du jour s'affichent.
3. Mettez les arrêts dans l'ordre de passage avec les flèches haut / bas.
4. **Enregistrer l'ordre**.
5. **Feuille de route** : PDF en **FR**, **AR** ou **bilingue** (contenu en 4.6).

### 3.7 Livrer avec « Ma tournée » (livreur)
1. Connectez-vous : **Ma tournée** s'ouvre. Elle montre les arrêts du jour dans l'ordre de passage, plus les expéditions encore **En cours de livraison** des jours précédents.
2. Pour chaque arrêt : **Appeler** (lance l'appel téléphonique au contact), **Démarrer** au départ vers le client.
3. Chez le client, **Livrée** :
   - **Nom du réceptionnaire** ;
   - **Signature** dessinée à l'écran (**Effacer** pour recommencer) ou **Photo** ;
   - **Montant encaissé** (prérempli avec le montant à encaisser) ;
   - **Mode : Espèces / Chèque** ; pour un chèque, le **N° de chèque** est obligatoire. Si le droit de timbre est ajouté au montant payé par le client, le montant à encaisser le comprend : il ne concerne que les espèces, donc pour un chèque saisissez le montant du chèque (sans le droit).
4. Si la livraison est impossible : **Échec** avec le motif.
5. **Imprimer ma feuille de route** pour avoir la version papier.

Le livreur ne peut pas marquer une expédition **Prête**, la remettre en stock, ni agir sur les expéditions d'un autre livreur.

### 3.8 Après un échec : reprogrammer ou remettre en stock
Sur une expédition en **Échec** :
- **Reprogrammer** : elle revient en **Prête** ; modifiez la date prévue si besoin (**Modifier**) puis relancez la livraison ;
- **Retour en stock** : la marchandise revient en stock et l'expédition passe en **Retournée** (règles en 4.5). Si une facture brouillon contient encore ces BL, supprimez-la d'abord.

### 3.9 Facturer les frais de livraison
- **Cas habituel** : facturez les BL de l'expédition comme d'habitude (**Ventes → Facturer**). La ligne « Frais de livraison — EXP-… » est ajoutée automatiquement à la facture brouillon.
- **BL déjà facturés** : sur l'expédition, bouton **Facturer les frais** → une facture brouillon séparée est créée avec la seule ligne de frais. Elle s'émet ensuite comme toute facture.

### 3.10 Faire une remise des fonds
1. **Livraisons → Remises des fonds**. Le panneau **Fonds à remettre** liste, par livreur ou transporteur, les expéditions livrées dont l'argent encaissé n'a pas encore été remis.
2. Sur la ligne du livreur ou du transporteur, **Créer la remise** : un brouillon reprend toutes ses expéditions concernées.
3. En-tête : **Date**, **Caisse** (une session de caisse ouverte, ou **Aucune (trésorerie)**), **Référence du virement** (pour un transporteur qui vire l'argent), **Notes**.
4. Pour chaque ligne, vérifiez **Attendu**, **Frais transporteur** et saisissez dans **Remis** ce qui a réellement été rendu. L'**Écart** se calcule. S'il n'est pas nul, remplissez le **Motif de l'écart**.
5. **Enregistrer** pour garder le brouillon, puis **Valider la remise** quand l'argent est bien reçu.
6. **Annuler la remise** (brouillon seulement) libère les expéditions : elles reviennent dans **Fonds à remettre**.

À la validation, les encaissements des clients sont créés automatiquement (voir 4.4).

## 4. Règles métier et calculs

### 4.1 Montant à encaisser proposé
Montant proposé = 
- le **reste dû** des factures émises qui contiennent les BL de l'expédition ;
- \+ les quantités livrées **pas encore facturées**, au prix TTC de la commande : quantité × prix TTC de la ligne de commande ÷ quantité commandée ;
- \+ les **frais de livraison TTC** s'ils sont facturables et pas encore sur une facture émise ;
- arrondi à 2 décimales ;
- \+ le **droit de timbre** sur ce total, si le droit de timbre est activé et ajouté au montant payé par le client (**Paramètres → Comptabilité et conformité**) : le livreur ou le transporteur encaisse en espèces, comme à la caisse.

Le montant reste modifiable.

Une facture qui couvre aussi d'autres BL compte **en entier** (son reste dû complet).

**Exemple 1 (rien n'est facturé).** BL pour Cabinet Dr Benali : 2 boîtes à 50,00 MAD HT, TVA 20 %.
2 × 50,00 = 100,00 HT → TVA 20,00 → **120,00 MAD** proposés.
Avec des frais facturés de 35,00 MAD HT (article « Frais de livraison » à 20 %) : 35,00 × 1,20 = 42,00 → **162,00 MAD**.

**Exemple 2 (facture déjà émise et en partie payée).** Facture de 1 200,00 MAD TTC pour Clinique Atlas, déjà réglée de 400,00 MAD. Reste dû 800,00 MAD → **800,00 MAD** proposés.

**Exemple 3 (droit de timbre ajouté, à valider par le comptable).** Facture de 4 531,20 MAD TTC pour Clinique Atlas, droit de timbre activé à 0,25 % : 4 531,20 × 0,25 % = 11,33 → **4 542,53 MAD** proposés.

### 4.2 Frais de livraison
- **Facturer les frais au client** coché : à la facturation des BL de l'expédition, une ligne « Frais de livraison — EXP-… » est ajoutée (quantité 1, prix = frais HT, TVA de l'article « Frais de livraison »).
- BL déjà facturés : **Facturer les frais** crée une facture brouillon séparée avec cette ligne. Une fois les frais facturés, une deuxième facturation est refusée.
- Non coché : les frais restent un **coût** de l'entreprise, ils ne sont jamais facturés.
- Le traitement comptable des frais (coût de transport, TVA récupérable sur la facture du transporteur) est **À valider par le comptable**.

### 4.3 Commission de contre-remboursement d'un transporteur
Commission = maximum(**Minimum** ; **Montant fixe** + **%** × montant encaissé). Rien d'encaissé → commission 0.

Frais transporteur d'une expédition = frais de livraison de l'expédition + commission.

**Exemple : Atlas Express** (frais par défaut 35,00 MAD HT ; commission 1,5 %, fixe 0,00, minimum 10,00 MAD) :

| Encaissé | 1,5 % | Commission retenue | Frais transporteur (35,00 + commission) |
|---|---|---|---|
| 1 200,00 | 18,00 | 18,00 | 53,00 |
| 480,00 | 7,20 | 10,00 (minimum) | 45,00 |
| 300,00 | 4,50 | 10,00 (minimum) | 45,00 |

Le traitement comptable de la commission est **À valider par le comptable**.

### 4.4 Remise des fonds : calculs et effets
Par ligne :
- **Attendu** = montant encaissé déclaré à la livraison ;
- **Frais transporteur** = frais de livraison + commission (transporteur) ; **0** pour un livreur interne ;
- **Remis** (proposé) = Attendu − Frais transporteur ;
- **Écart** = Remis + Frais transporteur − Attendu. Négatif = argent manquant. **Motif de l'écart** obligatoire si l'écart n'est pas 0.

À **Valider la remise** :
1. Un **encaissement client** est créé par expédition, pour **Remis + Frais transporteur** : c'est ce que le client a réellement payé (le transporteur a gardé ses frais).
2. Mode du paiement : **Espèces** ou **Chèque** comme déclaré par le livreur ; **Contre-remboursement** pour un transporteur.
   **Droit de timbre** (si activé, à valider par le comptable) : l'argent encaissé en espèces par un livreur, ou en contre-remboursement par un transporteur, supporte le droit de timbre comme un encaissement à la caisse ; pas de droit sur un chèque. S'il est ajouté au montant payé par le client, l'argent reçu comprend le droit : seule la part hors droit est imputée sur la facture, le droit est enregistré à part sur l'encaissement et figure dans **Comptabilité → Droit de timbre**. S'il est à la charge de la société, tout l'argent reçu est imputé et le droit est une charge.
3. Le paiement est imputé sur les factures émises ouvertes de l'expédition, la plus ancienne d'abord. Le reste (ou tout, si les BL ne sont pas encore facturés) devient une **avance** du client, à imputer plus tard avec **Imputer** sur le paiement (**Caisse et paiements → Paiements**).
4. Les paiements en espèces entrent dans la session de caisse choisie (mouvement **Encaissement**). Sans caisse choisie, la règle habituelle s'applique : la session ouverte de l'utilisateur qui valide, sinon la trésorerie seule.
5. Un écart négatif reste **dû sur la facture du client** jusqu'à son règlement.
6. Le total des frais transporteur est tracé sur la remise ; leur enregistrement comptable est **À valider par le comptable**.

**Exemple (livreur interne).** Livreur Démo rend 2 expéditions : 120,00 MAD en espèces (Cabinet Dr Benali) et 162,00 MAD par chèque (Clinique Atlas). Frais 0 → Remis 120,00 et 162,00, écart 0. Caisse choisie : `CAISSE-1`. Résultat : un encaissement de 120,00 MAD en espèces (espèces attendues de la session + 120,00) et un encaissement de 162,00 MAD par chèque (n'entre pas dans les espèces attendues).

**Exemple (droit de timbre ajouté).** Livreur Démo rapporte 4 542,53 MAD en espèces pour la facture de 4 531,20 MAD de Clinique Atlas (exemple 3 du 4.1). Attendu 4 542,53, Remis 4 542,53, écart 0. À la validation : encaissement de 4 531,20 MAD imputé sur la facture (soldée), droit de timbre 11,33 enregistré sur l'encaissement ; les espèces attendues de la session augmentent de 4 542,53.

Exemple complet avec un transporteur, une commission et un écart : [../faq/livraisons.md](../faq/livraisons.md).

### 4.5 Retour en stock
Possible seulement depuis **Échec**.
- La marchandise revient en stock **avec les mêmes lots, numéros de série et emplacements** (mouvement **Retour client** qui mentionne l'expédition).
- Partie **non facturée** : la ligne de commande est rouverte (la quantité livrée diminue) et le stock est de nouveau réservé pour une nouvelle livraison, sauf si la commande est soldée.
- Les BL passent en **Retournée** : ils ne peuvent plus être facturés.
- Partie **déjà facturée** : un **avoir en brouillon** est créé par facture, pour les quantités facturées, **sans remise en stock** (la marchandise est déjà revenue). Il est émis par le comptable ou l'administrateur comme tout avoir.
- Refusé si une facture **brouillon** contient encore des lignes de ces BL : supprimez-la d'abord.
- Les frais de livraison ne sont pas crédités automatiquement : faites un avoir à la main si le client ne doit pas les payer.

**Exemple.** Expédition EXP-2026-00012 pour Clinique Atlas en **Échec**, BL-2026-00031 de 10 boîtes de gants, non facturé, commande non soldée. **Retour en stock** → les 10 boîtes rentrent dans le même lot et le même emplacement, la commande repasse avec 10 boîtes à livrer et réservées, le BL est **Retournée**.

### 4.6 Feuille de route
Pour une date et un livreur : arrêts dans l'ordre avec **N°**, numéros d'expédition et de BL, client et contact, adresse et créneau, téléphone, colis, montant à encaisser, colonne vide **Nom et signature du client**. Totaux : nombre d'arrêts, de colis et montant à encaisser. Cases en bas : signature du livreur et **Retour à l'entrepôt : fonds et colis remis (visa)**.

Exemple : 3 arrêts, 2 + 1 + 4 colis, à encaisser 120,00 + 0,00 + 162,00 → totaux : 3 arrêts, 7 colis, 282,00 MAD.

### 4.7 Autres règles
- Une expédition ne contient que des BL **validés** d'un **même client**.
- Un BL ne peut être que dans **une seule** expédition active (ni annulée, ni retournée).
- La preuve de livraison (nom + signature ou photo) est obligatoire pour une expédition en mode **Livreur interne**. Le montant encaissé par un livreur est en **Espèces** ou **Chèque** uniquement.
- Une expédition partie ou livrée n'est plus modifiable.

## 5. Statuts et transitions

| De | Vers | Bouton |
|---|---|---|
| À préparer | Prête | **Marquer prête** |
| À préparer | Annulée | **Annuler l'expédition** |
| Prête | En cours | **Démarrer la livraison** (livreur ou transporteur obligatoire) |
| Prête | À préparer | **Remettre à préparer** |
| Prête | Annulée | **Annuler l'expédition** |
| En cours | Livrée | **Confirmer la livraison** (ou **Livrée** dans Ma tournée) |
| En cours | Échec | **Signaler un échec** (ou **Échec** dans Ma tournée), motif obligatoire |
| Échec | Prête | **Reprogrammer** |
| Échec | Retournée | **Retour en stock** |

**Livrée**, **Retournée** et **Annulée** sont définitifs. **Modifier** est possible en **À préparer**, **Prête** et **Échec**. **Actualiser le suivi** (transporteur) rafraîchit les informations de suivi.

**Bon de livraison** : un BL validé passe en **Retournée** après un **Retour en stock** de son expédition.

**Remise des fonds** : **Brouillon** → **Validée** (**Valider la remise**, définitif) ou → **Annulée** (**Annuler la remise**, les expéditions sont libérées).

## 6. Permissions

| Droit (Paramètres → Utilisateurs et rôles) | Permet | Rôles de démonstration |
|---|---|---|
| Voir les livraisons | Consulter expéditions, tournées, remises, transporteurs | Commercial, Magasinier, Caissier, Comptable, Administrateur |
| Gérer les expéditions et transporteurs | Créer, modifier, faire avancer, annuler les expéditions ; tournées ; transporteurs et paramètres de livraison | Commercial, Magasinier, Administrateur |
| Livrer (ma tournée) | **Ma tournée** : démarrer, livrer, signaler un échec sur ses propres expéditions | Livreur |
| Gérer les remises des fonds | Créer, enregistrer, annuler les remises des fonds | Caissier, Comptable, Administrateur |

Droits supplémentaires :
- **Valider la remise** demande aussi **Encaisser** (paiements).
- **Retour en stock** demande aussi **Livrer (bons de livraison)** (ventes).
- **Facturer les frais** demande aussi **Facturer** (ventes).

Compte de démonstration : **livreur@demo.ma** (« Livreur Démo »). Voir [../roles/livreur.md](../roles/livreur.md).

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Un échec de livraison doit avoir un motif. | **Signaler un échec** sans motif | Saisissez le motif (ex. « Client absent »). |
| Choisissez un livreur avant le départ. | **Démarrer la livraison** en mode Livreur interne sans livreur | **Modifier** l'expédition, choisissez le livreur. |
| Choisissez un transporteur avant le départ. | Mode Transporteur sans transporteur | **Modifier**, choisissez le transporteur. |
| Cette expédition n'est plus modifiable. | Expédition déjà **En cours de livraison**, **Livrée**, **Retournée** ou **Annulée** | Pour une expédition en cours, attendez la livraison ou l'échec ; après un échec, **Modifier** redevient possible. |
| Le bon de livraison n'est pas validé. | BL encore en brouillon choisi pour l'expédition | Validez le BL dans **Ventes → Bons de livraison**. |
| Ce bon de livraison est déjà dans l'expédition EXP-… | Le BL est dans une autre expédition active | Ouvrez cette expédition ; annulez-la si elle était en double. |
| Tous les bons de livraison doivent être du même client. | BL de clients différents | Une expédition par client. |
| Le nom du réceptionnaire et une signature ou une photo sont obligatoires. | Livraison par livreur interne sans preuve | Saisissez le nom et faites signer, ou prenez une photo. |
| Encaissement en espèces ou par chèque uniquement. | Autre mode choisi pour un montant encaissé par le livreur | Choisissez **Espèces** ou **Chèque** (avec le N° de chèque). |
| Supprimez d'abord la facture brouillon FA-… | **Retour en stock** alors qu'une facture brouillon contient ces BL | Supprimez le brouillon (**Ventes → Factures**), puis recommencez. |
| Les frais de livraison sont déjà facturés. | **Facturer les frais** une deuxième fois | Ouvrez la facture existante. |
| Choisissez l'article « Frais de livraison » dans les paramètres de livraison. | Article non paramétré | **Livraisons → Transporteurs → Paramètres de livraison** (voir 3.2). |
| Aucun fonds à remettre. | **Créer la remise** alors qu'aucune expédition livrée n'a d'argent non remis | Vérifiez que les livraisons sont confirmées avec un montant encaissé. |
| Chaque écart doit avoir un motif. | Écart ≠ 0 sans **Motif de l'écart** | Saisissez le motif (ex. « Manque 5,00 MAD, à réclamer »). |
| Cette session de caisse est fermée. | Caisse choisie clôturée entre-temps | Choisissez une session ouverte ou **Aucune (trésorerie)**. |
| Action non autorisée. | Droit manquant (ex. livreur qui veut **Marquer prête**) | Demandez à un magasinier ou à l'administrateur. |

## 8. Liens avec les autres modules

- [ventes.md](ventes.md) : les expéditions partent des bons de livraison validés (bouton **Expédier**) ; la ligne de frais s'ajoute à la facture ; statut **Retournée** du BL ; avoirs brouillons créés par **Retour en stock**.
- [tresorerie-paiements.md](tresorerie-paiements.md) : encaissements créés par **Valider la remise**, mode **Contre-remboursement**, avances à imputer, mouvements de caisse **Encaissement**.
- [stock.md](stock.md) : mouvement **Retour client** lors d'un retour en stock, mêmes lots et emplacements ; réservations reprises.
- [tiers.md](tiers.md) : adresse de livraison et contacts du client repris dans l'expédition.
- [catalogue.md](catalogue.md) : l'article « Frais de livraison » et sa TVA.
- [tableau-de-bord.md](tableau-de-bord.md) : tuiles **Expéditions du jour** (dont livrées), **En retard**, **En échec**, **Fonds à remettre** (montant, nombre).
- [parametres.md](parametres.md) : rôles et droits, numérotation EXP et RDF.
- Rôles : [livreur](../roles/livreur.md), [magasinier](../roles/magasinier.md), [caissier](../roles/caissier.md), [comptable](../roles/comptable.md).
- FAQ détaillée : [Livraisons](../faq/livraisons.md).

## 9. FAQ

**Peut-on regrouper plusieurs BL dans une expédition ?**
Oui, s'ils sont validés et du même client. Un BL ne peut pas être dans deux expéditions actives.

**Le montant à encaisser proposé ne correspond pas à ce que le client doit payer.**
Il additionne le reste dû des factures, le non-facturé au prix TTC de la commande et les frais facturables. Corrigez-le à la main si le client paie autrement (ex. virement à 30 jours → 0).

**Le montant à encaisser est un peu plus élevé que la facture.**
Le droit de timbre est activé et ajouté au montant payé par le client : le livreur encaisse la facture + le droit (ex. 4 531,20 + 11,33 = 4 542,53). À la remise des fonds, la facture est soldée et le droit est enregistré à part. Si le client paie par chèque, il n'y a pas de droit : le livreur saisit le montant du chèque.

**Le livreur a oublié de faire signer le client.**
Une photo du colis remis, avec le nom du réceptionnaire, suffit comme preuve.

**Le client était absent : que faire ?**
**Échec** avec le motif, puis **Reprogrammer** pour une nouvelle date, ou **Retour en stock** si la vente est abandonnée.

**Le transporteur a viré moins que prévu.**
Saisissez le montant réel dans **Remis** et un **Motif de l'écart**. La différence reste due sur la facture du client. Voir [../faq/livraisons.md](../faq/livraisons.md).

**Pourquoi l'encaissement créé est-il plus grand que l'argent reçu du transporteur ?**
Parce que le client a payé la totalité au transporteur ; le transporteur a gardé ses frais. L'encaissement = Remis + Frais transporteur.

**Les BL n'étaient pas encore facturés au moment de la remise : où va l'argent ?**
En **avance** du client. Après l'émission de la facture, ouvrez le paiement et **Imputer**.

**Les frais de livraison sont-ils remboursés au client après un retour en stock ?**
Non, pas automatiquement. Faites un avoir sur la ligne de frais si nécessaire.

**Le suivi du transporteur se met-il à jour tout seul ?**
Pas encore : l'intégration est **Manuelle**. Mettez le statut à jour à la main.
