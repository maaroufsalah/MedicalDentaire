---
module: achats-reception
titre: FAQ Achats — questions complexes avec exemples chiffrés
rôles: [acheteur, magasinier, administrateur, comptable]
mots-clés: [réception partielle, reliquat, excédent, GS1, lot, DLC, prix fournisseur, écart de prix, remise, CUMP, valorisation, retour fournisseur, facture fournisseur]
langue: fr
mis_à_jour: 2026-12-02
---

# FAQ Achats et réception

Les montants sont fictifs. Le fonctionnement détaillé est dans [../modules/achats-reception.md](../modules/achats-reception.md).

## 1. J'ai reçu une partie de la commande : comment suivre le reste ?

**Situation.** Commande BC-2026-00020 à Dentalis Maroc : 100 boîtes de gants nitrile à 45,00 DH HT.

1. **Première livraison : 60 boîtes.** Sur la commande, **Réceptionner**, scannez les 60 boîtes, **Valider**.
   - La commande passe en **Partiellement reçue** ; la colonne **Reçu** affiche 60 %.
   - Stock : +60 boîtes.
2. **Deuxième livraison : 35 boîtes.** Rouvrez la commande et cliquez de nouveau sur **Réceptionner**.
   - La nouvelle réception n'attend que le reliquat : **Attendu** = 100 − 60 = **40**.
   - Vous scannez 35 boîtes et validez. La ligne est marquée **Manquant** (35 / 40) et la commande reste **Partiellement reçue** (95 / 100).
3. **Le fournisseur annonce que les 5 dernières boîtes ne viendront pas.** Sur la commande, cliquez sur **Clôturer**.
   - La commande passe en **Clôturée** : les 5 boîtes ne sont plus attendues.

**À facturer :** 95 boîtes × 45,00 = **4 275,00 DH HT**. Avec une TVA à 20 % : 855,00 DH, soit **5 130,00 DH TTC**. Créez une facture fournisseur depuis chacune des deux réceptions (60 puis 35 boîtes).

> Attention : ne recliquez pas sur **Réceptionner** si une réception est déjà en **Brouillon** pour cette commande. Reprenez-la depuis **Achats** → **Réceptions**, sinon deux réceptions attendront les mêmes 40 boîtes.

## 2. Le fournisseur a livré plus que commandé : que se passe-t-il ?

**Situation.** Commande de 20 flacons de désinfectant à 60,00 DH HT. Le carton en contient 24.

- En scannant le 21ᵉ flacon, une alerte orange s'affiche : « … quantité supérieure à la commande ». Le scan est quand même enregistré.
- **Si vous gardez les 24 flacons** : validez. Les 24 entrent en stock au coût de 60,00 DH, la ligne est marquée **Excédent**, la commande passe en **Reçue**. La facture créée depuis la réception portera 24 flacons : 24 × 60,00 = **1 440,00 DH HT**.
- **Si vous refusez les 4 flacons en trop** : sur la ligne, choisissez l'écart **Non conforme**, saisissez le **Motif** (« Livré en excès, non commandé »), puis **Refusé** = 4. Seuls 20 flacons entrent en stock ; la facture portera 20 × 60,00 = **1 200,00 DH HT**. Rendez physiquement les 4 flacons au livreur.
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

**Situation.** Commande confirmée : 10 détartreurs à 250,00 DH HT. Facture reçue de Dentalis Maroc : 262,50 DH HT (hausse de tarif). TVA 20 %.

1. **La réception** est valorisée au prix de la commande : 10 × 250,00 = **2 500,00 DH**. C'est ce coût qui entre dans le CUMP. Le prix n'est pas modifiable sur l'écran de réception.
2. **La facture fournisseur** : depuis la réception, cliquez sur **Facture fournisseur**. Le brouillon propose 250,00 DH. Remplacez le **P.U. HT** par **262,50**, saisissez la **Réf. fournisseur**, **Enregistrer** puis **Valider**.
   - Total HT = 10 × 262,50 = **2 625,00 DH** ; TVA = **525,00 DH** ; TTC = **3 150,00 DH**.
   - C'est ce montant que vous devez au fournisseur et que vous réglerez.
