---
module: achats-reception
titre: FAQ Achats — questions complexes avec exemples chiffrés
rôles: [acheteur, magasinier, administrateur, comptable]
mots-clés: [réception partielle, reliquat, excédent, GS1, lot, DLC, prix fournisseur, écart de prix, remise, CUMP, valorisation, retour fournisseur, facture fournisseur, écart de prix d'achat, revalorisation, prorata, avoir fournisseur, avoir de retour, avoir de remise, AVF, avoirs imputés, affecter]
langue: fr
mis_à_jour: 2026-12-03
---

# FAQ Achats et réception

Les montants sont fictifs. Le fonctionnement détaillé est dans [../modules/achats-reception.md](../modules/achats-reception.md).

## 1. J'ai reçu une partie de la commande : comment suivre le reste ?

**Situation.** Commande BC-2026-00020 à Dentalis Maroc : 100 boîtes de gants nitrile à 45,00 MAD HT.

1. **Première livraison : 60 boîtes.** Sur la commande, **Réceptionner**, scannez les 60 boîtes, **Valider**.
   - La commande passe en **Partiellement reçue** ; la colonne **Reçu** affiche 60 %.
   - Stock : +60 boîtes.
2. **Deuxième livraison : 35 boîtes.** Rouvrez la commande et cliquez de nouveau sur **Réceptionner**.
   - La nouvelle réception n'attend que le reliquat : **Attendu** = 100 − 60 = **40**.
   - Vous scannez 35 boîtes et validez. La ligne est marquée **Manquant** (35 / 40) et la commande reste **Partiellement reçue** (95 / 100).
3. **Le fournisseur annonce que les 5 dernières boîtes ne viendront pas.** Sur la commande, cliquez sur **Clôturer**.
   - La commande passe en **Clôturée** : les 5 boîtes ne sont plus attendues.

**À facturer :** 95 boîtes × 45,00 = **4 275,00 MAD HT**. Avec une TVA à 20 % : 855,00 MAD, soit **5 130,00 MAD TTC**. Créez une facture fournisseur depuis chacune des deux réceptions (60 puis 35 boîtes).

> Attention : ne recliquez pas sur **Réceptionner** si une réception est déjà en **Brouillon** pour cette commande. Reprenez-la depuis **Achats** → **Réceptions**, sinon deux réceptions attendront les mêmes 40 boîtes.

## 2. Le fournisseur a livré plus que commandé : que se passe-t-il ?

**Situation.** Commande de 20 flacons de désinfectant à 60,00 MAD HT. Le carton en contient 24.

- En scannant le 21ᵉ flacon, une alerte orange s'affiche : « … quantité supérieure à la commande ». Le scan est quand même enregistré.
- **Si vous gardez les 24 flacons** : validez. Les 24 entrent en stock au coût de 60,00 MAD, la ligne est marquée **Excédent**, la commande passe en **Reçue**. La facture créée depuis la réception portera 24 flacons : 24 × 60,00 = **1 440,00 MAD HT**.
- **Si vous refusez les 4 flacons en trop** : sur la ligne, choisissez l'écart **Non conforme**, saisissez le **Motif** (« Livré en excès, non commandé »), puis **Refusé** = 4. Seuls 20 flacons entrent en stock ; la facture portera 20 × 60,00 = **1 200,00 MAD HT**. Rendez physiquement les 4 flacons au livreur.
- **Si vous découvrez l'excédent après validation** : faites un **Retour fournisseur** de 4 flacons depuis la réception, *avant* de créer la facture. La facture ne portera alors que 20 flacons.

Cas voisin : un produit **jamais commandé** est scanné. Il est ajouté avec l'alerte « … n'était pas commandé (excédent) », au prix d'achat de sa fiche produit. Il entre en stock mais ne compte pas sur la commande. Supprimez la ligne (icône corbeille) si vous ne le gardez pas.

## 3. Le code GS1 de la boîte ne contient pas de numéro de lot : comment réceptionner ?

**Situation.** Vous recevez 12 boîtes de composite. Le DataMatrix contient le code produit et la DLC (31/12/2027), mais pas de lot.

- Chaque scan ajoute 1 à la quantité et remplit la **DLC** = 31/12/2027. Le champ **Lot** reste vide.
- **Si le produit est suivi par lot** (Lot marqué *) : la ligne passe en rouge et **Valider** affiche « 1 ligne(s) sans lot, DLC ou n° de série obligatoires. » Lisez le lot imprimé en clair sur la boîte (ex. « CMP2741 ») et saisissez-le dans **Lot**, puis validez.
- **Si le produit est suivi uniquement par péremption** (pas de lot sur la boîte) : vous n'avez rien à saisir. À la validation, le lot est créé automatiquement avec la DLC comme nom : **« 20271231 »**. Les ventes serviront ensuite ce lot en FEFO.
- Si les 12 boîtes portent **deux lots différents** (ex. 8 du lot CMP2741 et 4 du lot CMP2788), corrigez la première ligne à 8, puis scannez/saisissez les 4 autres : chaque lot a sa propre ligne.

Bon à savoir : dans une DLC GS1, le jour « 00 » signifie fin de mois. « 270600 » est lu comme **30/06/2027**.

## 4. La facture du fournisseur n'a pas le même prix que la commande : que faire ?

**Situation.** Commande confirmée : 10 détartreurs à 250,00 MAD HT. Facture reçue de Dentalis Maroc : 262,50 MAD HT (hausse de tarif). TVA 20 %.

1. **La réception** est valorisée au prix de la commande : 10 × 250,00 = **2 500,00 MAD**. C'est ce coût qui entre d'abord dans le CUMP. Le prix n'est pas modifiable sur l'écran de réception.
2. **La facture fournisseur** : depuis la réception, cliquez sur **Facture fournisseur**. Le brouillon propose 250,00 MAD. Remplacez le **P.U. HT** par **262,50**, saisissez la **Réf. fournisseur**, **Enregistrer** puis **Valider**.
   - Total HT = 10 × 262,50 = **2 625,00 MAD** ; TVA = **525,00 MAD** ; TTC = **3 150,00 MAD**.
   - C'est ce montant que vous devez au fournisseur et que vous réglerez.
3. **Conséquence** : l'écart de 125,00 MAD HT (2 625,00 − 2 500,00) est traité à la validation de la facture. Si les 10 détartreurs sont encore en stock (et qu'il n'y en avait pas d'autres), le CUMP passe de 250,00 à **262,50 MAD** : revalorisation du stock **125,00 MAD**, écart de prix **0,00**. Si certains étaient déjà vendus, leur part va en **écart de prix d'achat** (voir question 8). Détail dans **Achats** → **Écarts de prix d'achat**.

