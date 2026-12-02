---
module: ventes
titre: Ventes — devis, commandes client, bons de livraison, factures et avoirs
rôles: [commercial, magasinier, comptable, administrateur, caissier]
mots-clés: [vente, devis, commande client, bon de livraison, BL, livraison partielle, préparation, scan, FEFO, réservation, lot, numéro de série, facture, facture manuelle, numéro légal, échéance, en retard, avoir, retour client, remise en stock, liste de prix, palier de quantité, prix manuel, remise, TVA, HT, TTC, reste dû, encaisser]
langue: fr
mis_à_jour: 2026-12-02
---

# Ventes

## 1. À quoi il sert

Le module **Ventes** couvre tout le cycle de vente à vos clients (cliniques, cabinets, pharmacies, revendeurs) :

1. proposer un prix avec un **devis** ;
2. enregistrer la **commande client** et **réserver le stock** en la confirmant ;
3. **préparer et livrer** la marchandise au scan avec un **bon de livraison** (lots et numéros de série tracés) ;
4. **facturer** ce qui a été livré, puis **encaisser** ;
5. corriger une facture émise avec un **avoir** (avec ou sans retour en stock).

Menu : **Ventes** → **Devis**, **Commandes client**, **Bons de livraison**, **Factures**, **Avoirs**.

Les ventes au comptoir passent par **Caisse & paiements** → **Vente comptoir** (voir [caisse-comptoir.md](caisse-comptoir.md)) ; elles apparaissent aussi dans les commandes avec le canal **Comptoir**.

## 2. Concepts clés

- **Devis** (DV-…) : proposition de prix à un client, avec une date **Valable jusqu'au** (30 jours après la date du devis si vous la laissez vide). Il ne touche pas au stock.
- **Commande client** (CMD-…) : l'engagement du client. Elle porte l'**Entrepôt** qui va livrer. Tant qu'elle est en **Brouillon**, elle se modifie librement.
- **Réservation** : à la **confirmation** de la commande, le stock disponible est mis de côté pour ce client, lots à péremption la plus proche en premier (**FEFO**). Le stock réservé n'est plus disponible pour les autres commandes.
- **Bon de livraison** (BL-…) : ce qui sort physiquement de l'entrepôt. Chaque ligne indique l'**Emplacement**, le **Lot** (et sa DLC) et les numéros de série. Une commande peut être livrée en plusieurs bons (**livraison partielle**).
- **Préparation par scan** : le préparateur scanne chaque article ; la colonne **Préparé** et la barre de progression avancent.
- **Facture** : créée en **Brouillon** (numéro provisoire « PROV-… »), elle reçoit son **numéro légal** FA-… au moment où vous l'**émettez**. Une facture émise ne se modifie plus.
- **Échéance** : date limite de paiement, calculée avec les **Conditions de paiement** de la fiche client (ex. 60 jours fin de mois).
- **Reste dû** : Total TTC − **Payé** − **Avoirs**.
- **Avoir** (AV-…) : document qui annule tout ou partie d'une facture émise (quantités par ligne + **Motif**). Il peut remettre les articles en stock (retour client).
- **Liste de prix** et **paliers de quantité** : le prix proposé dépend du client et de la quantité (voir 4.1).
- **Canal** : **Direct** (saisie dans Ventes), **Comptoir** (vente comptoir), **WooCommerce** (boutique en ligne, à venir).

## 3. Procédures pas à pas

### 3.1 Créer un devis

1. **Ventes** → **Devis** → **Nouveau devis**.
2. Choisissez le **Client** en premier (ex. Clinique Atlas) : « Choisissez d'abord le client : les prix viennent de sa liste de prix. »
3. Vérifiez la **Date** et **Valable jusqu'au**. Ajoutez des **Notes** si utile.
4. Ajoutez les produits : scannez-les dans « Scannez un produit pour l'ajouter… » ou choisissez-les dans « Ou choisir un produit… ». Scanner deux fois le même produit ajoute 1 à la **Qté**.
5. Pour chaque ligne, vérifiez **Qté**, **P.U. HT** (prix du client, recalculé si la quantité change), **Remise %**. La **TVA** vient de la fiche produit.
6. Cliquez sur **Enregistrer**. Le devis est en **Brouillon**.

