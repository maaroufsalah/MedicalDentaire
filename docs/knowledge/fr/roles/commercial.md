---
module: role-commercial
titre: Guide du commercial
rôles: [commercial]
mots-clés: [commercial, ventes, devis, commande client, réservation, FEFO, livraison, facture, émettre, encaisser, clients, liste de prix, avoir brouillon, préparer des avoirs, encours, plafond de crédit, disponible, dérogation, envoyer par e-mail, relances, niveau de relance, expédition, livreur, transporteur, frais de livraison, contre-remboursement, en retard]
langue: fr
mis_à_jour: 2026-12-04
---

# Guide du commercial

## Mon rôle
Le commercial suit les clients (cliniques, cabinets, laboratoires, revendeurs), fait les devis, transforme les commandes, facture et encaisse. Rôle de démonstration : **Commercial**.

## Ce que je peux faire
Permissions du rôle **Commercial** :
- **Voir le tableau de bord**.
- **Voir le catalogue** et **Voir le stock** (disponible par produit).
- **Voir les tiers** et **Gérer les tiers** (créer et modifier les clients).
- **Voir les ventes**, **Gérer les devis**, **Gérer les commandes client**, **Livrer (bons de livraison)**, **Facturer**.
- **Préparer des avoirs** : créer un avoir en brouillon depuis une facture (**Créer un avoir**).
- **Voir les paiements** et **Encaisser**.
- **Envoyer des documents par e-mail** : devis, factures, avoirs et relevés (bouton **Envoyer par e-mail**).
- **Relancer les clients (factures échues)** : menu **Ventes → Relances**.
- **Voir les livraisons** et **Gérer les expéditions et transporteurs** : menu **Livraisons** (expéditions, tournées, transporteurs) et bloc **Livraisons** du tableau de bord.

Non inclus par défaut : **Émettre et imputer des avoirs** (comptable ou administrateur), **Déroger au plafond de crédit** (administrateur), **Gérer les prix**, **Gérer les remises des fonds** (caissier, comptable).

