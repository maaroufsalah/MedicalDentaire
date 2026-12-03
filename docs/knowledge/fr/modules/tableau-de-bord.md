---
module: tableau-de-bord
titre: Tableau de bord — chiffre d'affaires, marge, alertes stock et péremption, créances, dettes, réceptions, caisses ouvertes et livraisons
rôles: [administrateur, commercial, acheteur, magasinier, caissier, comptable]
mots-clés: [tableau de bord, accueil, CA, chiffre d'affaires, CA du jour, CA du mois, CA de l'année, comparaison, hier, mois précédent, année précédente, marge brute, taux de marge, coût des ventes, CUMP, valeur du stock, canal, Direct, Comptoir, top produits, rupture, sous le seuil, péremption, lots, créances, dettes, échu, encours, réceptions en attente, sessions de caisse, livraisons, expéditions du jour, en retard, en échec, fonds à remettre, contre-remboursement]
langue: fr
mis_à_jour: 2026-12-03
---

# Tableau de bord

## 1. À quoi il sert

Le **Tableau de bord** est la page d'accueil (menu **Vue d'ensemble › Tableau de bord**). Il résume en un écran l'activité de la société : ventes, marge, stock à surveiller, argent à encaisser et à payer, commandes fournisseur à recevoir, caisses ouvertes et livraisons du jour. Chaque bloc renvoie vers l'écran détaillé par **Voir tout** ou par un clic sur une ligne.

Chaque utilisateur ne voit que les blocs de ses modules : un caissier ne voit pas les dettes fournisseurs s'il n'a pas les droits correspondants (voir §6). Les données se rafraîchissent toutes les 5 minutes, ou en rechargeant la page.

## 2. Concepts clés