3. **Conséquence** : l'écart de 125,00 DH HT (2 625,00 − 2 500,00) apparaît sur la dette fournisseur mais **ne modifie pas le CUMP** ni la valeur du stock. Signalez-le au comptable.

Pour éviter l'écart : si le nouveau tarif est connu avant la confirmation, corrigez le prix sur la commande en **Brouillon**. Une commande **Confirmée** ne se modifie plus ; si rien n'est encore reçu, vous pouvez l'**Annuler** et en refaire une au bon prix. Pensez aussi à mettre à jour le prix d'achat de la fiche produit ([../modules/catalogue.md](../modules/catalogue.md)).

## 5. Comment est valorisée une réception avec remise ?

**Situation.** Commande de 40 seringues de carpules à 80,00 DH HT avec **Remise 15 %**, TVA 7 %. En stock avant la réception (tous entrepôts) : 10 unités à un CUMP de 72,00 DH.

1. **Montants de la commande**
   - Total HT = 40 × 80,00 × (1 − 0,15) = **2 720,00 DH**
   - TVA 7 % = **190,40 DH** ; Total TTC = **2 910,40 DH**
2. **Coût unitaire de réception** = prix net = 80,00 × 0,85 = **68,00 DH** (la remise est déduite).
3. **Nouveau CUMP** après validation de la réception des 40 unités :
   - (10 × 72,00 + 40 × 68,00) / (10 + 40) = (720,00 + 2 720,00) / 50 = 3 440,00 / 50 = **68,80 DH**
4. **Valeur du stock** : 50 × 68,80 = **3 440,00 DH**.
5. **Facture fournisseur** créée depuis la réception : 40 × 68,00 = **2 720,00 DH HT**, TVA 190,40 DH, **2 910,40 DH TTC** — même montant que la commande, la remise étant déjà intégrée au prix unitaire.

Si le stock était à zéro avant la réception, le CUMP serait simplement **68,00 DH**.

## 6. Des articles reçus ont été refusés : comment cela se répercute-t-il ?

**Situation.** Commande de 30 boîtes de compresses à 25,00 DH HT. À l'ouverture, 3 boîtes sont mouillées.

- Sur la ligne : écart **Endommagé**, **Motif** « Carton mouillé », **Refusé** = 3, et une **Photo** comme preuve. Le champ **Motif** apparaît en rouge dès que l'écart est choisi (ou dès qu'une quantité est refusée) ; tant qu'il est vide, la réception ne peut pas être validée.
- À la validation : **27** boîtes entrent en stock (30 reçues − 3 refusées), au coût de 25,00 DH.
- Sur la commande : 27 / 30 reçues → **Partiellement reçue**. Les 3 boîtes restent dues : le fournisseur peut les remplacer (nouvelle réception de 3) ou vous **Clôturez** la commande.
- Facture créée depuis la réception : 27 × 25,00 = **675,00 DH HT** (et non 750,00).

## 7. J'ai retourné des articles après avoir validé la facture fournisseur : la facture change-t-elle ?

**Situation.** Réception de 30 unités à 40,00 DH HT, facture validée pour 1 200,00 DH HT. Vous retournez ensuite 5 unités défectueuses.

- Le **Retour fournisseur** validé sort les 5 unités du stock (même lot, même emplacement). Le CUMP ne change pas. Pour un appareil suivi par numéro de série, choisissez dans le retour les numéros renvoyés.
- La facture déjà **Validé** n'est **pas** modifiée : elle reste à 1 200,00 DH HT. La différence (5 × 40,00 = **200,00 DH HT**) est à régler avec le fournisseur (avoir de sa part) ; tenez-en compte au moment du règlement.
- Si le retour est fait **avant** de créer la facture, celle-ci ne propose plus que 25 unités : 25 × 40,00 = **1 000,00 DH HT**. C'est l'ordre conseillé : réception → contrôle → retour éventuel → facture.