Pour éviter l'écart : si le nouveau tarif est connu avant la confirmation, corrigez le prix sur la commande en **Brouillon**. Une commande **Confirmée** ne se modifie plus ; si rien n'est encore reçu, vous pouvez l'**Annuler** et en refaire une au bon prix. Pensez aussi à mettre à jour le prix d'achat de la fiche produit ([../modules/catalogue.md](../modules/catalogue.md)).

## 5. Comment est valorisée une réception avec remise ?

**Situation.** Commande de 40 seringues de carpules à 80,00 MAD HT avec **Remise 15 %**, TVA 7 %. En stock avant la réception (tous entrepôts) : 10 unités à un CUMP de 72,00 MAD.

1. **Montants de la commande**
   - Total HT = 40 × 80,00 × (1 − 0,15) = **2 720,00 MAD**
   - TVA 7 % = **190,40 MAD** ; Total TTC = **2 910,40 MAD**
2. **Coût unitaire de réception** = prix net = 80,00 × 0,85 = **68,00 MAD** (la remise est déduite).
3. **Nouveau CUMP** après validation de la réception des 40 unités :
   - (10 × 72,00 + 40 × 68,00) / (10 + 40) = (720,00 + 2 720,00) / 50 = 3 440,00 / 50 = **68,80 MAD**
4. **Valeur du stock** : 50 × 68,80 = **3 440,00 MAD**.
5. **Facture fournisseur** créée depuis la réception : 40 × 68,00 = **2 720,00 MAD HT**, TVA 190,40 MAD, **2 910,40 MAD TTC** — même montant que la commande, la remise étant déjà intégrée au prix unitaire.

Si le stock était à zéro avant la réception, le CUMP serait simplement **68,00 MAD**.

## 6. Des articles reçus ont été refusés : comment cela se répercute-t-il ?

**Situation.** Commande de 30 boîtes de compresses à 25,00 MAD HT. À l'ouverture, 3 boîtes sont mouillées.

- Sur la ligne : écart **Endommagé**, **Motif** « Carton mouillé », **Refusé** = 3, et une **Photo** comme preuve. Le champ **Motif** apparaît en rouge dès que l'écart est choisi (ou dès qu'une quantité est refusée) ; tant qu'il est vide, la réception ne peut pas être validée.
- À la validation : **27** boîtes entrent en stock (30 reçues − 3 refusées), au coût de 25,00 MAD.
- Sur la commande : 27 / 30 reçues → **Partiellement reçue**. Les 3 boîtes restent dues : le fournisseur peut les remplacer (nouvelle réception de 3) ou vous **Clôturez** la commande.
- Facture créée depuis la réception : 27 × 25,00 = **675,00 MAD HT** (et non 750,00).

## 7. J'ai retourné des articles après avoir validé la facture fournisseur : la facture change-t-elle ?

**Situation.** Réception de 30 unités à 40,00 MAD HT, facture validée pour 1 200,00 MAD HT. Vous retournez ensuite 5 unités défectueuses.