- **CA (chiffre d'affaires)** : toujours **hors taxes (HT)**. CA = total HT des **factures émises** − total HT des **avoirs émis**, à la date du document. Les brouillons et les factures annulées ne comptent pas.
- **Comparaison** : chaque CA est comparé à la période précédente **à date** : **Hier** pour le jour, **Mois précédent à date** (du 1er au même jour du mois précédent), **Année précédente à date** (du 1er janvier au même jour de l'année précédente). La flèche verte vers le haut indique une hausse, la flèche rouge vers le bas une baisse. **Nouveau** s'affiche quand la période précédente était à zéro, **Stable** quand les deux sont à zéro.
- **Coût des ventes** : coût d'achat des marchandises sorties pour les clients, au **CUMP** (coût unitaire moyen pondéré) enregistré au moment de chaque sortie (livraison ou vente comptoir), moins les retours clients remis en stock.
- **Marge brute** = CA HT − Coût des ventes. **Taux de marge** = Marge brute ÷ CA HT.
- **Valeur du stock (CUMP)** : quantité en stock × CUMP actuel, pour tous les produits.
- **Canal** : **Direct** (commandes et factures saisies au bureau, factures sans commande comprises), **Comptoir** (ventes de l'écran Vente comptoir). Le canal WooCommerce n'apparaît que s'il a du chiffre.
- **Rupture** : produit actif avec un seuil minimum, dont le disponible (en stock − réservé) est à 0 ou moins. **Sous le seuil** : disponible supérieur à 0 mais inférieur ou égal au seuil minimum.
- **Créances clients** : reste à encaisser sur les factures clients émises. **Échu** : partie dont la date d'échéance est dépassée.
- **Dettes fournisseurs** : reste à payer sur les factures fournisseur validées. **Échu** : échéance dépassée.
- **Livraisons** : les expéditions (voir [livraisons.md](livraisons.md)). **Expéditions du jour** = expéditions dont la **Date prévue** est aujourd'hui (« dont N livrées ») ; **En retard** = expéditions encore **À préparer**, **Prête** ou **En cours de livraison** après leur date prévue ; **En échec** = expéditions en **Échec** qui attendent une décision (reprogrammer ou remettre en stock) ; **Fonds à remettre** = argent encaissé à la livraison (contre-remboursement) par les livreurs et transporteurs, pas encore remis.

## 3. Procédures pas à pas

### 3.1 Lire le tableau de bord

1. Connectez-vous : le **Tableau de bord** s'ouvre directement (ou menu **Vue d'ensemble › Tableau de bord**).
2. La première ligne affiche les cartes **CA du jour**, **CA du mois**, **CA de l'année**, **Marge brute du mois**, **Marge brute de l'année** et **Valeur du stock (CUMP)**. Sous chaque montant, la valeur de la période précédente ; en haut à droite, l'évolution en %.
3. Le graphique **CA des 30 derniers jours** montre le CA HT jour par jour ; passez la souris sur un point pour voir le montant exact. En arabe, le temps se lit de droite à gauche et l'axe des montants est à droite.
4. **CA par canal (mois)** répartit le CA du mois entre **Direct** et **Comptoir**, avec le pourcentage de chaque canal.
5. **Les 10 produits les plus vendus du mois** classe les produits par CA HT net du mois, avec la quantité : les lignes des avoirs émis ce mois sont déduites du produit concerné (montant et quantité), comme pour le **CA du mois**. Exemple : gants facturés 3 900,00 MAD HT et avoir de 110,00 MAD HT sur ces gants → 3 790,00 MAD ; la somme du top ne dépasse donc jamais le CA du mois.

### 3.2 Traiter une alerte

1. Bloc **Alertes stock** : cliquez sur le compteur **Ruptures** ou **Sous le seuil** pour ouvrir **Stock › Niveaux de stock** déjà filtré, ou **Voir tout** pour **Stock › Alertes**.
2. Bloc **Lots proches de la péremption** : compteurs **≤ 30 jours**, **≤ 60 jours**, **≤ 90 jours**, puis les 10 lots les plus proches (les lots déjà périmés encore en stock apparaissent en tête avec le badge **Périmé**). **Voir tout** ouvre **Stock › Alertes**.
3. Bloc **Réceptions en attente** : les commandes fournisseur **Confirmée** ou **Partiellement reçue**, la date prévue la plus proche en premier. Cliquez sur une commande pour l'ouvrir et lancer la réception.
4. Bloc **Sessions de caisse ouvertes** : caisse, numéro de session, qui l'a ouverte et quand, et les **Espèces attendues** dans le tiroir. Cliquez pour ouvrir la session.
5. Blocs **Créances clients** et **Dettes fournisseurs** : **Voir tout** ouvre **Ventes › Factures** filtré sur les factures échues, ou **Achats › Factures fournisseur** filtré sur le statut Validé.
6. Bloc **Livraisons** : cliquez sur **Expéditions du jour** pour ouvrir **Livraisons › Expéditions**, sur **En retard** ou **En échec** pour la même liste déjà filtrée, et sur **Fonds à remettre** pour les expéditions dont l'argent encaissé attend sa remise. Traitez ensuite la remise dans **Livraisons › Remises des fonds**.

### 3.3 Si la page ne charge pas

Le message **Impossible de charger les données.** s'affiche avec le bouton **Réessayer** : cliquez dessus. Pendant le chargement, des blocs gris animés occupent la place des cartes.

## 4. Règles métier et calculs

### 4.1 CA du jour et comparaison

Aujourd'hui, deux factures émises : 1 200,00 MAD HT et 800,00 MAD HT, et un avoir émis de 150,00 MAD HT.
- **CA du jour** = 1 200,00 + 800,00 − 150,00 = **1 850,00 MAD**.
- Hier : 1 480,00 MAD. Évolution = (1 850 − 1 480) ÷ 1 480 = **+25 %** (flèche verte).

### 4.2 Comparaison du mois « à date »

Le 15 mars, **CA du mois** = CA du 1er au 15 mars. Il est comparé au CA du 1er au 15 février (**Mois précédent à date**), pas au mois de février entier. Le 31 mars, la comparaison s'arrête au dernier jour de février (28 ou 29).

### 4.3 Marge brute

Ce mois-ci : CA HT = 50 000,00 MAD. Sorties de stock du mois au CUMP : 30 000,00 MAD ; un retour client remis en stock : 500,00 MAD.
- **Coût des ventes** = 30 000,00 − 500,00 = **29 500,00 MAD**.
- **Marge brute** = 50 000,00 − 29 500,00 = **20 500,00 MAD**.
- **Taux de marge** = 20 500 ÷ 50 000 = **41 %**.

Le CUMP utilisé est celui **du jour de la sortie** : si un gant valait 1,20 MAD au CUMP lors de la livraison et 1,35 MAD aujourd'hui, la marge de la livraison reste calculée avec 1,20 MAD.

Limites à connaître :
- Le CA compte à la date de la **facture**, le coût à la date de la **sortie de stock**. Une livraison du 30 facturée le 2 du mois suivant met le coût dans un mois et le CA dans l'autre.
- Une facture saisie directement (sans bon de livraison) n'a pas de sortie de stock : elle ajoute du CA sans coût.
- Un avoir sans remise en stock réduit le CA mais pas le coût.

### 4.4 Valeur du stock

Produit A : 100 unités × CUMP 12,50 MAD = 1 250,00 MAD. Produit B : 40 unités × CUMP 85,00 MAD = 3 400,00 MAD. **Valeur du stock** = **4 650,00 MAD**.

### 4.5 Rupture et sous le seuil

Seuil minimum 20. En stock 25, réservé 10 → disponible 15 : **Stock bas** (sous le seuil). En stock 10, réservé 10 → disponible 0 : **Rupture**. Un produit sans seuil minimum (0) n'est jamais signalé.

### 4.6 Péremption

Aujourd'hui 2 décembre. Lot L1 expire le 20 décembre (18 jours), L2 le 15 janvier (44 jours), L3 le 20 février (80 jours). Compteurs : **≤ 30 jours** = 1, **≤ 60 jours** = 2, **≤ 90 jours** = 3 (chaque compteur inclut les précédents). Seuls les lots encore en stock comptent.

### 4.7 Créances et dettes

Facture client de 12 000,00 MAD TTC, payée 5 000,00 MAD, avoir 1 000,00 MAD : reste **6 000,00 MAD** dans **Encours**. Si l'échéance est dépassée, ces 6 000,00 MAD comptent aussi dans **Échu**. Les montants de créances et dettes sont **TTC** (ce que le client ou le fournisseur doit réellement).

### 4.8 Espèces attendues

Fond de caisse 500,00 MAD + ventes en espèces 1 320,00 MAD − dépense 80,00 MAD = **1 740,00 MAD** attendus dans le tiroir.

### 4.9 Bloc Livraisons

Aujourd'hui 3 décembre. Cinq expéditions sont prévues aujourd'hui, dont deux déjà **Livrée** → **Expéditions du jour** 5, « dont 2 livrées ». Une expédition du 2 décembre est encore **En cours de livraison** → **En retard** 1. Le livreur a encaissé 1 230,00 MAD (Clinique Atlas) et 480,00 MAD (Cabinet Dr Benali) en contre-remboursement, non encore remis → **Fonds à remettre** **1 710,00 MAD**, « 2 expéditions ». Les expéditions **Annulée** ne comptent jamais.

## 5. Statuts et transitions

Le tableau de bord ne modifie rien. Statuts pris en compte :
- Factures : **Émise**, **Partiellement payée**, **Payée** (CA) ; **Émise** et **Partiellement payée** avec un reste (créances).
- Avoirs : **Émise**.
- Factures fournisseur : **Validé**, **Partiellement payée** avec un reste.
- Commandes fournisseur : **Confirmée**, **Partiellement reçue**.
- Sessions de caisse : **Ouverte**.
- Expéditions : toutes sauf **Annulée** ; **Échec** pour le compteur **En échec**.

## 6. Permissions

| Permission (libellé à l'écran) | Ce qu'elle affiche | Rôles de démonstration |
|---|---|---|
| Voir le tableau de bord | La page elle-même (sinon : « Vous n'avez pas accès à cette page. ») | Tous les rôles de démonstration |
| Voir les ventes | CA du jour/mois/année, graphique 30 jours, CA par canal, Les 10 produits les plus vendus du mois | Administrateur, Commercial, Magasinier, Caissier |
| Voir les ventes **et** Voir la valorisation du stock | Marge brute du mois et de l'année (elle révèle les coûts d'achat) | Administrateur |
| Voir le stock | Alertes stock, Lots proches de la péremption | Tous les rôles de démonstration |
| Voir la valorisation du stock | Valeur du stock (CUMP) | Administrateur |
| Voir les paiements | Créances clients, Dettes fournisseurs | Administrateur, Commercial, Acheteur, Caissier |
| Voir les achats | Réceptions en attente | Administrateur, Acheteur, Magasinier |
| Voir la caisse | Sessions de caisse ouvertes | Administrateur, Caissier |
| Voir les livraisons | Livraisons (expéditions du jour, en retard, en échec, fonds à remettre) | Administrateur, Commercial, Magasinier, Caissier, Comptable |

Si aucun bloc n'est autorisé, la page affiche « Aucun indicateur n'est disponible pour votre rôle. ».

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Impossible de charger les données. | Serveur injoignable ou coupure réseau. | Cliquez sur **Réessayer**. |
| Vous n'avez pas accès à cette page. | Le rôle n'a pas **Voir le tableau de bord**. | Demandez à l'administrateur d'ajouter la permission (**Paramètres › Utilisateurs**). |
| Un bloc attendu n'apparaît pas | Le rôle n'a pas la permission du module (§6). | Faites ajouter la permission au rôle. |
| Le CA du jour ne bouge pas après une vente | La facture est encore en **Brouillon**. | Émettez la facture. |
| Marge négative ou anormalement élevée | Factures saisies sans livraison, ou livraisons et factures sur deux mois différents (§4.3). | Comparez avec **Stock › Mouvements** et **Ventes › Factures** de la période. |

## 8. Liens avec les autres modules

- **Ventes** ([ventes.md](ventes.md)) : factures et avoirs émis alimentent le CA et les créances.
- **Vente comptoir** ([caisse-comptoir.md](caisse-comptoir.md)) : canal **Comptoir**.
- **Stock** ([stock.md](stock.md)) : CUMP, seuils minimum, lots et dates de péremption, valeur du stock.
- **Achats & réception** ([achats-reception.md](achats-reception.md)) : commandes à recevoir, factures fournisseur.
- **Trésorerie & paiements** ([tresorerie-paiements.md](tresorerie-paiements.md)) : encaissements, règlements, sessions de caisse.
- **Livraisons** ([livraisons.md](livraisons.md)) : expéditions, tournées et remises des fonds du bloc **Livraisons**.

## 9. FAQ

**Le CA est-il TTC ou HT ?** HT. Seuls les blocs Créances et Dettes sont en TTC, car ils montrent l'argent réellement dû.

**Pourquoi le CA du mois baisse alors que j'ai vendu ?** Un avoir émis aujourd'hui se déduit du CA du jour et du mois. Exemple : ventes 3 000,00 MAD, avoir 3 500,00 MAD → CA du jour = −500,00 MAD.

**Pourquoi le mois précédent n'est pas le mois entier ?** Pour comparer des périodes de même longueur : le 10 du mois est comparé au 1er-10 du mois précédent (§4.2).

**Une vente comptoir compte-t-elle tout de suite ?** Oui : la vente comptoir émet la facture immédiatement. Elle apparaît dans **CA du jour** et dans le canal **Comptoir**.

**Les lots périmés apparaissent-ils ?** Oui, en tête de la liste avec le badge **Périmé**, tant qu'ils ont du stock. Sortez-les du stock (**Stock › Ajustements**).

**À quelle date le jour change-t-il ?** Le jour comptable suit l'horloge du serveur (UTC) ; entre minuit et 1 h heure marocaine, la journée affichée peut encore être la veille.

**Pourquoi « Fonds à remettre » ne baisse pas après le retour du livreur ?** Le montant ne baisse qu'à la validation de la remise (**Livraisons › Remises des fonds** → **Valider la remise**). Tant que la remise est en **Brouillon**, ses expéditions restent comptées dans **Fonds à remettre**.
