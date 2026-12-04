---
module: ventes
titre: Ventes — devis, commandes client, bons de livraison, factures et avoirs
rôles: [commercial, magasinier, comptable, administrateur, caissier]
mots-clés: [vente, devis, commande client, bon de livraison, BL, livraison partielle, préparation, scan, FEFO, réservation, lot, numéro de série, facture, facture manuelle, numéro légal, échéance, en retard, avoir, retour client, remise en stock, liste de prix, palier de quantité, prix manuel, remise, TVA, HT, TTC, reste dû, encaisser, encours, plafond de crédit, disponible, dérogation, déroger au plafond de crédit, valider avec dérogation, crédit client, crédit disponible, imputer un avoir, rembourser, remboursement, préparer des avoirs, émettre et imputer des avoirs, expédier, expédition, livraison au client, frais de livraison, retournée, contre-remboursement, envoyer par e-mail, e-mail, relance, relances, niveau de relance, facture échue]
langue: fr
mis_à_jour: 2026-12-04
---

# Ventes

## 1. À quoi il sert

Le module **Ventes** couvre tout le cycle de vente à vos clients (cliniques, cabinets, pharmacies, revendeurs) :

1. proposer un prix avec un **devis** ;
2. enregistrer la **commande client** et **réserver le stock** en la confirmant ;
3. **préparer et livrer** la marchandise au scan avec un **bon de livraison** (lots et numéros de série tracés) ;
4. **facturer** ce qui a été livré, puis **encaisser** ;
5. corriger une facture émise avec un **avoir** (avec ou sans retour en stock), réutiliser le crédit client sur d'autres factures ou le **rembourser** ;
6. contrôler l'**encours** de chaque client par rapport à son **plafond de crédit**.

Menu : **Ventes** → **Devis**, **Commandes client**, **Bons de livraison**, **Factures**, **Avoirs**.

Les ventes au comptoir passent par **Caisse et paiements** → **Vente comptoir** (voir [caisse-comptoir.md](caisse-comptoir.md)) ; elles apparaissent aussi dans les commandes avec le canal **Comptoir**.

## 2. Concepts clés

- **Devis** (DV-…) : proposition de prix à un client, avec une date **Valable jusqu'au** (30 jours après la date du devis si vous la laissez vide). Il ne touche pas au stock.
- **Commande client** (CMD-…) : l'engagement du client. Elle porte l'**Entrepôt** qui va livrer. Tant qu'elle est en **Brouillon**, elle se modifie librement.
- **Réservation** : à la **confirmation** de la commande, le stock disponible est mis de côté pour ce client, lots à péremption la plus proche en premier (**FEFO**). Le stock réservé n'est plus disponible pour les autres commandes.
- **Bon de livraison** (BL-…) : ce qui sort physiquement de l'entrepôt. Chaque ligne indique l'**Emplacement**, le **Lot** (et sa DLC) et les numéros de série. Une commande peut être livrée en plusieurs bons (**livraison partielle**).
- **Préparation par scan** : le préparateur scanne chaque article ; la colonne **Préparé** et la barre de progression avancent.
- **Facture** : créée en **Brouillon** (numéro provisoire « PROV-… »), elle reçoit son **numéro légal** FA-… au moment où vous l'**émettez**. Une facture émise ne se modifie plus.
- **Échéance** : date limite de paiement, calculée avec les **Conditions de paiement** de la fiche client (ex. 60 jours fin de mois).
- **Reste dû** : Total TTC − **Payé** − **Avoirs**.
- **Avoir** (AV-…) : document qui annule tout ou partie d'une facture émise (quantités par ligne + **Motif**). Il peut remettre les articles en stock (retour client). Un avoir est d'abord préparé en **Brouillon**, puis **émis** par un utilisateur habilité.
- **Crédit client** : la partie d'un avoir émis qui n'a été ni imputée sur une facture ni remboursée. **Crédit disponible** = Total TTC de l'avoir − **Imputé sur factures** − **Remboursé**.
- **Encours** : ce que le client vous doit déjà ou va vous devoir (factures non payées + commandes confirmées non encore facturées), diminué de ses avances non imputées et de son crédit disponible.
- **Plafond de crédit** : encours maximum autorisé pour le client (fiche client). Un plafond de 0 = **Aucun plafond**. **Disponible** = Plafond − Encours.
- **Dérogation** : autorisation exceptionnelle, donnée par un utilisateur habilité avec un motif, de dépasser le plafond de crédit.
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