### 3.2 Suivre la réponse du client

Sur le devis :

- **Marquer envoyé** → « Marquer ce devis comme envoyé ? » : statut **Envoyé**. Le devis reste modifiable.
- **Accepter** → « Le client a accepté ce devis ? » : statut **Accepté** (plus modifiable).
- **Refuser** → « Le client a refusé ce devis ? » : statut **Refusé** (définitif).
- Un devis **Envoyé** dont la date **Valable jusqu'au** est dépassée s'affiche **Expiré** (liste, filtre et fiche). Il ne peut plus être accepté ni transformé. Pour le **prolonger** : changez la date **Valable jusqu'au**, puis **Enregistrer** ; il redevient **Envoyé**.

### 3.3 Transformer un devis en commande

1. Ouvrez le devis (Brouillon, Envoyé ou Accepté) → **Transformer en commande**.
2. Choisissez l'**Entrepôt** qui livrera, puis **Transformer en commande**.
3. Une commande **Brouillon** est créée avec les lignes et les prix du devis (les prix ne sont pas recalculés). Le devis passe en **Transformé** ; la commande affiche le **Devis d'origine**.

Un devis en Brouillon ou Envoyé est automatiquement considéré comme accepté au moment de la transformation. Un devis **Expiré** doit d'abord être prolongé (voir 3.2).

### 3.4 Créer et confirmer une commande client

1. **Ventes** → **Commandes client** → **Nouvelle commande** (ou via un devis, 3.3).
2. Choisissez le **Client**, l'**Entrepôt**, la **Date**, puis ajoutez les lignes comme pour un devis.
3. **Enregistrer** : la commande reste en **Brouillon**.
4. **Confirmer** → « Confirmer cette commande ? — Le stock disponible est réservé, lots à péremption la plus proche en premier. »
5. La commande passe en **Confirmée** et n'est plus modifiable.

> Si le stock est insuffisant, la commande est quand même confirmée : seule la quantité disponible est réservée. Le reste pourra être livré plus tard, quand le stock arrivera.

La liste des commandes se filtre par statut et par canal (**Tous les canaux**, **Direct**, **Comptoir**) ; la colonne de progression montre la part livrée.

### 3.5 Préparer et valider une livraison

1. Ouvrez la commande (**Confirmée** ou **Partiellement livrée**) → **Préparer la livraison**.
2. Un bon de livraison en **Brouillon** s'ouvre avec ce qui reste à livrer. Pour chaque ligne, le logiciel propose l'**Emplacement** et le **Lot** : d'abord le stock réservé pour cette commande, puis le reste du stock vendable, péremption la plus proche en premier.
3. Scannez chaque article préparé dans « Scannez chaque article préparé… ». Chaque scan ajoute 1 en **Préparé** ; la ligne devient verte quand elle est complète.
   - Si le code GS1 porte un lot différent de celui proposé, la ligne suit le lot réellement scanné.
   - Si le code porte un numéro de série, il est enregistré sur la ligne.
4. Ajustez si besoin la quantité **À livrer** (elle ne peut pas dépasser ce qui reste à livrer).
5. Cliquez sur **Valider** → « Valider la livraison ? — Le stock sort de l'entrepôt ; la livraison n'est plus modifiable. »
6. Le stock sort, le bon passe en **Validé** et la commande en **Partiellement livrée** ou **Livrée**.

Pour abandonner un bon en brouillon : **Annuler** → « Annuler ce bon de livraison ? ». Rien ne sort du stock.

> Une livraison commencée reste en **Brouillon** : reprenez-la depuis **Ventes** → **Bons de livraison** plutôt que de recliquer sur **Préparer la livraison**, ce qui créerait un deuxième bon.

### 3.6 Livrer seulement une partie

