---
module: role-acheteur
titre: Guide de l'acheteur
rôles: [acheteur]
mots-clés: [acheteur, achats, commande fournisseur, réception, validation, facture fournisseur, retour fournisseur, règlement, fournisseurs, produits, CUMP]
langue: fr
mis_à_jour: 2026-12-03
---

# Guide de l'acheteur

## Mon rôle
L'acheteur gère les fournisseurs et le catalogue, passe les commandes, valide les réceptions, enregistre les factures fournisseur et les règle. Rôle de démonstration : **Purchasing**.

## Ce que je peux faire
Permissions du rôle **Purchasing** :
- **Voir le tableau de bord**.
- **Voir le catalogue** et **Gérer les produits** (création, modification, variantes, codes-barres).
- **Voir les tiers** et **Gérer les tiers** (fiches fournisseurs et clients).
- **Voir le stock**.
- **Voir les achats**, **Gérer les commandes fournisseur**, **Réceptionner la marchandise**, **Valider une réception**.
- **Gérer les factures fournisseur** et **Gérer les retours fournisseur**.
- **Voir les paiements** et **Décaisser** (règlements fournisseur).
- **Envoyer des documents par e-mail** : bouton **Envoyer par e-mail** sur une commande fournisseur (PDF joint, voir [E-mails et relances](../modules/emails-relances.md)).

Non inclus par défaut : **Gérer les prix** (listes de prix), **Importer des produits**, **Réceptionner sans commande**, **Voir la valorisation du stock**.

## Ma première journée
1. Vérifier les fournisseurs : Tiers → Fournisseurs → **Nouveau fournisseur** si besoin (par exemple Dentalis Maroc), avec **Identifiant fiscal**, **Registre de commerce**, **Condition de paiement**, contacts et adresses.
2. Vérifier les produits : Catalogue → Produits → **Nouveau produit**. Renseigner **Prix de vente HT**, **Prix d'achat HT**, **TVA**, **Stock minimum** / **Stock maximum** et la **Traçabilité** (**Suivi par lot**, **Date de péremption (DLC)**, **Numéros de série**).
3. Créer une commande : Achats → Commandes fournisseur → **Nouvelle commande**. Choisir le **Fournisseur**, l'**Entrepôt**, la **Livraison prévue**, scanner ou choisir les produits, puis **Enregistrer**.
4. **Confirmer** la commande : elle devient réceptionnable.
5. À l'arrivée, après le scan du magasinier : Achats → Réceptions → ouvrir la réception → contrôler les écarts → **Valider**. Le stock et le CUMP sont mis à jour.
6. Depuis la réception validée : **Facture fournisseur** pour la créer, puis la valider.
7. Régler : Achats → Factures fournisseur → ouvrir la facture → **Régler**, ou Caisse et paiements → Paiements → **Nouveau décaissement**.

## Mes tâches quotidiennes
- Surveiller Stock → Alertes (**Stocks bas**, **Ruptures**) pour déclencher les commandes.
- Suivre les commandes **Partiellement reçue** ; **Clôturer** une commande dont le reliquat n'arrivera pas.
- Valider les réceptions scannées par les magasiniers.
- Créer un retour : depuis une réception validée → **Retour fournisseur** → valider (le stock sort).
- Enregistrer et régler les factures fournisseur.

## Pièges fréquents
- **« Seule une commande confirmée peut être réceptionnée. »** : penser à **Confirmer** la commande.
- **« Commande déjà en partie reçue : clôturez-la plutôt que de l'annuler. »** : utiliser **Clôturer**.
- **« Les réceptions doivent venir du même fournisseur. »** : une facture fournisseur regroupe des réceptions d'un seul fournisseur.
- **« Impossible de retourner plus que la quantité reçue. »** : vérifier les quantités de la réception.
- **CUMP** : un prix d'achat erroné sur la réception fausse le coût moyen. Vérifier les prix avant de **Valider**.
- **Chèque ou virement** : le numéro est obligatoire pour enregistrer le règlement.

## Pour aller plus loin
- [Achats et réception](../modules/achats-reception.md)
- [Catalogue](../modules/catalogue.md)
- [Tiers](../modules/tiers.md)
- [Trésorerie et paiements](../modules/tresorerie-paiements.md)
- [Stock](../modules/stock.md)
