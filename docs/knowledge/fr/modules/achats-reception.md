---
module: achats-reception
titre: Achats et réception — commandes fournisseur, réception par scan, factures et retours fournisseur
rôles: [acheteur, magasinier, administrateur, comptable]
mots-clés: [achat, écart de prix d'achat, revalorisation, prorata, avoir fournisseur, AVF, remise fournisseur, avoir de retour, avoirs imputés, imputer un avoir, commande fournisseur, bon de commande, réception, scan, GS1, DataMatrix, lot, DLC, péremption, numéro de série, réception partielle, reliquat, excédent, manquant, endommagé, non conforme, CUMP, coût moyen, facture fournisseur, retour fournisseur, règlement fournisseur, étiquettes, envoyer par e-mail, e-mail au fournisseur, bon de commande par e-mail]
langue: fr
mis_à_jour: 2026-12-03
---

# Achats et réception

## 1. À quoi il sert

Le module **Achats** couvre tout le circuit d'approvisionnement auprès de vos fournisseurs (par exemple Dentalis Maroc) :

1. passer une **commande fournisseur** ;
2. **réceptionner** la marchandise au scan, en totalité ou en plusieurs fois, avec lots, dates de péremption (DLC) et numéros de série ;
3. **valider** la réception : le stock entre dans l'entrepôt et le **coût moyen (CUMP)** de chaque produit est recalculé ;
4. enregistrer la **facture fournisseur** à partir de la réception, puis la **régler** ;
5. renvoyer au fournisseur ce qui ne convient pas (**retour fournisseur**) ;
6. enregistrer les **avoirs fournisseur** (retour ou remise) et suivre les **écarts de prix d'achat** entre le coût de réception et le prix facturé.

Menu : **Achats** → **Commandes fournisseur**, **Réceptions**, **Factures fournisseur**, **Retours fournisseur**, **Avoirs fournisseur**, **Écarts de prix d'achat**.

## 2. Concepts clés

- **Commande fournisseur** : ce que vous demandez au fournisseur (produits, quantités, prix d'achat HT, remise %, TVA). Elle porte l'entrepôt de destination et une date de **Livraison prévue**.
- **Réception** : le document qui enregistre ce qui est réellement arrivé. Elle part d'une commande (cas normal) ou, exceptionnellement, se fait **sans commande**.
- **Attendu / Reçu / Refusé** : sur chaque ligne de réception, *Attendu* = ce qui reste dû sur la commande, *Reçu* = ce que vous avez scanné ou saisi, *Refusé* = la partie reçue mais non acceptée (abîmée, non conforme). La quantité **acceptée** (Reçu − Refusé) est la seule qui entre en stock.
- **Reliquat** : ce qui reste à recevoir sur une commande après une réception partielle.
- **Écart** : Aucun, Manquant, Excédent, Endommagé, Non conforme. Seul **Excédent** est calculé automatiquement à la validation, quand on reçoit plus que ce que la ligne de commande attendait encore. **Manquant**, **Endommagé** et **Non conforme** sont déclarés par vous ; Endommagé et Non conforme demandent un **Motif** (et une photo si besoin). Une livraison incomplète n'est pas un écart : le reste devient le reliquat de la commande.
- **Code GS1** (GS1-128 ou DataMatrix) : code-barres des emballages médicaux qui contient, en plus du code produit (GTIN), le **lot**, la **DLC** et parfois le **numéro de série**. Le logiciel les lit et remplit la ligne tout seul.
- **Emplacement de rangement** : où la marchandise est posée (par défaut le quai de réception de l'entrepôt, par exemple « Quai de réception » au Dépôt Casablanca).
- **CUMP** (coût unitaire moyen pondéré) : valeur moyenne d'achat d'un produit, recalculée à chaque réception validée, tous entrepôts confondus. Il sert à valoriser le stock et à calculer la marge.
- **Facture fournisseur** : la dette envers le fournisseur. Elle a son numéro interne et la **Réf. fournisseur** (le numéro inscrit sur la facture papier du fournisseur).
- **Retour fournisseur** : sortie de stock de marchandise déjà réceptionnée, renvoyée au fournisseur.
- **Écart de prix d'achat** : quand la facture fournisseur porte un prix HT différent du coût de la réception, la différence est répartie : la part qui concerne les unités **encore en stock** corrige le CUMP (revalorisation du stock), la part qui concerne les unités **déjà vendues** est enregistrée comme écart de prix.
- **Avoir fournisseur** (numéro AVF-…) : document du fournisseur qui diminue ce que vous lui devez. Deux types : **Retour** (marchandise renvoyée, créé depuis un retour fournisseur) et **Remise** (geste commercial sur une facture, sans mouvement de stock).
- **Avoirs imputés** : part des avoirs fournisseur déduite d'une facture fournisseur. Le **Reste dû** d'une facture = Total TTC − payé − avoirs imputés.

## 3. Procédures pas à pas

### 3.1 Créer et confirmer une commande fournisseur

1. **Achats** → **Commandes fournisseur** → **Nouvelle commande**.
2. Choisissez le **Fournisseur** (ex. Dentalis Maroc), l'**Entrepôt** de livraison, la **Date** et, si connue, la **Livraison prévue**. Ajoutez des **Notes** si utile.
3. Ajoutez les produits : scannez-les dans le champ « Scannez un produit pour l'ajouter… » ou choisissez-les dans « Ou choisir un produit… ».
4. Pour chaque ligne, vérifiez **Qté**, **P.U. HT** (proposé = prix d'achat de la fiche produit), **Remise %**. La **TVA** vient de la fiche produit ; le **Total HT** se calcule seul.
5. Cliquez sur **Enregistrer** : la commande reste en **Brouillon** et reste modifiable.
6. Cliquez sur **Confirmer** puis validez « Confirmer la commande ? ». La commande passe en **Confirmée** et n'est plus modifiable.

> Une commande sans ligne ne peut pas être confirmée.

### 3.2 Réceptionner une commande au scan

1. Ouvrez la commande (**Achats** → **Commandes fournisseur** → cliquez sur la ligne, ex. BC-2026-00005).
2. Cliquez sur **Réceptionner**. Une réception en **Brouillon** s'ouvre, avec une ligne par produit encore attendu. Si une réception en brouillon existe déjà pour cette commande, c'est elle qui s'ouvre (pas de doublon, même en cas de double clic).
3. Si besoin, choisissez l'**Emplacement de rangement** (s'applique aux articles scannés ensuite).
4. Scannez chaque article dans le champ « Scannez les articles reçus… » (douchette ou bouton **Caméra**). Chaque scan ajoute **1** à la quantité **Reçu**.
   - Avec un code GS1, le **Lot**, la **DLC** et le **N° de série** sont remplis automatiquement.
   - Un nouveau lot du même produit crée une ligne séparée, rattachée à la même ligne de commande. Son **Attendu** est ce qui reste à recevoir sur la ligne de commande une fois les autres lots comptés (ex. 100 gants commandés, 30 reçus sur le lot A : le lot B attend 70).
   - La barre **Progression (reçu / attendu)** avance ; la ligne devient verte quand elle est complète, orange si vous dépassez la quantité commandée.
5. Vous pouvez aussi taper directement la quantité dans la case **Reçu** (utile pour un carton de 50 identiques).
6. Complétez ce qui manque : **Lot** et **DLC** (obligatoires si le produit est suivi par lot ou par péremption — marqués *), **N° de série** (« Ajouter un n° de série… » puis Entrée, un par unité).
7. Cliquez sur **Valider** puis confirmez « Valider la réception ? ».
8. La fenêtre « Imprimer les étiquettes ? » propose une étiquette par article reçu, avec lot et DLC : **Imprimer** ou **Plus tard** (bouton **Étiquettes** disponible ensuite sur la réception).

### 3.3 Déclarer un produit endommagé ou non conforme

Sur la ligne concernée, dans la réception en brouillon :

1. Choisissez l'**Écart** : **Endommagé** ou **Non conforme**.
2. Le champ **Motif** apparaît, marqué * et encadré en rouge tant qu'il est vide : saisissez-le (obligatoire pour ces deux écarts ; sans motif, la validation de la réception est refusée).
3. Indiquez la quantité **Refusé** (elle ne peut pas dépasser la quantité reçue).
4. Ajoutez une **Photo** si vous voulez garder une preuve (bouton **Voir la photo** ensuite).

Les quantités refusées n'entrent pas en stock et restent dues sur la commande.

### 3.4 Réception partielle et reliquat

1. Validez la réception avec seulement ce qui est arrivé : la commande passe en **Partiellement reçue**. Les lignes incomplètes ne sont pas marquées **Manquant** : ce qui manque reste simplement à recevoir. Choisissez vous-même l'écart **Manquant** sur une ligne seulement si vous voulez signaler un vrai manque au fournisseur.
2. À la livraison suivante, rouvrez la commande et cliquez de nouveau sur **Réceptionner** : la nouvelle réception n'attend que le reliquat.
3. Si le fournisseur ne livrera jamais le reste, cliquez sur **Clôturer** sur la commande (« Clôturer la commande ? Le reliquat ne sera plus attendu. »).

> Une réception commencée et non validée reste en **Brouillon** : reprenez-la depuis **Achats** → **Réceptions** plutôt que de recliquer sur **Réceptionner**, ce qui créerait une deuxième réception.

### 3.5 Réception sans commande (exceptionnelle)

1. **Achats** → **Réceptions** → **Réception sans commande**.
2. Choisissez le **Fournisseur**, l'**Entrepôt** et saisissez le **N° BL fournisseur**.
3. Cliquez sur **Créer**, puis scannez et validez comme en 3.2.

Toutes les lignes apparaissent en écart **Excédent** (rien n'était commandé). Cette action est réservée à un droit spécifique et tracée dans le journal d'activité.

### 3.6 Annuler une réception

Dans une réception en **Brouillon** : **Annuler** → « Annuler cette réception ? ». Rien n'entre en stock. Une réception **Validé** ne peut plus être annulée : utilisez un retour fournisseur.

### 3.7 Créer la facture fournisseur depuis la réception

1. Ouvrez la réception validée → **Facture fournisseur**.
2. Si le même fournisseur a d'autres réceptions validées pas encore facturées, la fenêtre « Facture fournisseur sur plusieurs réceptions » les liste. La réception ouverte est déjà cochée : cochez celles que couvre la facture papier (ex. R1 et R2 pour une facture qui regroupe deux livraisons), puis cliquez **Créer la facture**. Sinon, la facture est créée directement pour cette seule réception.
3. Une facture en **Brouillon** est créée avec les quantités acceptées des réceptions choisies (moins ce qui a déjà été retourné ou facturé), une ligne par ligne de réception, au prix de la réception. L'**Échéance** est calculée selon les conditions de paiement du fournisseur.
4. Saisissez la **Réf. fournisseur** (numéro de la facture papier) et ajustez si besoin les prix pour coller exactement à la facture reçue. Les écarts de prix et le CUMP sont calculés ligne par ligne, exactement comme pour une seule réception.
5. **Enregistrer**, puis **Valider** → « Valider la facture fournisseur ? ».

On peut aussi saisir une facture à la main : **Achats** → **Factures fournisseur** → **Nouvelle facture**.

### 3.8 Régler une facture fournisseur

1. Ouvrez la facture (statut **Validé** ou **Partiellement payée**) → **Régler**.
2. L'écran **Caisse et paiements** → **Paiements** s'ouvre en **Nouveau décaissement**, prérempli avec le fournisseur et la facture.
3. Choisissez le **Mode** (Espèces, Chèque, Virement…), le **Montant**, puis enregistrez.

La facture passe en **Partiellement payée** ou **Payée** ; **Payé** et **Reste dû** s'affichent sur la facture. Détails : [tresorerie-paiements.md](tresorerie-paiements.md).

### 3.9 Faire un retour fournisseur

1. Ouvrez la réception validée → **Retour fournisseur**.
2. Indiquez la quantité à retourner sur chaque ligne et le **Motif**, puis **Créer**. Pour un produit suivi par numéro de série, cliquez sur les numéros à retourner (ceux encore en stock à l'emplacement de la réception) : la quantité suit le nombre de numéros choisis.
3. Le retour s'ouvre en **Brouillon** (**Achats** → **Retours fournisseur**). Cliquez sur **Valider** → « Valider le retour et sortir le stock ? ».

Le stock sort de l'emplacement et du lot d'origine de la réception.

### 3.10 Consulter les écarts de prix d'achat

1. **Achats** → **Écarts de prix d'achat**.
2. Filtrez par période (**Du** / **Au**) ou utilisez la recherche (produit, document).
3. Colonnes : **Date**, **Produit**, **Document**, **Réception**, **Qté**, **Qté en stock**, **Écart unitaire HT**, **CUMP avant → après**, **Revalorisation du stock**, **Écart de prix**.

Depuis une facture fournisseur validée, la ligne « Écart de prix : … » ouvre directement cette liste filtrée sur la facture.

### 3.11 Créer un avoir fournisseur de retour

1. **Achats** → **Retours fournisseur** → ouvrez le retour → **Créer l'avoir**.
2. L'avoir s'ouvre en **Brouillon**, type **Retour**. Les lignes sont celles du retour (mêmes lots et numéros de série) : « Les lignes sont celles du retour (lots et numéros de série) : seul le prix crédité peut changer. »
3. Saisissez la **Réf. avoir fournisseur** (numéro inscrit sur l'avoir papier), la **Date**, le **Motif** (obligatoire) et, si besoin, des **Notes**. Ajustez le prix crédité si le fournisseur ne rembourse pas le prix de réception.
4. **Enregistrer**, puis **Valider**. Si le retour était encore en brouillon, il est validé en même temps (le stock sort).

Un retour n'a qu'un seul avoir (sauf si l'avoir précédent a été annulé).

### 3.12 Créer un avoir fournisseur de remise

1. **Achats** → **Factures fournisseur** → ouvrez une facture **validée** → **Avoir (remise)**.
2. L'avoir est prérempli avec les lignes de la facture, au prix 0 : « Indiquez, par ligne, la remise HT par unité accordée par le fournisseur. »
3. Saisissez la remise HT par unité sur les lignes concernées (laissez 0 ailleurs), le **Motif**, la **Réf. avoir fournisseur** et la **Date**.
4. **Enregistrer**, puis **Valider**.

On peut aussi partir de **Achats** → **Avoirs fournisseur** → **Nouvel avoir (remise)**.

### 3.13 Imputer un avoir fournisseur

À la validation, l'avoir est automatiquement imputé sur la facture fournisseur d'origine, dans la limite de son reste dû. Le surplus reste disponible :

1. **Achats** → **Avoirs fournisseur** → ouvrez l'avoir → **Imputer**.
2. Les factures ouvertes du fournisseur sont proposées, les plus anciennes d'abord, avec un montant prérempli que vous pouvez modifier.
3. Confirmez : le reste dû de ces factures diminue (ligne « Avoirs imputés » sur la facture).

Pour imprimer l'avoir : **Imprimer** (PDF en français ou en arabe).

### 3.14 Imprimer une commande fournisseur ou un bon de réception

Sur la commande fournisseur ou la réception, cliquez **Imprimer** (PDF dans un nouvel onglet). La flèche à côté propose **Français**, **Arabe** ou **Bilingue (FR / AR)**. La commande est imprimée avec prix et le bloc **Fournisseur** ; le bon de réception est imprimé sans prix : quantités **Commandé** / **Reçu** / **Refusé**, **Écart** (Manquant, Excédent, Endommagé, Non conforme), lots, DLC, numéros de série et cadres de signature (livreur, réceptionnaire).

### 3.15 Envoyer une commande fournisseur par e-mail

1. Ouvrez la commande dans **Achats → Commandes fournisseur**.
2. Cliquez **Envoyer par e-mail** (grisé tant que l'envoi est désactivé dans **Paramètres → E-mail**).
3. Choisissez la **Langue**, vérifiez **À** (e-mail du fournisseur, ou cliquez l'un de ses contacts), l'**Objet** (« Bon de commande BC-… ») et le **Message** qui demande de confirmer la date de livraison, puis **Envoyer**.
4. Le bon de commande est joint en PDF ; le bloc **E-mails envoyés** de la commande garde l'historique (date, destinataires, statut, auteur).

Le statut de la commande ne change pas : confirmez-la avec **Confirmer** comme d'habitude. Voir [emails-relances.md](emails-relances.md).

## 4. Règles métier et calculs

### 4.1 Montants d'une ligne

- Total HT = Qté × P.U. HT × (1 − Remise % / 100), arrondi au centime.
- TVA = Total HT × taux, arrondie au centime. Total TTC = Total HT + TVA.
- Les totaux du document sont la somme des lignes arrondies.

### 4.2 Coût d'entrée en stock

Le coût unitaire d'une ligne de réception = **prix net de la commande** = P.U. HT × (1 − Remise %). Pour un produit reçu sans être commandé, c'est le prix d'achat de la fiche produit.

### 4.3 CUMP

À la validation, pour chaque produit accepté :

> Nouveau CUMP = (stock total avant × CUMP actuel + quantité acceptée × coût unitaire) / (stock total avant + quantité acceptée)

- Le stock total est celui de **tous les entrepôts**.
- Si le stock était nul (ou négatif), le nouveau CUMP = coût de la réception.
- Le CUMP est conservé avec 4 décimales.
- Les retours fournisseur ne modifient **pas** le CUMP. Une facture fournisseur ne le modifie que si son prix diffère du coût de la réception (voir 4.7).
- Plusieurs lignes du même produit dans une réception (plusieurs lots) sont cumulées l'une après l'autre : stock 10 à 100,00 MAD, lot A 10 à 120,00 MAD, lot B 20 à 90,00 MAD → (1 000 + 1 200 + 1 800) / 40 = **100,00 MAD**.

### 4.4 Exemple chiffré

Commande BC-2026-00012 à Dentalis Maroc : 50 boîtes d'anesthésique à 120,00 MAD HT, remise 10 %, TVA 20 %.

- Total HT = 50 × 120,00 × 0,90 = **5 400,00 MAD** ; TVA = **1 080,00 MAD** ; Total TTC = **6 480,00 MAD**.
- Coût unitaire de réception = 120,00 × 0,90 = **108,00 MAD**.
- Avant réception : 30 boîtes en stock, CUMP 115,00 MAD.
- On reçoit 50 boîtes, dont 2 écrasées (Refusé = 2, écart Endommagé) → acceptées = 48.
- Nouveau CUMP = (30 × 115,00 + 48 × 108,00) / (30 + 48) = (3 450,00 + 5 184,00) / 78 = 8 634,00 / 78 = **110,6923 MAD**.
- La commande passe en **Partiellement reçue** (48 / 50) : 2 boîtes restent dues. Si le fournisseur ne les renvoie pas, **Clôturer** la commande.
- La facture créée depuis la réception porte 48 boîtes à 108,00 MAD : Total HT **5 184,00 MAD**, TVA **1 036,80 MAD**, TTC **6 220,80 MAD**.

### 4.5 Règles de traçabilité

- Produit suivi par lot : lot obligatoire. Produit suivi par péremption : DLC obligatoire.
- Produit suivi par péremption **sans** numéro de lot sur la boîte : le lot est créé automatiquement avec la DLC comme nom (ex. DLC 31/12/2027 → lot « 20271231 »).
- Un lot déjà connu doit garder la même DLC.
- Produit suivi par numéro de série : autant de numéros que d'unités acceptées ; un numéro déjà en stock est refusé.
- Dans un code GS1, le jour « 00 » de la DLC signifie le dernier jour du mois (ex. 270600 → 30/06/2027).

### 4.6 Quantités sur la commande

- Seules les quantités **acceptées** comptent comme reçues sur la commande. Les refusées restent dues.
- Les écarts se jugent **par ligne de commande** : on additionne toutes les lignes de réception (tous les lots) de cette ligne de commande.
- Exemple : 100 gants commandés. Réception R1 : lot A 30 + lot B 32 = 62 → aucun écart, reliquat 38, commande **Partiellement reçue**. Réception R2 : 40 reçus pour 38 attendus → écart **Excédent** sur R2 ; la commande compte 102 reçus.
- Recevoir plus que commandé est accepté (alerte orange « quantité supérieure à la commande ») : tout ce qui est accepté entre en stock.
- Un produit non commandé scanné est ajouté avec l'alerte « … n'était pas commandé (excédent) » ; il entre en stock mais ne compte pas sur la commande.

### 4.7 Écart de prix à la validation d'une facture fournisseur

Quand une ligne de facture a un P.U. HT différent du coût de la réception, l'**écart unitaire** = prix facturé − coût de réception. On suppose que les unités vendues en premier sont les plus anciennes.

- **Unités encore en stock** = la plus petite des valeurs : quantité facturée ; quantité reçue sur la ligne de réception (moins ce qui a été retourné) ; stock du lot (produit suivi par lot) ou du produit ; stock total du produit.
- **Nouveau CUMP** = (stock total × CUMP actuel + unités encore en stock × écart unitaire) / stock total — jamais négatif, arrondi à 4 décimales.
- **Revalorisation du stock** = (nouveau CUMP − ancien CUMP) × stock total, arrondie au centime.
- **Écart de prix** = quantité facturée × écart unitaire − revalorisation du stock.
- Ligne de facture sans réception : rien n'est revalorisé, tout va en écart de prix.

**Exemple 1 — stock issu de cette seule réception.** Réception de 100 unités à 10,00 MAD HT ; stock nul avant, donc CUMP = 10,00 MAD. 60 unités sont vendues. La facture arrive à 11,00 MAD HT pour 100 unités → écart unitaire +1,00 MAD.

- Stock total 40, unités encore en stock 40.
- Nouveau CUMP = (40 × 10,00 + 40 × 1,00) / 40 = **11,00 MAD**.
- Revalorisation = (11,00 − 10,00) × 40 = **40,00 MAD**.
- Écart de prix = 100 × 1,00 − 40,00 = **60,00 MAD** (les 60 unités déjà vendues).

**Exemple 2 — stock mélangé.** Même réception, mais le stock total est de 50 : 40 unités de cette réception + 10 unités plus anciennes achetées à 9,00 MAD. CUMP avant = (40 × 10,00 + 10 × 9,00) / 50 = **9,80 MAD**. Facture +1,00 MAD sur 100 unités :

- Nouveau CUMP = (50 × 9,80 + 40 × 1,00) / 50 = 530,00 / 50 = **10,60 MAD**.
- Revalorisation = 0,80 × 50 = **40,00 MAD**.
- Écart de prix = 100 × 1,00 − 40,00 = **60,00 MAD**.

### 4.8 Avoirs fournisseur

- **Avoir de retour** : il reprend les lignes du retour ; seul le prix crédité peut changer. Si ce prix diffère du coût de la réception, la différence va en écart de prix d'achat. La marchandise est déjà sortie : le CUMP ne bouge pas.
- **Avoir de remise** : aucun mouvement de stock. À la validation, la même règle qu'en 4.7 s'applique avec un écart unitaire **négatif** (= − remise par unité) : la part encore en stock baisse le CUMP, le reste va en écart de prix.
- Exemple : 100 unités reçues à 10,00 MAD, 60 vendues, remise de 0,50 MAD par unité sur 100 unités. Nouveau CUMP = (40 × 10,00 − 40 × 0,50) / 40 = **9,50 MAD** ; revalorisation = **−20,00 MAD** ; écart de prix = −50,00 − (−20,00) = **−30,00 MAD** (écart favorable sur les unités déjà vendues).
- **Imputation** : à la validation, l'avoir est imputé sur la facture d'origine dans la limite de son reste dû ; le surplus reste disponible pour les autres factures du fournisseur (**Imputer**).
- Reste dû d'une facture fournisseur = Total TTC − payé − avoirs imputés.
- Les avoirs fournisseur apparaissent dans le relevé du fournisseur (ligne « Avoir fournisseur ») et diminuent ce que vous lui devez.

## 5. Statuts et transitions

### Commande fournisseur

| Statut | Comment on y arrive | Suite possible |
|---|---|---|
| Brouillon | Création | Confirmée, Annulé |
| Confirmée | **Confirmer** | Partiellement reçue, Reçue (par réception), Clôturée, Annulé |
| Partiellement reçue | Réception validée incomplète | Reçue, Clôturée |
| Reçue | Toutes les lignes reçues | Clôturée |
| Clôturée | **Clôturer** : le reliquat n'est plus attendu | — |
| Annulé | **Annuler** (seulement si rien n'a été reçu) | — |

**Réceptionner** est possible en Confirmée ou Partiellement reçue. Seul un Brouillon est modifiable.

### Réception

Brouillon → **Validé** (stock, CUMP et commande mis à jour) ou → **Annulé** (rien n'entre en stock). Une réception validée est définitive.

### Facture fournisseur

Brouillon → **Validé** → **Partiellement payée** → **Payée** (automatique selon les règlements imputés). Seul un Brouillon est modifiable.

### Retour fournisseur

Brouillon → **Validé** (le stock sort). La validation peut aussi se faire en validant l'avoir de retour créé depuis ce retour.

### Avoir fournisseur

Brouillon → **Validé** (imputation sur la facture d'origine, écart de prix et CUMP mis à jour) ou Brouillon → **Annulé**. Le type (Retour ou Remise) ne peut plus changer une fois l'avoir créé.

## 6. Permissions

| Droit (Paramètres → Utilisateurs et rôles) | Permet | Rôles de démonstration |
|---|---|---|
| Voir les achats | Consulter commandes, réceptions, factures, retours, avoirs fournisseur, écarts de prix d'achat | Acheteur, Magasinier, Responsable stock, Comptable, Administrateur |
| Gérer les commandes fournisseur | Créer, confirmer, clôturer, annuler une commande | Acheteur, Administrateur |
| Réceptionner la marchandise | Démarrer une réception, scanner, corriger les lignes, annuler un brouillon | Acheteur, Magasinier, Responsable stock, Administrateur |
| Valider une réception | Bouton **Valider** de la réception | Acheteur, Magasinier, Responsable stock, Administrateur |
| Réceptionner sans commande | Bouton **Réception sans commande** | Administrateur uniquement |
| Gérer les factures fournisseur | Créer, modifier, valider une facture fournisseur ; créer, valider et imputer un avoir fournisseur | Acheteur, Comptable, Administrateur |
| Gérer les retours fournisseur | Créer et valider un retour ; nécessaire en plus pour créer un avoir depuis un retour encore en brouillon | Acheteur, Administrateur |
| Décaisser | Bouton **Régler** et règlement fournisseur | Acheteur, Administrateur |
| Envoyer des documents par e-mail | **Envoyer par e-mail** sur une commande fournisseur | Acheteur, Comptable, Administrateur |

Organisation typique : le magasinier scanne la marchandise et valide la réception ; l'acheteur contrôle les écarts, la facture et les avoirs. Voir [../roles/acheteur.md](../roles/acheteur.md), [../roles/magasinier.md](../roles/magasinier.md), [../roles/administrateur.md](../roles/administrateur.md).

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Ajoutez au moins une ligne. | Commande ou facture sans ligne | Ajoutez un produit avant de confirmer ou valider. |
| Document verrouillé : il n'est plus modifiable. | Commande confirmée, réception ou facture déjà validée | Une commande confirmée ne se modifie plus ; utilisez **Clôturer** puis une nouvelle commande. |
| Seule une commande confirmée peut être réceptionnée. | Commande en Brouillon, Reçue, Clôturée ou Annulé | Confirmez d'abord la commande. |
| Commande déjà en partie reçue : clôturez-la plutôt que de l'annuler. | Annulation après une réception | Utilisez **Clôturer**. |
| Code inconnu : … | Code-barres non rattaché à un produit | Vérifiez le code ou ajoutez-le sur la fiche produit ([catalogue.md](catalogue.md)). |
| Action non autorisée. (au scan d'un produit) | Votre rôle n'a pas la permission « Voir le catalogue » : le produit existe peut-être | Demandez à l'administrateur d'ajouter « Voir le catalogue » à votre rôle. |
| … ligne(s) sans lot, DLC ou n° de série obligatoires. | Lignes en rouge sans traçabilité | Saisissez le lot, la DLC ou les numéros de série manquants. |
| Rien n'a encore été reçu. | Validation d'une réception vide | Scannez ou saisissez au moins une quantité. |
| Numéro de lot obligatoire pour ce produit. / Date de péremption obligatoire. | Traçabilité manquante à la validation | Complétez la ligne. |
| Ce lot existe déjà avec une autre date de péremption. | Même lot déjà en stock avec une autre DLC | Vérifiez l'étiquette ; corrigez le lot ou la DLC. |
| Un numéro de série par unité est requis. | Nombre de numéros ≠ quantité acceptée | Ajoutez ou retirez des numéros. |
| Numéro de série déjà en stock. | Numéro déjà présent dans le stock | Vérifiez l'appareil (doublon ou erreur de saisie). |
| Indiquez le motif des lignes endommagées ou non conformes. | Écart Endommagé / Non conforme sans **Motif** à la validation | Renseignez le motif (champ encadré en rouge). |
| Vérifiez les champs en rouge. | Refusé > Reçu | Le refusé ne peut pas dépasser le reçu. |
| Fournisseur et entrepôt obligatoires. | Réception sans commande incomplète | Choisissez fournisseur et entrepôt. |
| Action non autorisée. | Droit manquant (ex. réception sans commande) | Demandez le droit à l'administrateur. |
| Rien à facturer. | Réception déjà entièrement facturée ou retournée | Ouvrez la facture existante dans **Factures fournisseur**. |
| La réception doit être validée. | Retour sur une réception en brouillon | Validez d'abord la réception. |
| Impossible de retourner plus que la quantité reçue. | Quantité retournée > acceptée − déjà retournée | Réduisez la quantité. |
| Ce retour a déjà un avoir. | **Créer l'avoir** sur un retour qui a déjà un avoir non annulé | Ouvrez l'avoir existant dans **Achats** → **Avoirs fournisseur**. |
| Ce retour est annulé. | Avoir demandé sur un retour annulé | Créez un nouveau retour si la marchandise repart. |
| Les lignes d'un avoir de retour sont celles du retour : seul le prix peut changer. | Ajout, suppression ou changement de quantité sur un avoir de retour | Ne modifiez que le prix crédité ; pour une autre quantité, corrigez le retour. |
| Un avoir de type retour se crée depuis un retour fournisseur. | Tentative de créer un avoir **Retour** depuis la liste des avoirs | Passez par **Achats** → **Retours fournisseur** → **Créer l'avoir**. |
| Le motif est obligatoire. | Avoir enregistré sans **Motif** | Saisissez le motif. |
| Le type d'un avoir ne peut plus changer. | Changement Retour ↔ Remise sur un avoir existant | Annulez l'avoir et créez-en un nouveau du bon type. |

## 8. Liens avec les autres modules

- [catalogue.md](catalogue.md) : codes-barres, prix d'achat proposé, TVA, suivi par lot / péremption / série, impression des étiquettes.
- [tiers.md](tiers.md) : fiche fournisseur, conditions de paiement (échéance des factures), solde.
- [stock.md](stock.md) : entrée en stock, emplacements, lots, CUMP et valorisation, mouvements, rappel de lot.
- [tresorerie-paiements.md](tresorerie-paiements.md) : règlement fournisseur, imputation sur les factures, avances, avoirs fournisseur dans le relevé et le solde du fournisseur.
- [ventes.md](ventes.md) : la marge des ventes est calculée sur le CUMP issu des réceptions ; les lots reçus sont servis en FEFO.
- [tableau-de-bord.md](tableau-de-bord.md) : indicateurs d'achat et de stock.
- [parametres.md](parametres.md) : rôles et droits, entrepôts, TVA.
- [emails-relances.md](emails-relances.md) : envoi de la commande au fournisseur par e-mail.

## 9. FAQ

**Le magasinier peut-il valider une réception ?**
Oui. Le rôle Magasinier (comme le Responsable stock) a le droit « Valider une réception ». Si un utilisateur ne voit pas le bouton **Valider**, son rôle n'a pas ce droit : demandez-le à l'administrateur.

**Je scanne un EAN-13 simple, sans GS1 : que se passe-t-il ?**
La quantité augmente, mais le lot et la DLC ne sont pas remplis. Saisissez-les à la main sur la ligne avant de valider.

**Peut-on modifier le prix d'achat sur la réception ?**
Non. Le coût de la réception est le prix net de la commande. Un prix différent sur la facture du fournisseur se saisit sur la facture fournisseur : à sa validation, le CUMP est corrigé pour les unités encore en stock et le reste va en écart de prix (voir 4.7 et [../faq/achats.md](../faq/achats.md)).

**Le fournisseur a un avoir plus élevé que ce que je lui dois : peut-il me rembourser ?**
Le remboursement par le fournisseur d'un surplus d'avoir n'est pas encore géré. Gardez le crédit disponible : il sera imputé sur ses prochaines factures avec **Imputer**.

**Où voir ce qui reste disponible sur un avoir fournisseur ?**
Ouvrez l'avoir (**Achats** → **Avoirs fournisseur**) : le montant imputé et le disponible y figurent ; **Imputer** répartit le disponible sur les factures ouvertes du fournisseur.

**Où trouver les réceptions d'une commande ?**
**Achats** → **Réceptions** : la colonne **Commande** indique la commande d'origine ; la recherche fonctionne aussi sur le N° BL fournisseur.

**Peut-on regrouper plusieurs réceptions sur une seule facture ?**
À l'écran, une facture se crée depuis une seule réception. Si le fournisseur regroupe plusieurs livraisons sur une facture, créez une facture par réception (avec la même **Réf. fournisseur**) : chaque réception reste ainsi marquée comme facturée. N'ajoutez pas à la main les lignes d'une autre réception, sinon celle-ci apparaîtra toujours comme « à facturer ».

Questions plus complexes avec calculs : [../faq/achats.md](../faq/achats.md).