- **Marquer comme envoyé** → « Marquer ce devis comme envoyé ? » : statut **Envoyé**. Le devis reste modifiable.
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

Si le client a un plafond de crédit et que la commande le ferait dépasser, la confirmation est refusée (voir 3.13).

> Si le stock est insuffisant, la commande est quand même confirmée : seule la quantité disponible est réservée. Le reste pourra être livré plus tard, quand le stock arrivera.

La liste des commandes se filtre par statut et par canal (**Tous les canaux**, **Direct**, **Comptoir**) ; la colonne de progression montre la part livrée.

### 3.5 Préparer et valider une livraison

1. Ouvrez la commande (**Confirmée** ou **Partiellement livrée**) → **Préparer la livraison**.
2. Un bon de livraison en **Brouillon** s'ouvre avec ce qui reste à livrer. Pour chaque ligne, le logiciel propose l'**Emplacement** et le **Lot** parmi le stock réservé pour cette commande et le stock libre : **DLC la plus proche d'abord** (FEFO), puis les articles sans DLC, et à DLC égale le lot reçu le plus tôt. Exemple : 50 gants commandés, 9 restants sur le lot GNT-2702 (DLC 28/02/2027), 30 sur GNT-2709 (30/09/2027), 40 sur GNT-2712 (31/12/2027) → le bon propose 9 GNT-2702, 30 GNT-2709 et 11 GNT-2712, dans cet ordre.
3. Scannez chaque article préparé dans « Scannez chaque article préparé… ». Chaque scan ajoute 1 en **Préparé** ; la ligne devient verte quand elle est complète.
   - Si le code GS1 porte un lot différent de ceux proposés, seule l'unité scannée passe sur ce lot (une ligne est ajoutée pour lui) ; elle est retirée de la ligne à la DLC la plus lointaine, les autres lignes gardent leur lot.
   - Si le code porte un numéro de série, il est enregistré sur la ligne.
4. Ajustez si besoin la quantité **À livrer** (elle ne peut pas dépasser ce qui reste à livrer).
5. Cliquez sur **Valider** → « Valider ce bon de livraison ? — Le stock sort de l'entrepôt ; le bon de livraison n'est plus modifiable. »
6. Le stock sort, le bon passe en **Validé** et la commande en **Partiellement livrée** ou **Livrée**.

Pour abandonner un bon en brouillon : **Annuler** → « Annuler ce bon de livraison ? ». Rien ne sort du stock.

> Une livraison commencée reste en **Brouillon** : reprenez-la depuis **Ventes** → **Bons de livraison** plutôt que de recliquer sur **Préparer la livraison**, ce qui créerait un deuxième bon.

Pour faire transporter la marchandise chez le client (livreur de l'entreprise ou transporteur), ouvrez le bon **Validé** → **Expédier** : une expédition est créée avec ce bon (adresse, date, créneau, montant à encaisser…). Voir [livraisons.md](livraisons.md).

### 3.6 Livrer seulement une partie

- **Préparation incomplète** : si vous avez commencé à scanner sans tout préparer, **Valider** affiche « Préparation incomplète — X préparé(s) sur Y. Seules les quantités préparées seront livrées ; le reliquat restera à livrer sur la commande. » Confirmez : seul le scanné sort du stock.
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

Frais de livraison : si les bons font partie d'une expédition dont les frais sont facturés au client (**Facturer les frais au client**), la facture brouillon reçoit automatiquement une ligne « Frais de livraison — EXP-… » (quantité 1, prix = frais HT, TVA de l'article « Frais de livraison »). Si les bons sont déjà facturés, le bouton **Facturer les frais** de l'expédition crée une facture brouillon séparée. Voir [livraisons.md](livraisons.md), section 4.2.

Un bon **Retournée** (marchandise revenue en stock après un échec de livraison) ne peut plus être facturé.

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

Pour relancer ces clients par e-mail (un e-mail par client, niveau de relance proposé) : **Ventes → Relances**, voir [emails-relances.md](emails-relances.md) §3.4.

### 3.11 Créer un avoir

