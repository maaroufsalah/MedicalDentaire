---
module: faq-stock-et-couts
titre: FAQ — Stock, réservations et coûts (CUMP)
rôles: [administrateur, magasinier, acheteur, commercial, comptable]
mots-clés: [CUMP, coût moyen, réception, valorisation, disponible, physique, réservé, réservation, avoir, retour client, retour fournisseur, FEFO, lot, DLC, péremption, inventaire, écart, rappel de lot, blocage, écart de prix d'achat, revalorisation, facture fournisseur, remise fournisseur, valider un ajustement, responsable stock]
langue: fr
mis_à_jour: 2026-12-03
---

# FAQ — Stock, réservations et coûts

Chaque réponse est autonome et s'appuie sur un exemple chiffré. Les règles complètes sont dans le module [Stock](../modules/stock.md).

## 1. Pourquoi mon CUMP a-t-il changé après une réception ?

Le CUMP (coût unitaire moyen pondéré) est recalculé **à chaque réception fournisseur validée**. Il peut aussi être corrigé à la validation d'une facture fournisseur à un autre prix ou d'un avoir de remise (voir question 8). À la réception, il mélange le stock déjà présent (à l'ancien CUMP) et les quantités reçues (au prix d'achat HT net de remise de la réception) :

nouveau CUMP = (stock × ancien CUMP + quantité reçue × prix reçu) ÷ (stock + quantité reçue)

**Exemple** — gants nitrile M chez Dentalis Maroc :
- Stock : 60 boîtes, CUMP 45,00 MAD → valeur 2 700,00 MAD.
- Réception de 90 boîtes à 50,00 MAD (hausse du fournisseur) → 4 500,00 MAD.
- Nouveau CUMP = (2 700,00 + 4 500,00) ÷ 150 = **48,00 MAD**.

Points à retenir :
- Le stock pris en compte est celui de **tous les entrepôts** : une réception à l'Agence Rabat change aussi le CUMP utilisé au Dépôt Casablanca.
- Si le stock était à zéro avant la réception, le CUMP devient simplement le prix de la réception (ex. 0 boîte puis 100 à 52,00 MAD → CUMP 52,00 MAD).
- Une vente, un transfert ou un ajustement ne change jamais le CUMP.
- Une réception avec deux lots du même article cumule les deux lignes : stock 10 à 100,00 MAD, lot A 10 à 120,00 MAD, lot B 20 à 90,00 MAD → (1 000 + 1 200 + 1 800) ÷ 40 = **100,00 MAD**.

## 2. Pourquoi le disponible est-il différent du physique ?

Le **physique** est ce qui est sur les étagères. Le **réservé** est la part déjà promise à des commandes client **confirmées** mais pas encore livrées. Le **disponible** = Physique − Réservé : c'est ce que vous pouvez encore vendre, transférer ou sortir.

**Exemple** — composite A2, Stock minimum 30 :
- Physique : 150 unités.
- Commande de la Clinique Atlas confirmée : 40 unités → réservées.
- Commande du Cabinet Dr Benali confirmée : 90 unités → réservées.
- Réservé = 130 ; Disponible = 150 − 130 = **20** → statut **Stock bas** (20 ≤ 30).

Conséquences :
- Une nouvelle commande de 50 unités pour la Pharmacie Al Amal ne sera réservée qu'à hauteur de 20 ; les 30 restantes restent non réservées en attendant une réception.
- Un ajustement de sortie ou un transfert de plus de 20 unités sera refusé avec « Stock insuffisant. », même si 150 unités sont physiquement là.
- Le réservé baisse quand la commande est livrée (le stock sort) ou annulée (la réservation est libérée).

## 3. Que devient le CUMP quand j'émets un avoir avec retour en stock ?

Quand vous cochez **Remettre les articles en stock (retour client)** puis cliquez **Émettre l'avoir**, les articles reviennent dans l'emplacement par défaut de l'entrepôt choisi. Ce retour est valorisé **au CUMP du moment** et **ne modifie pas le CUMP**.

**Exemple** :
- En octobre, 10 boîtes d'empreinte silicone sont vendues à la Clinique Atlas ; le CUMP était alors de 45,00 MAD.
- En novembre, une réception fait passer le CUMP à 48,00 MAD ; stock : 150 boîtes, valeur 7 200,00 MAD.
- La clinique retourne les 10 boîtes. Le mouvement **Retour client** entre 10 × 48,00 = 480,00 MAD.
- Stock : 160 boîtes, CUMP toujours **48,00 MAD**, valeur 160 × 48,00 = **7 680,00 MAD**.

À savoir :
- Le reste dû de la facture baisse du montant TTC de l'avoir ; si la facture était déjà soldée, l'excédent devient un avoir à rembourser au client (voir [Ventes](../modules/ventes.md)).
- Si le lot retourné est périmé ou bloqué, il revient bien en stock mais ne pourra être ni réservé ni livré : sortez-le par un ajustement ou transférez-le en quarantaine.
- À l'inverse, un **retour fournisseur** sort le stock au prix de la réception d'origine, sans changer le CUMP. Ex. 20 boîtes renvoyées à 50,00 MAD : stock 130, CUMP 48,00 MAD, valeur affichée 130 × 48,00 = 6 240,00 MAD.

## 4. Comment le FEFO choisit-il les lots ?

FEFO = *First Expired, First Out* : le lot qui périme le plus tôt sort en premier. Il s'applique à la **réservation** lors de la confirmation d'une commande client, et à la **proposition de lots** dans les bons de livraison et les transferts.

Règles de choix, dans l'entrepôt de la commande :
1. Les lots sont triés par DLC croissante ; les articles sans lot ni DLC passent en dernier.
2. Sont ignorés : les lots **périmés** (DLC dépassée ; le jour même de la DLC, le lot est encore vendable), les lots **Bloqués** et tout ce qui se trouve dans un emplacement de type **Quarantaine**.
3. Seul le **disponible** de chaque lot est pris (ce qui est déjà réservé pour une autre commande ne l'est pas deux fois).

**Exemple** (aujourd'hui 02/12/2026) — Cabinet Dr Benali commande 50 carpules d'anesthésique :
| Lot | DLC | Disponible | Situation | Réservé pour la commande |
|---|---|---|---|---|
| A-2611 | 30/11/2026 | 10 | périmé | 0 |
| A-2702 | 28/02/2027 | 15 | en quarantaine | 0 |
| A-2703 | 31/03/2027 | 30 | actif | **30** |
| A-2705 | 31/05/2027 | 40 | bloqué (rappel) | 0 |
| A-2709 | 30/09/2027 | 100 | actif | **20** |

Total réservé : 50. Au moment de la préparation, le magasinier peut prendre un autre lot que celui réservé (par exemple tout sur A-2709) : la réservation de la commande est libérée de toute façon, le stock n'est jamais retenu deux fois. En revanche, un lot périmé ou bloqué est toujours refusé à la livraison.

## 5. Comment un écart d'inventaire est-il valorisé ?

À la validation d'un inventaire, chaque écart (Compté − Théorique) devient un mouvement **Inventaire +** ou **Inventaire −**, valorisé **au CUMP de l'article à ce moment-là**. Le CUMP lui-même ne change pas.

**Exemple** — inventaire tournant au Dépôt Casablanca, CUMP des gants nitrile M = 48,00 MAD, des masques FFP2 = 3,25 MAD :
| Emplacement | Article | Théorique | Compté | Écart | Valeur |
|---|---|---|---|---|---|
| A-01 | Gants nitrile M | 120 | 117 | −3 | −144,00 MAD |
| A-02 | Gants nitrile M | 40 | 42 | +2 | +96,00 MAD |
| B-04 | Masques FFP2 | 1 000 | 960 | −40 | −130,00 MAD |

Effet net sur la valeur du stock : −144,00 + 96,00 − 130,00 = **−178,00 MAD**.

Attention à la portée :
- **Inventaire tournant** : seules les lignes comptées sont corrigées.
- **Inventaire total** : toute ligne non comptée est mise à zéro. Si l'emplacement C-02 (théorique 25 boîtes à 48,00 MAD) est oublié, la validation enregistre une perte de 1 200,00 MAD.
- Le théorique est recalculé à la validation (ouverture + mouvements passés pendant l'inventaire) : une livraison de 3 pendant le comptage, avec 7 comptés sur 10 au départ, ne crée aucun écart. Comptez un emplacement après ses mouvements, pas avant.

## 6. Un lot rappelé a déjà été livré à des clients : que faire ?

1. Menu **Stock › Rappel de lot**, saisissez ou scannez le numéro de lot.
2. Cliquez **Bloquer le lot** : plus aucune vente ni livraison de ce lot, et il n'est plus réservé pour de nouvelles commandes.
3. Lisez le bloc **Clients livrés** : chaque client, document et quantité (les retours apparaissent en négatif). Cliquez **CSV** pour exporter la liste et contacter les clients.
4. Pour le stock encore présent (bloc **Stock restant**), laissez-le bloqué (ou transférez-le vers un entrepôt de quarantaine) et préparez le retour fournisseur.
5. Pour chaque client qui rapporte la marchandise, émettez un avoir avec **Remettre les articles en stock (retour client)** : le lot revient en stock mais reste bloqué.

**Exemple** — lot de gel désinfectant GD-2408, 200 flacons reçus de Dentalis Maroc :
- Clients livrés : Clinique Atlas 80, Cabinet Dr Benali 30, Pharmacie Al Amal 50 → 160 flacons chez les clients.
- Stock restant : 40 flacons au Dépôt Casablanca.
- La Clinique Atlas rapporte ses 80 flacons (CUMP 22,50 MAD) : avoir avec retour en stock, mouvement **Retour client** de 80 × 22,50 = 1 800,00 MAD. Clients livrés affiche désormais −80 pour la clinique ; stock restant 120 flacons, tous bloqués.
- Les 120 flacons sont renvoyés au fournisseur par un retour fournisseur depuis la réception d'origine.

Le blocage, comme le déblocage, est enregistré dans le journal d'activité.

## 7. Pourquoi la validation d'un inventaire répond-elle « Stock insuffisant. » ?

Une perte d'inventaire est une sortie : elle ne peut pas dépasser le **disponible** de l'emplacement et du lot. Si le stock manquant est réservé pour une commande, la correction est refusée.

**Exemple** : emplacement A-01, lot L-2703, physique 120, réservé 118 pour une commande de la Clinique Atlas. Le comptage trouve 117 (écart −3), mais le disponible n'est que de 2 → « Stock insuffisant. ».

Solution : livrez ou annulez d'abord la commande concernée pour libérer la réservation, puis validez l'inventaire.

## 8. Pourquoi le CUMP a-t-il changé à la validation d'une facture fournisseur ?

Parce que le prix facturé diffère du coût de la réception. La différence est partagée : la part des unités **encore en stock** corrige le CUMP, la part des unités **déjà vendues** va en **écart de prix d'achat**.

**Exemple** : 100 unités reçues à 10,00 MAD HT (stock nul avant, CUMP 10,00 MAD), 60 vendues, facture à 11,00 MAD HT.
- Nouveau CUMP = (40 × 10,00 + 40 × 1,00) / 40 = **11,00 MAD**.
- Revalorisation du stock = (11,00 − 10,00) × 40 = **40,00 MAD**.
- Écart de prix = 100 × 1,00 − 40,00 = **60,00 MAD** (les 60 unités vendues).

Une remise fournisseur (avoir de remise de 0,50 MAD par unité sur ces 100 unités) fait l'inverse : CUMP **9,50 MAD**, revalorisation **−20,00 MAD**, écart **−30,00 MAD**.

Calculs complets, variante avec stock mélangé et procédure : [FAQ Achats, questions 8 et 9](achats.md). Le détail ligne par ligne est dans **Achats** → **Écarts de prix d'achat**.
