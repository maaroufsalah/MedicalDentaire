---
module: role-responsable-stock
titre: Guide du responsable stock
rôles: [responsable stock]
mots-clés: [responsable stock, chef de magasin, valider un ajustement, ajustement, valider un inventaire, inventaire, écart, valorisation, CUMP, réception, valider une réception, transfert, rappel de lot, blocage, en attente de validation]
langue: fr
mis_à_jour: 2026-12-03
---

# Guide du responsable stock

## Mon rôle
Le responsable stock garantit que le stock affiché est juste et bien valorisé. Il fait tout ce que fait le magasinier (réception, préparation, transferts, comptages) et, en plus, **valide les inventaires** et **valide les ajustements** de stock préparés par l'équipe. Il voit la valeur du stock au coût moyen (CUMP). Rôle de démonstration : **Responsable stock** (utilisateur « Responsable stock Démo », stock@demo.ma).

## Ce que je peux faire
Permissions du rôle **Responsable stock** :
- **Voir le tableau de bord**.
- **Voir le catalogue** et **Imprimer des étiquettes** (Catalogue → Produits, Étiquettes).
- **Voir les tiers** (clients et fournisseurs, en lecture).
- **Voir le stock** : Niveaux de stock, Mouvements, Alertes, Entrepôts.
- **Ajuster le stock** et **Valider un ajustement** (Stock → Ajustements).
- **Transférer du stock** (Stock → Transferts).
- **Compter le stock (inventaire)** et **Valider un inventaire** (Stock → Inventaires).
- **Voir la valorisation du stock** : colonnes **CUMP** et **Valeur**, total **Valeur du stock (CUMP)**.
- **Gérer les rappels de lot** (Stock → Rappel de lot) : rechercher un lot, le **Bloquer** ou le **Débloquer**.
- **Voir les achats**, **Réceptionner la marchandise** et **Valider une réception** (Achats → Réceptions).
- **Voir les ventes** et **Livrer (bons de livraison)** (Ventes → Bons de livraison).

Ce que ce rôle **ne fait pas** par défaut : gérer les entrepôts, passer des commandes fournisseur, saisir les factures fournisseur, vendre, facturer, encaisser. L'administrateur, l'acheteur ou le commercial s'en chargent.

## Ma première journée
1. Se connecter avec son compte, puis ouvrir Stock → Entrepôts pour repérer les entrepôts et leurs emplacements (stockage, réception, quarantaine).
2. Ouvrir Stock → Niveaux de stock : colonnes **Physique**, **Réservé**, **Disponible**, **CUMP** et **Valeur** ; noter le total **Valeur du stock (CUMP)**.
3. Ouvrir Stock → Ajustements : repérer les ajustements en **Brouillon** préparés par l'équipe. Ouvrir un ajustement, contrôler l'**Entrepôt**, le **Motif** (par exemple « Casse » ou « Péremption »), les lignes (**Emplacement**, **Lot**, **Quantité**, sens **Entrée** / **Sortie**), puis cliquer **Valider** et confirmer « Valider et mouvementer le stock ? ».
4. Ouvrir Stock → Inventaires : ouvrir l'inventaire **En cours** compté par les magasiniers, regarder le nombre d'**écart(s)** et les lignes surlignées (colonne **Écart** en vert pour un surplus, en rouge pour un manque). Si un écart paraît anormal, faire recompter l'emplacement. Puis **Valider** → « Valider l'inventaire et corriger le stock ? ».
5. Ouvrir Stock → Alertes : **Ruptures**, **Stocks bas**, **Péremptions à venir** (orange à 30 jours ou moins, rouge **Périmé**).
6. Préparer la sortie des lots périmés : Stock → Ajustements → **Nouvel ajustement**, **Motif** « Péremption », scanner les boîtes, sens **Sortie**, **Enregistrer** puis **Valider**.
7. Ouvrir Achats → Écarts de prix d'achat pour comprendre pourquoi un CUMP a changé sans nouvelle réception (facture fournisseur à un autre prix, remise fournisseur).

## Mes tâches quotidiennes
- Valider les ajustements en attente (Stock → Ajustements). Un collègue qui peut seulement préparer un ajustement voit « En attente de validation par le responsable stock. » à la place du bouton **Valider** : c'est à vous de le faire.
- Valider les inventaires tournants comptés dans la journée (Stock → Inventaires).
- Valider les réceptions que l'équipe n'a pas terminées (Achats → Réceptions, statut **Brouillon**) après contrôle des lots, DLC et écarts.
- Suivre les alertes de péremption et de rupture (Stock → Alertes) et prévenir l'acheteur.
- En cas de rappel fournisseur : Stock → Rappel de lot, rechercher le lot, **Bloquer**, puis consulter les clients livrés.
- Contrôler la valeur du stock (Stock → Niveaux de stock) avant chaque clôture de mois.

## Calculs utiles
- **Écart d'inventaire** : CUMP des gants nitrile M = 48,00 MAD ; théorique 120, compté 117 → écart −3, perte de 3 × 48,00 = **144,00 MAD**. Les écarts sont valorisés au CUMP du moment, qui ne change pas.
- **Ajustement** : une sortie « Casse » de 5 boîtes à un CUMP de 110,00 MAD fait baisser la valeur du stock de **550,00 MAD**. Le CUMP reste 110,00 MAD.
- **CUMP corrigé par une facture fournisseur** : 100 unités reçues à 10,00 MAD, 60 déjà vendues, facture à 11,00 MAD → CUMP **11,00 MAD** sur les 40 restantes (revalorisation 40,00 MAD) ; les 60,00 MAD des unités vendues vont en écart de prix d'achat.

## Pièges fréquents
- **Valider sans contrôler** : un ajustement ou un inventaire validé est définitif. Pour corriger, il faut un nouvel ajustement en sens inverse.
- **« Stock insuffisant. »** à la validation d'un ajustement ou d'un inventaire : une partie du stock est réservée pour des commandes, ou un mouvement a eu lieu entre-temps. Vérifier dans Stock → Niveaux de stock.
- **« Un inventaire est déjà ouvert pour cet entrepôt. »** : terminer ou annuler l'inventaire en cours.
- **Inventaire total** : tout ce qui n'est pas compté est mis à zéro à la validation. Vérifier que toutes les zones ont été comptées avant de **Valider**.
- **Lot bloqué ou périmé** : il ne sort que par transfert (quarantaine) ou par ajustement de sortie (destruction).

## Pour aller plus loin
- [Stock](../modules/stock.md)
- [Achats et réception](../modules/achats-reception.md)
- [Ventes](../modules/ventes.md)
- [Catalogue](../modules/catalogue.md)
- [Guide du magasinier](magasinier.md)
- [FAQ Stock et coûts](../faq/stock-et-couts.md)