1. Ouvrez la facture (**Émise**, **Partiellement payée** ou **Payée**) → **Créer un avoir**.
2. La fenêtre « Avoir sur FA-… » liste chaque ligne avec la quantité **Créditable** (facturé − déjà crédité). Saisissez la **Qté** à créditer (bouton **Tous** pour tout reprendre).
3. Saisissez le **Motif** (obligatoire, 300 caractères maximum).
4. Cochez **Remettre les articles en stock (retour client)** si la marchandise revient et peut être revendue.
5. **Créer** : l'avoir est créé en **Brouillon** (**Ventes** → **Avoirs**).
6. Sur l'avoir, un utilisateur habilité (comptable ou administrateur) clique sur **Émettre l'avoir** → « Émettre cet avoir ? ». L'avoir est d'abord imputé sur la facture d'origine (dans la limite de son reste dû) ; le surplus devient du **crédit disponible**. Si le retour en stock est coché, les articles reviennent dans l'entrepôt avec leur lot d'origine.

Un commercial (droit « Préparer des avoirs ») ne fait que l'étape 1 à 5 : il lit sur l'avoir « Brouillon : l'émission est faite par un utilisateur habilité (comptable ou administrateur). »

### 3.12 Imputer un crédit client à d'autres factures

1. **Ventes** → **Avoirs** → ouvrez l'avoir émis qui a du **Crédit disponible** → **Imputer**.
2. Les factures ouvertes du client sont proposées, les plus anciennes d'abord, avec un montant prérempli que vous pouvez modifier.
3. Confirmez : le reste dû des factures baisse. La section **Utilisation de l'avoir** de l'avoir liste chaque imputation (« Imputé sur facture ») et chaque remboursement.

### 3.13 Rembourser un client

