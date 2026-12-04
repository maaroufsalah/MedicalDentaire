---
module: role-caissier
titre: Guide du caissier
rôles: [caissier]
mots-clés: [caissier, caisse, comptoir, vente comptoir, plein écran, session, fond de caisse, payer, monnaie, ticket, facture, ICE, retour, avoir, mettre en attente, rappeler, raccourcis, F9, clôture, écart, numéro de série]
langue: fr
mis_à_jour: 2026-12-04
---

# Guide du caissier

## Mon rôle
Le caissier ouvre la caisse, vend au comptoir, encaisse, traite les retours et clôture en fin de journée en comptant le tiroir. Rôle de démonstration : **Cashier**.

## Ce que je peux faire
Permissions du rôle **Cashier** :
- **Vendre au comptoir** (Caisse et paiements → Vente comptoir), retrouver et réimprimer un ticket, transformer un ticket en facture (Caisse et paiements → Tickets de caisse).
- **Faire des retours au comptoir** : reprendre un article et rembourser en espèces, par carte ou en avoir client.
- **Voir la caisse** et **Ouvrir / fermer la caisse** (Caisse et paiements → Sessions de caisse).
- **Voir les paiements** et **Encaisser**.
- **Voir les livraisons** et **Gérer les remises des fonds** (Livraisons → Remises des fonds). Voir [Livraisons](../modules/livraisons.md).
- **Voir le catalogue**, **Voir les tiers**, **Voir le stock**, **Voir les ventes** (consultation).

Non inclus : **Gérer les caisses** et **Paramètres › Caisse** (modes de paiement, montants rapides, impression) : c'est l'administrateur.

## Ma première journée
1. Se connecter, puis Caisse et paiements → **Vente comptoir**. L'écran de caisse s'ouvre en plein écran. Si l'écran affiche **Caisse fermée**, cliquer **Ouvrir la caisse**.
2. Compter les espèces du tiroir et saisir le **Fond de caisse**.
3. Ajouter les articles : scanner (le scanner marche à tout moment), ou toucher une catégorie puis l'article. Pour un article décliné, choisir la taille et la couleur dans la grille (les cases grisées sont épuisées).
4. Pour un article suivi par numéro de série, scanner le numéro de chaque unité.
5. Facultatif : **Client** (F3), par exemple Pharmacie Al Amal ; les prix sont recalculés selon sa liste de prix.
6. **Payer** (F9). Garder **Ticket**, ou choisir **Facture** si le client a un ICE.
7. Taper le montant reçu au pavé puis toucher **Espèces** (ou un montant rapide 100 / 200 / 500). Exemple : à payer 134,40 MAD, reçu 200,00 MAD → **Monnaie à rendre** 65,60 MAD.
8. **Valider** (F9). Le ticket s'imprime ; **Nouvelle vente**.
9. En fin de journée : **Quitter la caisse** (ouvre la session) → **Clôturer la caisse**, saisir les **Espèces comptées**. L'**Écart** est enregistré.

## Mes tâches quotidiennes
- Ouvrir la caisse avec le fond de caisse.
- Vendre, y compris en paiement mixte (carte puis espèces) : le droit de timbre ne porte que sur la part en espèces.
- Mettre un ticket **en attente** (F5) pour servir un autre client, puis le **Rappeler** (F6).
- Appliquer une **Remise** (F4) à une ligne ou à tout le ticket.
- Traiter un **Retour** (F8) : scanner le ticket, choisir les articles, rembourser. Exemple : 1 boîte sur 3 à 45,00 HT avec 10 % de remise → avoir de 48,60 MAD TTC.
- Réimprimer un ticket ou le transformer en facture depuis l'**Historique** (F7).
- Enregistrer les dépenses, apports et retraits d'espèces sur la session (**Mouvement**).
- Clôturer avec comptage.

## Raccourcis clavier
**F1** aide · **F2** recherche · **F3** client · **F4** remise · **F5** mettre en attente · **F6** rappeler · **F7** historique · **F8** retour · **F9** payer / valider · **F10** quantité · **F11** plein écran · **F12** réimprimer le dernier ticket · **Échap** fermer la fenêtre.

## Pièges fréquents
- **« Une facture exige un client avec un ICE. »** : choisir un client qui a un ICE, ou faire un ticket.
- **« Un avoir conservé exige un client identifié (pas le client comptoir). »** : rembourser en espèces ou par carte.
- **« Pas assez d'espèces dans la caisse. »** : un remboursement, un retrait ou une dépense ne peut pas dépasser les espèces présentes.
- **« Le numéro de série … est déjà dans le panier. »** : chaque unité a son propre numéro.
- **Le droit de timbre n'est pas rendu** lors d'un retour.
- **Ticket en attente** : il reste sur le poste et n'est pas une vente ; pensez à le rappeler ou à le supprimer.
- **Écart de caisse** : compter deux fois avant de clôturer ; l'écart est définitif.

## Pour aller plus loin
- [Vente comptoir](../modules/caisse-comptoir.md)
- [Trésorerie et paiements](../modules/tresorerie-paiements.md)
- [Livraisons](../modules/livraisons.md)
- [Catalogue](../modules/catalogue.md)