- **Préparation incomplète** : si vous avez commencé à scanner sans tout préparer, **Valider** affiche « Préparation incomplète — X préparé(s) sur Y. Seules les quantités préparées seront livrées ; le reste restera à livrer sur la commande. » Confirmez : seul le scanné sort du stock.
- Vous pouvez aussi baisser directement la quantité **À livrer** avant de valider.
- Le reliquat reste dû sur la commande (**Partiellement livrée**). Pour le livrer, recliquez sur **Préparer la livraison** depuis la commande : le nouveau bon ne propose que le reste.
- Si le reliquat ne sera jamais livré : **Solder la commande** → « Solder cette commande ? ». Les réservations du reste sont libérées, les bons de livraison brouillons de la commande sont annulés et la commande passe en **Clôturée**. Ce qui a été livré reste à facturer.

> Si aucun article n'a été scanné, **Valider** livre toutes les quantités proposées : le scan est un contrôle, pas une obligation.

### 3.7 Facturer une livraison

Deux chemins, au choix :

- depuis un bon **Validé** → **Facturer** : facture du seul bon ;
- depuis une commande **Partiellement livrée** ou **Livrée** → **Facturer** : facture de tous les bons validés de cette commande qui ne sont pas encore facturés.

Ensuite :

1. La **Facture brouillon** s'ouvre avec les quantités livrées non facturées, aux prix et remises de la commande. L'**Échéance** est proposée selon les conditions de paiement du client.
2. Vous pouvez ajuster prix, remises, notes, échéance, et ajouter des lignes manuelles (frais, etc.). Les quantités venant d'une livraison ne se modifient pas.
3. **Enregistrer**, puis **Émettre** → « Émettre cette facture ? — Le numéro légal est attribué et la facture devient définitive (correction par avoir uniquement). »
4. La facture reçoit son numéro FA-…, la date du jour, et passe en **Émise**.

### 3.8 Créer une facture manuelle

Pour facturer sans bon de livraison (prestation, frais, régularisation) :

1. **Ventes** → **Factures** → **Facture manuelle**.
2. Choisissez le **Client**, la **Date**, l'**Échéance** (laissez vide pour la calculer automatiquement), ajoutez les lignes.
3. **Enregistrer**, puis **Émettre**.

> Une facture manuelle ne fait **pas** sortir de stock. Pour vendre de la marchandise, passez par une commande et un bon de livraison.

Une facture en **Brouillon** peut être supprimée : **Supprimer** → « Supprimer cette facture brouillon ? ». Une facture émise ne se supprime jamais.

### 3.9 Encaisser une facture

1. Ouvrez la facture (**Émise** ou **Partiellement payée**) → **Encaisser**.
2. L'écran des paiements s'ouvre prérempli avec le client et la facture. Choisissez le mode (espèces, chèque, virement…) et le montant, puis enregistrez.
3. La facture affiche **Payé**, **Avoirs** et **Reste dû** ; son statut devient **Partiellement payée** ou **Payée**.

Détails : [tresorerie-paiements.md](tresorerie-paiements.md).

### 3.10 Suivre les factures en retard

**Ventes** → **Factures** → activez **En retard uniquement**. La liste ne montre alors que les factures **Émise** ou **Partiellement payée** dont l'**Échéance** est dépassée. La colonne **Réglé** montre la part déjà payée ou créditée et la colonne **Reste dû** ce qui reste à encaisser.

### 3.11 Faire un avoir

1. Ouvrez la facture (**Émise**, **Partiellement payée** ou **Payée**) → **Faire un avoir**.
2. La fenêtre « Avoir sur FA-… » liste chaque ligne avec la quantité **Créditable** (facturé − déjà crédité). Saisissez la **Qté** à créditer (bouton **Tous** pour tout reprendre).
3. Saisissez le **Motif** (obligatoire, 300 caractères maximum).
4. Cochez **Remettre les articles en stock (retour client)** si la marchandise revient et peut être revendue.
5. **Créer** : l'avoir est créé en **Brouillon** (**Ventes** → **Avoirs**).
6. Sur l'avoir, cliquez sur **Émettre l'avoir** → « Émettre cet avoir ? ». Le reste dû de la facture baisse ; si le retour en stock est coché, les articles reviennent dans l'entrepôt avec leur lot d'origine.

### 3.12 Imprimer un document