Depuis l'avoir : **Ventes** → **Avoirs** → ouvrez l'avoir → **Rembourser**. Ou depuis la fiche client : **Tiers** → **Clients** → ouvrez le client → **Rembourser** (le remboursement puise dans les avoirs disponibles, les plus anciens d'abord).

1. La fenêtre « Rembourser le client » s'ouvre.
2. Saisissez le **Montant** (au plus le crédit disponible), le **Mode** (**Espèces**, **Chèque** ou **Virement**), la **Date**, la **Référence** (**N° de chèque** pour un chèque ; obligatoire pour un chèque ou un virement) et, si besoin, des **Notes**.
3. Cliquez sur **Rembourser**.

En espèces, il faut avoir sa session de caisse ouverte : « Le remboursement en espèces sort de votre session de caisse ouverte. » Le remboursement apparaît dans **Trésorerie** → **Paiements** (paiement client sortant) et dans le relevé du client (« Remboursement »). Détails : [tresorerie-paiements.md](tresorerie-paiements.md).

### 3.14 Opération refusée pour plafond de crédit dépassé

Quand la confirmation d'une commande, la validation d'un bon de livraison ou l'émission d'une facture ferait dépasser le plafond du client, la fenêtre « Plafond de crédit dépassé » s'affiche avec **Encours**, **Montant de l'opération**, **Encours après opération** et **Plafond**.

- Sans le droit « Déroger au plafond de crédit », le message indique : « Demandez à un utilisateur habilité (droit « Déroger au plafond de crédit ») de valider cette opération, ou encaissez un règlement du client. »
- Avec le droit « Déroger au plafond de crédit » : saisissez le **Motif de la dérogation** (obligatoire) puis cliquez sur **Valider avec dérogation**. La dérogation est enregistrée dans le journal d'activité et la commande affiche « Dérogation au plafond de crédit : … » suivi du motif.

L'encours, le plafond, le disponible et le crédit client (« Encours / Plafond / Disponible / Crédit client ») s'affichent sur la fiche client (**Tiers** → **Clients** → client → carte « Conditions commerciales »), sur les commandes, les factures et les bons de livraison en brouillon.

### 3.15 Imprimer un document

1. Ouvrez le devis, la commande, le bon de livraison, la facture ou l'avoir.
2. Cliquez **Imprimer** : le PDF s'ouvre dans un nouvel onglet, dans la langue de l'interface (français si l'interface est en anglais).
3. Pour choisir la langue, cliquez la flèche à côté de **Imprimer** (menu « Langue du document ») : **Français**, **Arabe** (mise en page de droite à gauche) ou **Bilingue (FR / AR)**.
4. Imprimez ou enregistrez depuis le lecteur PDF du navigateur.

Le PDF reprend le logo et les mentions légales de **Paramètres › Société** (pied de page sur chaque page, avec le capital social). Le bon de livraison est imprimé sans prix, avec lots, DLC et numéros de série. Une facture issue de la caisse comptoir propose aussi **Imprimer le ticket** (ticket 80 mm).

### 3.16 Envoyer un devis, une facture ou un avoir par e-mail

1. Ouvrez le devis, la facture (**émise**) ou l'avoir (**émis**).
2. Cliquez **Envoyer par e-mail** (grisé tant que l'envoi est désactivé dans **Paramètres → E-mail**).
3. Choisissez la **Langue** (**Français** ou **Arabe**), vérifiez **À** (e-mail du client prérempli), **Copie (Cc)**, **Objet**, **Message**, puis **Envoyer**.
4. Le PDF est joint dans la langue choisie. Le bloc **E-mails envoyés** en bas du document montre la date, les destinataires, l'objet, le statut (**En attente**, **Envoyé**, **Échec**) et l'auteur. Sur une facture, les relances y figurent aussi.

Envoyer un devis ne le passe pas en **Envoyé** : cliquez **Marquer comme envoyé** si vous suivez les réponses. Détails dans [emails-relances.md](emails-relances.md).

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

- Anesthésique : 12 × 85,00 = 1 020,00 ; remise 5 % → 1 020,00 × 0,95 = **969,00 MAD** ; TVA 7 % = 67,83 MAD.
- Composite : 4 × 210,00 = 840,00 ; remise 10 % → **756,00 MAD** ; TVA 20 % = 151,20 MAD.
- **Total HT = 2 475,00 MAD** ; **TVA = 369,03 MAD** (20 % : 301,20 MAD sur 1 506,00 MAD ; 7 % : 67,83 MAD sur 969,00 MAD) ; **Total TTC = 2 844,03 MAD**.

### 4.3 Réservation à la confirmation (FEFO)

À la confirmation, pour chaque ligne, le logiciel réserve dans l'entrepôt de la commande :

- uniquement du stock **libre** (en stock − déjà réservé) ;
- jamais en zone de quarantaine, jamais un lot **bloqué** ou **périmé** ;
- lot à la **DLC la plus proche d'abord**, puis les articles sans DLC ; à DLC égale, le lot reçu le plus tôt. C'est le même ordre que la proposition du bon de livraison.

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
- Le total des avoirs d'une ligne de facture ne dépasse jamais le montant facturé, même d'un centime : chaque avoir est arrondi au centime, et l'avoir qui reprend les dernières unités d'une ligne crédite exactement ce qui reste de cette ligne (HT et TVA). Exemple : 3 unités à 0,05 MAD HT, TVA 10 % → ligne de 0,17 MAD TTC ; trois retours d'une unité créditent 0,06 + 0,06 + **0,05** = 0,17 MAD (et non 3 × 0,06 = 0,18).
- À l'émission, l'avoir réduit le **Reste dû** de la facture, au maximum jusqu'à zéro (**Imputé sur factures**). La partie qui dépasse (facture déjà payée) reste au client comme **Crédit disponible**.
- **Crédit disponible** = Total TTC − Imputé sur factures − Remboursé. Il se réutilise sur d'autres factures (**Imputer**, les plus anciennes d'abord) ou se rembourse (**Rembourser**, au plus le crédit disponible).
- Un remboursement annulé rend le crédit à l'avoir ; le relevé du client affiche alors « Annulation de remboursement ».
- **Retour en stock** : les articles reviennent dans l'entrepôt de la commande d'origine (ou l'entrepôt par défaut pour une facture manuelle), sur son emplacement par défaut, avec le lot et les numéros de série de la livraison.

**Exemple chiffré.** Facture FA-2026-00041 à la Pharmacie Al Amal : 1 670,70 MAD TTC, payée 1 500,00 MAD → reste dû 170,70 MAD. Avoir de 4 boîtes d'anesthésique à 85,00 MAD HT, TVA 7 % : 340,00 + 23,80 = **363,80 MAD TTC**. À l'émission : 170,70 MAD sont imputés sur la facture (reste dû 0,00, statut **Payée**) et **193,10 MAD** restent en **Crédit disponible**.

**Exemple chiffré — crédit réutilisé puis remboursé.** Clinique Atlas : facture de 1 200,00 MAD TTC payée en totalité ; avoir de 300,00 MAD TTC (marchandise retournée) → 0,00 imputé (facture déjà payée), crédit disponible **300,00 MAD**. Facture suivante de 1 000,00 MAD : **Imputer** 200,00 → reste dû **800,00 MAD**, crédit disponible **100,00 MAD**. Le client demande le reste : **Rembourser** 100,00 MAD en espèces → la session de caisse sort 100,00 MAD, crédit disponible **0,00**, le relevé affiche « Remboursement 100,00 » au débit.

### 4.7 Encours et plafond de crédit

- **Encours** = reste dû des factures émises + valeur TTC des lignes de commandes confirmées non encore facturées (pour une commande clôturée, seulement sa partie livrée non facturée) − avances du client non imputées − crédit disponible (avoirs non utilisés). Jamais en dessous de 0.
- Plafond de 0 = **Aucun plafond** : aucun contrôle.
- Le contrôle a lieu à trois moments :
  - **confirmation d'une commande** : montant contrôlé = Total TTC de la commande ;
  - **validation d'un bon de livraison** : montant 0 — bloqué seulement si le client dépasse déjà son plafond ; pas de contrôle si la commande a été confirmée avec dérogation ;
  - **émission d'une facture** : montant = la part de la facture qui n'est pas déjà couverte par ses commandes (par exemple une facture manuelle) ; pas de contrôle si ses commandes ont été confirmées avec dérogation.
- Les ventes au comptoir ne sont pas contrôlées.
- Refus si Encours + Montant de l'opération > Plafond : « Plafond de crédit dépassé : encours {encours} + {montant} = {total} MAD pour un plafond de {plafond} MAD. »

**Exemple chiffré.** Cabinet Dr Benali, plafond **20 000,00 MAD**. Factures non payées 12 000,00 ; commande confirmée non facturée 3 000,00 ; avance non imputée 1 000,00 ; avoir disponible 500,00.

- Encours = 12 000,00 + 3 000,00 − 1 000,00 − 500,00 = **13 500,00 MAD** ; disponible = 20 000,00 − 13 500,00 = **6 500,00 MAD**.
- Nouvelle commande de 8 000,00 MAD TTC : 13 500,00 + 8 000,00 = **21 500,00 MAD** > 20 000,00 → confirmation refusée, sauf dérogation.

## 5. Statuts et transitions

### Devis

| Statut | Comment on y arrive | Suite possible |
|---|---|---|
| Brouillon | Création | Envoyé, Accepté, Refusé, Transformé |
| Envoyé | **Marquer comme envoyé** | Accepté, Refusé, Transformé |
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

Validé → **Retournée** : après un **Retour en stock** de l'expédition qui le contient (livraison en échec). La marchandise est revenue en stock avec les mêmes lots ; le bon ne peut plus être facturé ; s'il était déjà facturé, un avoir brouillon est préparé. Voir [livraisons.md](livraisons.md), section 4.5.

### Facture

| Statut | Comment on y arrive |
|---|---|
| Brouillon | Création (depuis une livraison ou **Facture manuelle**) ; modifiable, supprimable |
| Émise | **Émettre** : numéro légal, plus modifiable |
| Partiellement payée | Un paiement ou un avoir couvre une partie |
| Payée | Reste dû = 0 (paiements + avoirs) |

### Avoir

Brouillon → **Émise** (**Émettre l'avoir**). Après émission, l'avoir garde son statut ; son **Crédit disponible** baisse à chaque **Imputer** ou **Rembourser**, et remonte si un remboursement est annulé.

## 6. Permissions

| Droit (Paramètres → Utilisateurs et rôles) | Permet | Rôles de démonstration |
|---|---|---|
| Voir les ventes | Consulter devis, commandes, bons, factures, avoirs | Commercial, Magasinier, Caissier, Administrateur |
| Gérer les devis | Créer, modifier, envoyer, accepter, refuser un devis | Commercial, Administrateur |
| Gérer les commandes client | Créer, confirmer, annuler une commande ; **Transformer en commande** | Commercial, Administrateur |
| Livrer (bons de livraison) | **Préparer la livraison**, scanner, valider ou annuler un bon | Commercial, Magasinier, Responsable stock, Administrateur |
| Facturer | **Facturer**, **Facture manuelle**, **Émettre**, supprimer un brouillon | Commercial, Administrateur |
| Préparer des avoirs | **Créer un avoir** : crée l'avoir en brouillon | Commercial, Comptable, Administrateur |
| Émettre et imputer des avoirs | **Émettre l'avoir**, **Imputer** un crédit client | Comptable, Administrateur |
| Déroger au plafond de crédit | **Valider avec dérogation** quand le plafond de crédit est dépassé | Administrateur uniquement |
| Décaisser | **Rembourser** un client (depuis un avoir ou la fiche client) | Comptable, Administrateur |
| Encaisser | Bouton **Encaisser** sur une facture | Commercial, Caissier, Administrateur |
| Envoyer des documents par e-mail | **Envoyer par e-mail** sur un devis, une facture ou un avoir | Commercial, Comptable, Administrateur |
| Relancer les clients (factures échues) | Menu **Ventes → Relances** | Commercial, Comptable, Administrateur |

Organisation typique : le commercial fait devis, commande, facture et prépare les avoirs ; le magasinier prépare et valide les livraisons ; le comptable ou l'administrateur émet les avoirs, impute le crédit client et rembourse ; seul l'administrateur peut déroger au plafond de crédit. Voir [../roles/commercial.md](../roles/commercial.md), [../roles/magasinier.md](../roles/magasinier.md), [../roles/comptable.md](../roles/comptable.md), [../roles/administrateur.md](../roles/administrateur.md).

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Choisissez un client. | Enregistrement sans client | Choisissez le client en premier. |
| Ajoutez au moins une ligne. | Commande, bon ou facture vide | Ajoutez un produit avant de confirmer, valider ou émettre. |
| Document verrouillé : il n'est plus modifiable. | Devis accepté, commande confirmée, bon validé ou facture émise | Une facture émise se corrige par un avoir ; une commande confirmée s'annule (si rien n'est livré) puis se refait. |
| Changement de statut impossible. / Action impossible dans ce statut. | Ex. accepter un devis refusé, confirmer une commande déjà confirmée | Vérifiez le statut affiché ; rechargez la page. |
| Seule une commande confirmée peut être livrée. | **Préparer la livraison** sur une commande Brouillon, Livrée ou Annulé | Confirmez d'abord la commande. |
| Aucun stock vendable pour cette commande. | Pas de stock libre non périmé, non bloqué, hors quarantaine dans l'entrepôt | Vérifiez le stock ([stock.md](stock.md)), attendez la réception ou transférez du stock. |
| Impossible de livrer plus que la quantité commandée. | Quantité **À livrer** supérieure au reste à livrer | Réduisez la quantité. |
| Produit absent de ce bon de livraison (ou déjà entièrement préparé). | Mauvais article scanné, ou un de trop | Vérifiez l'article ; ne scannez pas plus que la quantité à livrer. |
| Lot périmé : vente impossible. / Lot bloqué. | Lot périmé ou bloqué sur une ligne | Prenez un autre lot (scannez-le) ; voir [stock.md](stock.md). |
| Un numéro de série par unité est requis. | Produit suivi par série sans numéro scanné pour chaque unité | Scannez chaque appareil (code avec numéro de série). |
| Numéro de série indisponible : déjà vendu, réservé ou dans un autre entrepôt. | Numéro déjà sorti ou ailleurs | Vérifiez l'appareil en main. |
| Commande déjà en partie livrée : annulation impossible. | Annulation après un bon validé | **Solder la commande** pour abandonner le reliquat. |
| Devis expiré : prolongez sa date de validité avant de l'accepter ou de le transformer. | Devis Envoyé dont la validité est dépassée | Reportez **Valable jusqu'au**, enregistrez, puis acceptez ou transformez. |
| Rien à facturer. | Bons non validés ou déjà facturés | Validez le bon, ou ouvrez la facture existante. |
| Les livraisons doivent concerner le même client. | Bons de clients différents | Une facture par client. |
| Une partie de ces livraisons est déjà facturée. | Deux factures brouillon pour la même livraison ; la première a été émise | Supprimez le brouillon en double. |
| Seule une facture émise peut faire l'objet d'un avoir. | Avoir sur un brouillon | Émettez la facture, ou modifiez simplement le brouillon. |
| Impossible de créditer plus que le montant facturé. | Quantité > créditable (déjà crédité par un autre avoir) | Réduisez la quantité. |
| Vérifiez les champs en rouge. | Motif d'avoir vide, quantité ≤ 0, remise hors 0–100 | Corrigez les champs. |
| Modifié entre-temps par quelqu'un d'autre. Rechargez la page. | Deux personnes sur le même document | Rechargez et refaites la modification. |
| Plafond de crédit dépassé : encours … + … = … MAD pour un plafond de … MAD. | L'opération ferait dépasser le plafond du client (voir 4.7) | Encaissez un règlement du client, ou faites valider par un utilisateur ayant « Déroger au plafond de crédit » (**Valider avec dérogation** avec un motif). |
| Ouvrez votre session de caisse pour rembourser en espèces. | Remboursement en espèces sans session de caisse ouverte | Ouvrez votre session de caisse, ou choisissez Chèque ou Virement. |
| Le montant dépasse le crédit disponible (… MAD). | Montant de remboursement supérieur au crédit disponible | Réduisez le montant. |
| Mode de remboursement : espèces, chèque ou virement. | Autre mode choisi (carte…) | Choisissez Espèces, Chèque ou Virement. |
| L'avoir n'est pas émis. | **Imputer** ou **Rembourser** sur un avoir en brouillon | Faites émettre l'avoir par un comptable ou un administrateur. |
| Action non autorisée. | Droit manquant (ex. émission d'un avoir par un commercial) | Demandez le droit à l'administrateur. |

## 8. Liens avec les autres modules

- [catalogue.md](catalogue.md) : prix de vente de base, listes de prix et paliers, TVA de chaque produit, suivi par lot / péremption / série.
- [tiers.md](tiers.md) : fiche client, liste de prix du client ou de son type, conditions de paiement (échéance), plafond de crédit, encours, solde, bouton **Rembourser**.
- [stock.md](stock.md) : réservations, FEFO, sorties de stock par livraison, retours client par avoir, lots bloqués, rappel de lot (les bons tracent quel lot est parti chez quel client).
- [achats-reception.md](achats-reception.md) : les lots reçus sont ceux servis en FEFO ; le coût moyen (CUMP) sert à la marge.
- [tresorerie-paiements.md](tresorerie-paiements.md) : encaissement des factures, imputation, avances, remboursements de crédit client.
- [caisse-comptoir.md](caisse-comptoir.md) : vente au comptoir (commande, livraison et facture créées en une fois, canal Comptoir).
- [livraisons.md](livraisons.md) : expédition des bons validés (bouton **Expédier**), tournées, frais de livraison sur la facture, contre-remboursement et remise des fonds, statut **Retournée** du bon après un retour en stock.
- [tableau-de-bord.md](tableau-de-bord.md) : chiffre d'affaires et factures en retard.
- [parametres.md](parametres.md) : rôles et droits, entrepôts, TVA et conditions de paiement, numérotation.
- [emails-relances.md](emails-relances.md) : envoi des documents par e-mail, historique, **Ventes → Relances**.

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

**Le commercial a créé un avoir mais ne peut pas l'émettre : est-ce normal ?**
Oui. Le commercial prépare l'avoir en brouillon ; l'émission et l'imputation sont faites par le comptable ou l'administrateur (droit « Émettre et imputer des avoirs »).

**Un client a un plafond de 0 : est-il bloqué ?**
Non. Un plafond de 0 signifie **Aucun plafond** : aucun contrôle d'encours n'est fait.

**Que devient l'avoir d'une facture déjà payée ?**
Il devient du crédit client : réutilisez-le sur une prochaine facture (**Imputer**) ou remboursez-le (**Rembourser**). Voir [../faq/caisse-et-paiements.md](../faq/caisse-et-paiements.md).

**Où voir quel lot a été livré à quel client ?**
Sur le bon de livraison (colonne **Lot** avec la DLC, et numéros de série sous le produit). Le rappel de lot s'appuie sur ces informations ([stock.md](stock.md)).

**Comment faire livrer un bon de livraison validé au client ?**
Bouton **Expédier** sur le bon : l'expédition est confiée à un livreur ou à un transporteur. Voir [livraisons.md](livraisons.md).

Questions plus complexes avec calculs : [../faq/ventes.md](../faq/ventes.md) et, pour les livraisons, [../faq/livraisons.md](../faq/livraisons.md).
