---
module: role-commercial
titre: Guide du commercial
rôles: [commercial]
mots-clés: [commercial, ventes, devis, commande client, réservation, FEFO, livraison, facture, émettre, encaisser, clients, liste de prix, avoir brouillon, préparer des avoirs, encours, plafond de crédit, disponible, dérogation]
langue: fr
mis_à_jour: 2026-12-03
---

# Guide du commercial

## Mon rôle
Le commercial suit les clients (cliniques, cabinets, laboratoires, revendeurs), fait les devis, transforme les commandes, facture et encaisse. Rôle de démonstration : **Commercial**.

## Ce que je peux faire
Permissions du rôle **Commercial** :
- **Voir le tableau de bord**.
- **Voir le catalogue** et **Voir le stock** (disponible par produit).
- **Voir les tiers** et **Gérer les tiers** (créer et modifier les clients).
- **Voir les ventes**, **Gérer les devis**, **Gérer les commandes**, **Livrer**, **Facturer**.
- **Préparer des avoirs** : créer un avoir en brouillon depuis une facture (**Faire un avoir**).
- **Voir les paiements** et **Encaisser**.

Non inclus par défaut : **Émettre et affecter des avoirs** (comptable ou administrateur), **Dérogation plafond** (administrateur), **Gérer les prix**.

## Ma première journée
1. Créer ou vérifier un client : Tiers → Clients → **Nouveau client**. Choisir le **Type** (Cabinet dentaire, Médecin, Clinique, Laboratoire, Revendeur, Particulier), l'**Identifiant fiscal**, la **Condition de paiement**, la **Liste de prix** et le **Plafond de crédit**.
2. Faire un devis : Ventes → Devis → **Nouveau devis**. Choisir d'abord le client (par exemple Clinique Atlas) : les prix viennent de sa liste de prix. Scanner ou choisir les produits, puis **Enregistrer**.
3. **Marquer envoyé**, puis **Accepter** ou **Refuser** selon la réponse.
4. **Transformer en commande** et choisir l'entrepôt : une commande brouillon reprend lignes et prix.
5. Ventes → Commandes client → ouvrir la commande et regarder le bloc « Encours / Plafond / Disponible / Crédit client » du client. **Confirmer** : le stock disponible est réservé, lots à péremption la plus proche en premier. Si la commande fait dépasser le plafond de crédit, la fenêtre « Plafond de crédit dépassé » s'affiche (voir Pièges fréquents).
6. **Préparer la livraison** : un bon de livraison est créé pour le magasin.
7. Une fois livrée : **Facturer**. La facture brouillon s'ouvre ; **Émettre** pour lui attribuer son numéro légal (FA-…).
8. À réception du paiement : **Encaisser** sur la facture, choisir le **Mode** (Espèces, Chèque, Virement, Carte, Contre-remboursement) et **Enregistrer**.

9. Un client renvoie des articles : Ventes → Factures → ouvrir la facture → **Faire un avoir**, saisir les quantités et le **Motif**, cocher le retour en stock si besoin, **Créer**. L'avoir reste en brouillon : « Brouillon : l'émission est faite par un utilisateur habilité (comptable ou administrateur). » Prévenir le comptable.

## Mes tâches quotidiennes
- Suivre les devis en attente et les commandes à confirmer.
- Facturer les livraisons validées : depuis la commande (**Facturer** reprend toutes les livraisons validées) ou depuis le bon de livraison.
- Relancer les impayés : Ventes → Factures → filtre **En retard uniquement**.
- Surveiller l'encours des gros clients avant de confirmer : fiche client (Tiers → Clients → client, carte « Conditions commerciales ») : **Encours**, **Plafond**, **Disponible**, **Crédit client**.
- Enregistrer les encaissements : Caisse & paiements → Paiements → **Encaissement**, puis **Imputer automatiquement**.

## Pièges fréquents
- **Prix inattendu** : choisir le client **avant** d'ajouter les produits, sinon les prix de sa liste ne s'appliquent pas.
- **Commande confirmée = stock réservé** : une commande oubliée bloque du stock. **Annuler la commande** libère les réservations.
- **« Commande déjà en partie livrée : annulation impossible. »**
- **« Stock insuffisant. »** / **« Aucun stock vendable pour cette commande. »** : vérifier le disponible et les lots bloqués ou périmés.
- **Facture émise** : elle ne se modifie plus. Une erreur se corrige par un avoir (**Faire un avoir**) que vous préparez en brouillon ; le comptable ou l'administrateur l'émet.
- **« Plafond de crédit dépassé : encours … + … = … MAD pour un plafond de … MAD. »** : la commande ferait dépasser le plafond du client. Encaisser un règlement du client (son encours baisse), ou demander à un utilisateur habilité (dérogation plafond) de **Forcer avec dérogation** avec un motif. Exemple : Cabinet Dr Benali, plafond 20 000,00 MAD, encours 13 500,00 MAD → une commande de 8 000,00 MAD TTC est refusée (21 500,00 MAD), une commande de 6 000,00 MAD passe.
- **Plafond à 0** : cela veut dire **Aucun plafond**, pas « crédit interdit ».
- **Paiement supérieur aux factures** : l'excédent devient une **Avance** sur le compte du client.

## Pour aller plus loin
- [Ventes](../modules/ventes.md)
- [Tiers](../modules/tiers.md)
- [Catalogue](../modules/catalogue.md)
- [Trésorerie et paiements](../modules/tresorerie-paiements.md)
- [Tableau de bord](../modules/tableau-de-bord.md)