- Le **Retour fournisseur** validé sort les 5 unités du stock (même lot, même emplacement). Le CUMP ne change pas. Pour un appareil suivi par numéro de série, choisissez dans le retour les numéros renvoyés.
- La facture déjà **Validé** n'est **pas** modifiée : elle reste à 1 200,00 MAD HT. Enregistrez l'avoir du fournisseur : **Achats** → **Retours fournisseur** → ouvrez le retour → **Créer l'avoir**, saisissez la **Réf. avoir fournisseur** et le **Motif**, puis **Valider**.
- L'avoir (5 × 40,00 = **200,00 MAD HT**, soit 240,00 MAD TTC avec 20 % de TVA) est imputé automatiquement sur la facture d'origine : son **Reste dû** = 1 440,00 TTC − payé − 240,00 d'**Avoirs imputés**. Si la facture est déjà entièrement payée, l'avoir reste disponible pour les prochaines factures du fournisseur (**Imputer**).
- Si le fournisseur ne crédite que 35,00 MAD HT par unité au lieu de 40,00, saisissez 35,00 comme prix crédité : la différence (5 × 5,00 = 25,00 MAD HT) va en écart de prix d'achat ; le CUMP ne bouge pas, la marchandise étant déjà sortie.
- Si le retour est fait **avant** de créer la facture, celle-ci ne propose plus que 25 unités : 25 × 40,00 = **1 000,00 MAD HT**. C'est l'ordre conseillé : réception → contrôle → retour éventuel → facture.

## 8. Pourquoi le CUMP a-t-il changé à la validation d'une facture fournisseur ?

**Situation.** Réception de 100 unités de pâte prophylactique à 10,00 MAD HT chez Dentalis Maroc. Il n'y avait aucune unité en stock avant : CUMP = **10,00 MAD**. 60 unités sont vendues. La facture du fournisseur arrive à **11,00 MAD HT** pour les 100 unités.

Quand la facture est validée, la différence de prix (+1,00 MAD par unité) est partagée :

- la part des unités **encore en stock** corrige le CUMP (revalorisation du stock) ;
- la part des unités **déjà vendues** est enregistrée comme **écart de prix d'achat** (on considère que les unités vendues en premier sont les plus anciennes).

**Calcul.**
1. Unités encore en stock = la plus petite valeur entre la quantité facturée (100), la quantité reçue sur cette réception moins les retours (100), le stock du lot ou du produit (40) → **40**.
2. Nouveau CUMP = (stock total × ancien CUMP + unités encore en stock × écart unitaire) / stock total = (40 × 10,00 + 40 × 1,00) / 40 = **11,00 MAD**.
3. Revalorisation du stock = (11,00 − 10,00) × 40 = **40,00 MAD**.
4. Écart de prix = 100 × 1,00 − 40,00 = **60,00 MAD** : ce sont les 60 unités déjà vendues.

**Variante — stock mélangé.** Le stock total est de 50 : 40 unités de cette réception + 10 unités plus anciennes achetées à 9,00 MAD. CUMP avant = (40 × 10,00 + 10 × 9,00) / 50 = **9,80 MAD**.
- Nouveau CUMP = (50 × 9,80 + 40 × 1,00) / 50 = 530,00 / 50 = **10,60 MAD**.
- Revalorisation = 0,80 × 50 = **40,00 MAD** ; écart de prix = 100 − 40,00 = **60,00 MAD**.

**Où le voir ?** Sur la facture, la ligne « Écart de prix : … » ouvre **Achats** → **Écarts de prix d'achat** filtré sur la facture : **Qté**, **Qté en stock**, **Écart unitaire HT**, **CUMP avant → après**, **Revalorisation du stock**, **Écart de prix**.

Bon à savoir : une ligne de facture sans réception (par exemple des frais) ne revalorise rien : tout va en écart de prix.

## 9. Que devient une remise fournisseur ?

**Situation.** Après coup, Dentalis Maroc accorde une remise de **0,50 MAD HT par unité** sur les 100 unités de la question 8 (reçues à 10,00 MAD, 60 déjà vendues, 40 en stock, CUMP 10,00 MAD).

1. **Achats** → **Factures fournisseur** → ouvrez la facture validée → **Avoir (remise)**.
2. L'avoir est prérempli avec les lignes de la facture, au prix 0 : saisissez **0,50** sur la ligne, la **Réf. avoir fournisseur**, le **Motif** (« Remise de fin de trimestre »), puis **Enregistrer** et **Valider**.

**Effet.** La remise agit comme un écart de prix négatif (−0,50 MAD par unité) :
- Nouveau CUMP = (40 × 10,00 − 40 × 0,50) / 40 = **9,50 MAD**.
- Revalorisation du stock = (9,50 − 10,00) × 40 = **−20,00 MAD**.
- Écart de prix = 100 × (−0,50) − (−20,00) = **−30,00 MAD** : un écart favorable sur les 60 unités déjà vendues.
- Aucun mouvement de stock. L'avoir (50,00 MAD HT + TVA) est imputé sur la facture d'origine (**Avoirs imputés**), dans la limite de son reste dû ; le surplus reste disponible pour les factures suivantes du fournisseur (**Imputer**).
- L'avoir apparaît dans le relevé du fournisseur (ligne « Avoir fournisseur ») et diminue ce que vous lui devez.

**Et si le fournisseur me rembourse en argent ?** Ce cas n'est pas encore géré : gardez le crédit disponible et imputez-le sur ses prochaines factures.