## Ma première journée
1. Créer ou vérifier un client : Tiers → Clients → **Nouveau client**. Choisir le **Type** (Cabinet dentaire, Médecin, Clinique, Laboratoire, Revendeur, Particulier), l'**Identifiant fiscal**, la **Condition de paiement**, la **Liste de prix** et le **Plafond de crédit**.
2. Faire un devis : Ventes → Devis → **Nouveau devis**. Choisir d'abord le client (par exemple Clinique Atlas) : les prix viennent de sa liste de prix. Scanner ou choisir les produits, puis **Enregistrer**.
3. **Envoyer par e-mail** (si l'envoi est activé) : langue **Français** ou **Arabe**, vérifier **À** et le message, **Envoyer** ; le devis part en PDF. Puis **Marquer comme envoyé**, et **Accepter** ou **Refuser** selon la réponse.
4. **Transformer en commande** et choisir l'entrepôt : une commande brouillon reprend lignes et prix.
5. Ventes → Commandes client → ouvrir la commande et regarder le bloc « Encours / Plafond / Disponible / Crédit client » du client. **Confirmer** : le stock disponible est réservé, lots à péremption la plus proche en premier. Si la commande fait dépasser le plafond de crédit, la fenêtre « Plafond de crédit dépassé » s'affiche (voir Pièges fréquents).
6. **Préparer la livraison** : un bon de livraison est créé pour le magasin. Une fois le bon de livraison validé, organiser l'envoi : Livraisons → Expéditions → **Nouvelle expédition**, cocher le ou les bons de livraison du client, choisir le **Mode** (**Livreur interne** ou **Transporteur**), la **Date prévue** et le **Créneau**, le **Montant à encaisser** si le client paie à la livraison, puis **Créer l'expédition**.
7. Une fois livrée : **Facturer**. La facture brouillon s'ouvre ; **Émettre** pour lui attribuer son numéro légal (FA-…).
8. À réception du paiement : **Encaisser** sur la facture, choisir le **Mode** (Espèces, Chèque, Virement, Carte bancaire, Contre-remboursement) et **Enregistrer**.

9. Un client renvoie des articles : Ventes → Factures → ouvrir la facture → **Créer un avoir**, saisir les quantités et le **Motif**, cocher le retour en stock si besoin, **Créer**. L'avoir reste en brouillon : « Brouillon : l'émission est faite par un utilisateur habilité (comptable ou administrateur). » Prévenir le comptable.

## Mes tâches quotidiennes
- Suivre les devis en attente et les commandes à confirmer.
- Facturer les livraisons validées : depuis la commande (**Facturer** reprend toutes les livraisons validées) ou depuis le bon de livraison.
- Relancer les impayés : **Ventes → Relances** → cocher **À relancer uniquement**, sélectionner les factures, **Envoyer les relances** (un e-mail par client, niveau suggéré, relevé joint si coché). Exemple : Clinique Atlas, FA-2026-00041 échue depuis 33 jours et jamais relancée → **Niveau 1** ; le niveau 2 sera proposé 15 jours après cette relance. L'historique est dans l'onglet **Relances** du client.
- Surveiller l'encours des gros clients avant de confirmer : fiche client (Tiers → Clients → client, carte « Conditions commerciales ») : **Encours**, **Plafond**, **Disponible**, **Crédit client**.
- Enregistrer les encaissements : Caisse et paiements → Paiements → **Nouvel encaissement**, puis **Imputer automatiquement**.
- Suivre les livraisons : bloc **Livraisons** du tableau de bord (**En retard**, **En échec**). Une expédition en **Échec** : prévenir le client puis **Reprogrammer**, ou **Retour en stock**. Exemple : Clinique Atlas, expédition prévue hier toujours **Prête** → comptée **En retard** ; appeler la clinique, changer la **Date prévue** (**Modifier**).
- Traiter les **demandes de contact** du site vitrine : **Ventes → Demandes de contact** → filtre **Nouvelle** → ouvrir la demande → rappeler ou répondre → **Statut** **En cours** puis **Traitée** (ou **Indésirable**) → **Enregistrer**. Exemple : Cabinet Dr Benali demande un devis de fauteuil le matin → appel dans l'heure, statut **En cours**, devis créé, statut **Traitée**.

## Pièges fréquents
- **Prix inattendu** : choisir le client **avant** d'ajouter les produits, sinon les prix de sa liste ne s'appliquent pas.
- **Commande confirmée = stock réservé** : une commande oubliée bloque du stock. **Annuler la commande** libère les réservations.
- **« Commande déjà en partie livrée : annulation impossible. »**
- **« Stock insuffisant. »** / **« Aucun stock vendable pour cette commande. »** : vérifier le disponible et les lots bloqués ou périmés.
- **Facture émise** : elle ne se modifie plus. Une erreur se corrige par un avoir (**Créer un avoir**) que vous préparez en brouillon ; le comptable ou l'administrateur l'émet.
- **« Plafond de crédit dépassé : encours … + … = … MAD pour un plafond de … MAD. »** : la commande ferait dépasser le plafond du client. Encaisser un règlement du client (son encours baisse), ou demander à un utilisateur habilité (droit « Déroger au plafond de crédit ») de **Valider avec dérogation** avec un motif. Exemple : Cabinet Dr Benali, plafond 20 000,00 MAD, encours 13 500,00 MAD → une commande de 8 000,00 MAD TTC est refusée (21 500,00 MAD), une commande de 6 000,00 MAD passe.
- **Plafond à 0** : cela veut dire **Aucun plafond**, pas « crédit interdit ».
- **Bouton « Envoyer par e-mail » grisé** : l'envoi d'e-mails n'est pas encore activé (Paramètres → E-mail) ; prévenir l'administrateur. Une facture en brouillon ne s'envoie pas : **Émettre** d'abord.
- **Relance à un client sans adresse** (« Pas d'adresse e-mail ») : saisir l'adresse dans la fenêtre, puis la compléter sur la fiche client pour la prochaine fois.
- **Paiement supérieur aux factures** : l'excédent devient une **Avance** sur le compte du client.
- **« Ce bon de livraison n'est pas validé : il ne peut pas être expédié. »** : le magasin doit d'abord valider le bon de livraison (**Valider**).
- **Frais de livraison** : cocher **Facturer les frais au client** sur l'expédition, puis **Facturer les frais** ; sinon les frais restent à la charge de la société.

## Pour aller plus loin
- [Ventes](../modules/ventes.md)
- [Tiers](../modules/tiers.md)
- [Catalogue](../modules/catalogue.md)
- [Trésorerie et paiements](../modules/tresorerie-paiements.md)
- [Tableau de bord](../modules/tableau-de-bord.md)
- [E-mails et relances](../modules/emails-relances.md)
- [Livraisons](../modules/livraisons.md)
- [Site vitrine](../modules/site-vitrine.md)