1. Ouvrez le devis, la commande, le bon de livraison, la facture ou l'avoir.
2. Cliquez **Imprimer** : le PDF s'ouvre dans un nouvel onglet, dans la langue de l'interface (français si l'interface est en anglais).
3. Pour choisir la langue, cliquez la flèche à côté de **Imprimer** (menu « Langue du document ») : **Français**, **Arabe** (mise en page de droite à gauche) ou **Bilingue (FR / AR)**.
4. Imprimez ou enregistrez depuis le lecteur PDF du navigateur.

Le PDF reprend le logo et les mentions légales de **Paramètres › Société** (pied de page sur chaque page, avec le capital social). Le bon de livraison est imprimé sans prix, avec lots, DLC et numéros de série. Une facture issue de la caisse comptoir propose aussi **Imprimer le ticket** (ticket 80 mm).

## 4. Règles métier et calculs

### 4.1 Prix proposé sur une ligne

Le **P.U. HT** proposé est cherché dans cet ordre :

1. la liste de prix inscrite sur la fiche du client ;
2. sinon, la liste de prix associée à son type de client ;
3. sinon, la liste de prix **Par défaut**.

Dans la liste retenue, le logiciel prend le **palier** le plus élevé atteint par la quantité (« À partir de »). Si le produit n'est pas dans cette liste, c'est le prix de vente de base de la fiche produit.

**Recalcul quand la quantité change** : environ une demi-seconde après une modification de la **Qté**, le prix est recalculé selon le palier atteint. **Exception** : si vous avez tapé le prix à la main, il n'est plus jamais modifié automatiquement sur cette ligne. Cela vaut pour les devis, commandes, factures et la vente comptoir.

Une commande issue d'un devis garde les prix du devis.

### 4.2 Montants et TVA

- Total HT ligne = Qté × P.U. HT × (1 − Remise % / 100), arrondi au centime.
- TVA ligne = Total HT ligne × taux de TVA du produit, arrondie au centime.
- Total TTC ligne = Total HT + TVA.
- Les totaux du document (**Total HT**, **TVA**, **Total TTC**) sont la somme des lignes arrondies.
- La remise est **par ligne** (Remise % entre 0 et 100) ; il n'y a pas de remise globale sur le document.

**Exemple chiffré — facture à la Clinique Atlas, trois taux de TVA :**

| Produit | Qté | P.U. HT | Remise % | TVA | Total HT | TVA | Total TTC |
|---|---|---|---|---|---|---|---|
| Gants nitrile M (boîte) | 20 | 37,50 | 0 | 20 % | 750,00 | 150,00 | 900,00 |
| Anesthésique articaïne (boîte) | 12 | 85,00 | 5 | 7 % | 969,00 | 67,83 | 1 036,83 |
| Composite dentaire A2 (seringue) | 4 | 210,00 | 10 | 20 % | 756,00 | 151,20 | 907,20 |

Détail :

- Anesthésique : 12 × 85,00 = 1 020,00 ; remise 5 % → 1 020,00 × 0,95 = **969,00 DH** ; TVA 7 % = 67,83 DH.
- Composite : 4 × 210,00 = 840,00 ; remise 10 % → **756,00 DH** ; TVA 20 % = 151,20 DH.
- **Total HT = 2 475,00 DH** ; **TVA = 369,03 DH** (20 % : 301,20 DH sur 1 506,00 DH ; 7 % : 67,83 DH sur 969,00 DH) ; **Total TTC = 2 844,03 DH**.

### 4.3 Réservation à la confirmation (FEFO)

À la confirmation, pour chaque ligne, le logiciel réserve dans l'entrepôt de la commande :

- uniquement du stock **libre** (en stock − déjà réservé) ;
- jamais en zone de quarantaine, jamais un lot **bloqué** ou **périmé** ;
- lot à la **DLC la plus proche d'abord**, puis les articles sans DLC.

S'il manque du stock, seule la quantité disponible est réservée ; la commande est confirmée quand même.

**Exemple chiffré.** Le 02/12/2026, Cabinet Dr Benali commande 15 seringues de composite A2, entrepôt Dépôt Casablanca. Stock :

| Lot | DLC | En stock | Déjà réservé | Libre |
|---|---|---|---|---|
| CMP-2311 | 30/11/2026 | 3 | 0 | périmé : exclu |
| CMP-2401 | 31/03/2027 | 10 | 2 | 8 |
| CMP-2405 | 30/09/2027 | 20 | 0 | 20 |

Réservation : **8** sur CMP-2401 (DLC la plus proche), puis **7** sur CMP-2405 = 15. Il reste 13 seringues libres sur CMP-2405 pour les autres clients. Le lot CMP-2311, périmé, n'est jamais vendu.

Si seulement 10 seringues avaient été libres, 10 seraient réservées et 5 resteraient à livrer plus tard.

### 4.4 Livraison

- On ne peut pas livrer plus que la quantité restante de la commande.
- La livraison sort le stock de l'emplacement et du lot de chaque ligne et consomme la réservation correspondante.
- Un lot **périmé** ou **bloqué** ne peut jamais sortir pour un client, même s'il est scanné.
- Produit suivi par numéro de série : un numéro par unité livrée, enregistré en scannant le code de l'article.
- La commande passe en **Livrée** quand toutes les lignes sont entièrement livrées, et en **Facturée** quand elles sont aussi entièrement facturées.

### 4.5 Facturation

- Une facture regroupe des bons **validés** d'un **même client**.
- Le numéro légal FA-… est attribué à l'émission, sans trou dans la numérotation ; la date de facture devient la date d'émission, et l'échéance issue des conditions de paiement est recalculée depuis cette date (une échéance saisie à la main sur le brouillon est conservée).
- Les quantités livrées ne sont comptées comme facturées qu'à l'**émission** de la facture.
- **Échéance** = date + nombre de jours des conditions de paiement, ramenée à la fin du mois si la condition est « Fin de mois ». Sans condition sur la fiche client, l'échéance est la date de la facture. Exemple : facture du 15/10/2026, condition 60 jours fin de mois → 15/10 + 60 jours = 14/12/2026 → échéance **31/12/2026**.
- Une facture est **en retard** quand elle est Émise ou Partiellement payée et que son échéance est passée. Ce n'est pas un statut : c'est le filtre **En retard uniquement**.

### 4.6 Avoirs

- On ne peut pas créditer plus que **facturé − déjà crédité** sur chaque ligne.
- L'avoir reprend le prix, la remise et la TVA de la ligne de facture.
- À l'émission, l'avoir réduit le **Reste dû** de la facture, au maximum jusqu'à zéro. La partie qui dépasse (facture déjà payée) apparaît sur l'avoir comme **Excédent à rembourser**.
- **Retour en stock** : les articles reviennent dans l'entrepôt de la commande d'origine (ou l'entrepôt par défaut pour une facture manuelle), sur son emplacement par défaut, avec le lot et les numéros de série de la livraison.

**Exemple chiffré.** Facture FA-2026-00041 à la Pharmacie Al Amal : 1 670,70 DH TTC, payée 1 500,00 DH → reste dû 170,70 DH. Avoir de 4 boîtes d'anesthésique à 85,00 DH HT, TVA 7 % : 340,00 + 23,80 = **363,80 DH TTC**. À l'émission : 170,70 DH sont imputés sur la facture (reste dû 0,00, statut **Payée**) et **193,10 DH** apparaissent en **Excédent à rembourser**.

## 5. Statuts et transitions

### Devis

| Statut | Comment on y arrive | Suite possible |
|---|---|---|
| Brouillon | Création | Envoyé, Accepté, Refusé, Transformé |
| Envoyé | **Marquer envoyé** | Accepté, Refusé, Transformé |
| Accepté | **Accepter** | Transformé |
| Refusé | **Refuser** | — |
| Transformé | **Transformer en commande** | — |

Modifiable en Brouillon, Envoyé et Expiré. **Expiré** est calculé : un devis Envoyé dont la date **Valable jusqu'au** est passée. Il ne peut être ni accepté ni transformé ; reporter la date (et enregistrer) le remet en **Envoyé**.

### Commande client

| Statut | Comment on y arrive | Suite possible |
|---|---|---|
| Brouillon | Création ou transformation d'un devis | Confirmée, Annulé |
| Confirmée | **Confirmer** (réservation du stock) | Partiellement livrée, Livrée, Annulé |
| Partiellement livrée | Bon de livraison validé, reste à livrer | Livrée, Clôturée |
| Livrée | Tout est livré | Facturée |
| Facturée | Tout est livré et facturé | — |
| Annulé | **Annuler la commande** (avant toute livraison) : réservations libérées, bons de livraison brouillons annulés | — |
| Clôturée | **Solder la commande** (partiellement livrée) : reste abandonné, réservations libérées, bons brouillons annulés | — (la facturation du livré ne change plus le statut) |

Seul un Brouillon est modifiable. **Préparer la livraison** : en Confirmée ou Partiellement livrée. **Facturer** : en Partiellement livrée ou Livrée.

### Bon de livraison

Brouillon → **Validé** (le stock sort, définitif) ou → **Annulé** (rien ne sort).

### Facture

| Statut | Comment on y arrive |
|---|---|
| Brouillon | Création (depuis une livraison ou **Facture manuelle**) ; modifiable, supprimable |
| Émise | **Émettre** : numéro légal, plus modifiable |
| Partiellement payée | Un paiement ou un avoir couvre une partie |
| Payée | Reste dû = 0 (paiements + avoirs) |

### Avoir

Brouillon → **Émise** (**Émettre l'avoir**).

## 6. Permissions

| Droit (Paramètres → Utilisateurs & rôles) | Permet | Rôles de démonstration |
|---|---|---|
| Voir les ventes | Consulter devis, commandes, bons, factures, avoirs | Commercial, Magasinier, Caissier, Administrateur |
| Gérer les devis | Créer, modifier, envoyer, accepter, refuser un devis | Commercial, Administrateur |
| Gérer les commandes | Créer, confirmer, annuler une commande ; **Transformer en commande** | Commercial, Administrateur |
| Livrer | **Préparer la livraison**, scanner, valider ou annuler un bon | Commercial, Magasinier, Administrateur |
| Facturer | **Facturer**, **Facture manuelle**, **Émettre**, supprimer un brouillon | Commercial, Administrateur |
| Émettre des avoirs | **Faire un avoir**, **Émettre l'avoir** | Administrateur uniquement |
| Encaisser | Bouton **Encaisser** sur une facture | Commercial, Caissier, Administrateur |

Organisation typique : le commercial fait devis, commande et facture ; le magasinier prépare et valide les livraisons ; l'administrateur (ou un comptable à qui il donne le droit) émet les avoirs. Voir [../roles/commercial.md](../roles/commercial.md), [../roles/magasinier.md](../roles/magasinier.md), [../roles/comptable.md](../roles/comptable.md), [../roles/administrateur.md](../roles/administrateur.md).

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Choisissez un client. | Enregistrement sans client | Choisissez le client en premier. |
| Ajoutez au moins une ligne. | Commande, bon ou facture vide | Ajoutez un produit avant de confirmer, valider ou émettre. |
| Document verrouillé : il n'est plus modifiable. | Devis accepté, commande confirmée, bon validé ou facture émise | Une facture émise se corrige par un avoir ; une commande confirmée s'annule (si rien n'est livré) puis se refait. |
| Changement de statut impossible. / Action impossible dans ce statut. | Ex. accepter un devis refusé, confirmer une commande déjà confirmée | Vérifiez le statut affiché ; rechargez la page. |
| Seule une commande confirmée peut être livrée. | **Préparer la livraison** sur une commande Brouillon, Livrée ou Annulé | Confirmez d'abord la commande. |
| Aucun stock vendable pour cette commande. | Pas de stock libre non périmé, non bloqué, hors quarantaine dans l'entrepôt | Vérifiez le stock ([stock.md](stock.md)), attendez la réception ou transférez du stock. |
| Impossible de livrer plus que commandé. | Quantité **À livrer** supérieure au reste à livrer | Réduisez la quantité. |
| Produit absent de ce bon de livraison (ou déjà entièrement préparé). | Mauvais article scanné, ou un de trop | Vérifiez l'article ; ne scannez pas plus que la quantité à livrer. |
| Lot périmé : vente impossible. / Lot bloqué. | Lot périmé ou bloqué sur une ligne | Prenez un autre lot (scannez-le) ; voir [stock.md](stock.md). |
| Un numéro de série par unité est requis. | Produit suivi par série sans numéro scanné pour chaque unité | Scannez chaque appareil (code avec numéro de série). |
| Numéro de série indisponible : déjà vendu, réservé ou dans un autre dépôt. | Numéro déjà sorti ou ailleurs | Vérifiez l'appareil en main. |
| Commande déjà en partie livrée : annulation impossible. | Annulation après un bon validé | **Solder la commande** pour abandonner le reliquat. |
| Devis expiré : prolongez sa date de validité avant de l'accepter ou de le transformer. | Devis Envoyé dont la validité est dépassée | Reportez **Valable jusqu'au**, enregistrez, puis acceptez ou transformez. |
| Rien à facturer. | Bons non validés ou déjà facturés | Validez le bon, ou ouvrez la facture existante. |
| Les livraisons doivent concerner le même client. | Bons de clients différents | Une facture par client. |
| Une partie de ces livraisons est déjà facturée. | Deux factures brouillon pour la même livraison ; la première a été émise | Supprimez le brouillon en double. |
| Seule une facture émise peut faire l'objet d'un avoir. | Avoir sur un brouillon | Émettez la facture, ou modifiez simplement le brouillon. |
| Impossible de créditer plus que facturé. | Quantité > créditable (déjà crédité par un autre avoir) | Réduisez la quantité. |
| Vérifiez les champs en rouge. | Motif d'avoir vide, quantité ≤ 0, remise hors 0–100 | Corrigez les champs. |
| Modifié entre-temps par quelqu'un d'autre. Rechargez la page. | Deux personnes sur le même document | Rechargez et refaites la modification. |
| Action non autorisée. | Droit manquant (ex. avoir pour un commercial) | Demandez le droit à l'administrateur. |

## 8. Liens avec les autres modules

- [catalogue.md](catalogue.md) : prix de vente de base, listes de prix et paliers, TVA de chaque produit, suivi par lot / péremption / série.
- [tiers.md](tiers.md) : fiche client, liste de prix du client ou de son type, conditions de paiement (échéance), solde.
- [stock.md](stock.md) : réservations, FEFO, sorties de stock par livraison, retours client par avoir, lots bloqués, rappel de lot (les bons tracent quel lot est parti chez quel client).
- [achats-reception.md](achats-reception.md) : les lots reçus sont ceux servis en FEFO ; le coût moyen (CUMP) sert à la marge.
- [tresorerie-paiements.md](tresorerie-paiements.md) : encaissement des factures, imputation, avances.
- [caisse-comptoir.md](caisse-comptoir.md) : vente au comptoir (commande, livraison et facture créées en une fois, canal Comptoir).
- [tableau-de-bord.md](tableau-de-bord.md) : chiffre d'affaires et factures en retard.
- [parametres.md](parametres.md) : rôles et droits, entrepôts, TVA et conditions de paiement, numérotation.

## 9. FAQ

**Pourquoi le prix proposé n'est-il pas le prix de la fiche produit ?**
Parce que le client a une liste de prix (la sienne, celle de son type ou celle par défaut) et que la quantité peut atteindre un palier. Voir 4.1.

**J'ai tapé un prix spécial et il ne change plus quand je modifie la quantité : est-ce normal ?**
Oui. Un prix saisi à la main n'est jamais écrasé. Pour revenir au prix de la liste, supprimez la ligne et ajoutez de nouveau le produit.

**Peut-on modifier une commande confirmée ?**
Non. Si rien n'est livré, **Annuler la commande** (les réservations sont libérées) puis créez-en une nouvelle. Si une partie est déjà livrée, **Solder la commande** puis créez une nouvelle commande pour le complément.

**Le magasinier peut-il facturer ?**
Non. Il voit les ventes et peut préparer et valider les livraisons ; la facturation est réservée au commercial et à l'administrateur.

**Comment corriger une erreur sur une facture émise ?**
Faites un avoir sur la ligne erronée (sans retour en stock si la marchandise ne revient pas), puis une nouvelle facture correcte (facture manuelle si nécessaire).

**Où voir quel lot a été livré à quel client ?**
Sur le bon de livraison (colonne **Lot** avec la DLC, et numéros de série sous le produit). Le rappel de lot s'appuie sur ces informations ([stock.md](stock.md)).

Questions plus complexes avec calculs : [../faq/ventes.md](../faq/ventes.md).
