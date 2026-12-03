---
module: role-caissier
titre: Guide du caissier
rôles: [caissier]
mots-clés: [caissier, caisse, comptoir, vente comptoir, session, fond de caisse, encaisser, monnaie, ticket, clôture, écart, numéro de série]
langue: fr
mis_à_jour: 2026-12-03
---

# Guide du caissier

## Mon rôle
Le caissier ouvre la caisse, vend au comptoir, encaisse et clôture en fin de journée en comptant le tiroir. Rôle de démonstration : **Cashier**.

## Ce que je peux faire
Permissions du rôle **Cashier** :
- **Vendre au comptoir** (Caisse et paiements → Vente comptoir).
- **Voir la caisse** et **Ouvrir / fermer la caisse** (Caisse et paiements → Sessions de caisse).
- **Voir les paiements** et **Encaisser**.
- **Voir les livraisons** et **Gérer les remises des fonds** : enregistrer et valider l'argent rendu par les livreurs et les transporteurs (Livraisons → Remises des fonds). Voir [Livraisons](../modules/livraisons.md).
- **Voir le catalogue**, **Voir les tiers**, **Voir le stock**, **Voir les ventes** (consultation).

Non inclus : **Gérer les caisses** (créer ou modifier une caisse). C'est l'administrateur qui crée les caisses.

## Ma première journée
1. Se connecter, puis ouvrir Caisse et paiements → Vente comptoir. Si l'écran affiche **Caisse fermée**, cliquer sur **Ouvrir la caisse**.
2. Compter les espèces du tiroir et saisir le **Fond de caisse**.
3. Scanner les articles (« Scannez un article… »). Ajuster les quantités avec **Augmenter** / **Diminuer**.
4. Pour un article suivi par numéro de série, scanner le numéro de chaque unité.
5. Facultatif : choisir le **Client** (par exemple Pharmacie Al Amal) ; les prix du panier sont recalculés selon sa liste de prix. Sinon la vente est au **Client comptoir (anonyme)**.
6. Saisir le **Montant reçu** (ou **Montant exact**). La **Monnaie à rendre** s'affiche. Exemple : à payer 133,20 MAD, reçu 200 MAD → monnaie 66,80 MAD.
7. **Encaisser** (ou touche F9). La vente est enregistrée : **Imprimer le ticket**, puis **Nouvelle vente**.
8. En fin de journée : Caisse et paiements → Sessions de caisse → **Voir la session** → **Clôturer la caisse**, saisir les **Espèces comptées**. L'**Écart** est enregistré.

## Mes tâches quotidiennes
- Ouvrir la caisse avec le fond de caisse.
- Vendre au comptoir, y compris en paiement fractionné : **+ Payer le reste avec un autre mode**.
- Enregistrer les sorties et entrées d'espèces hors vente : sur la session, **Mouvement** → **Dépense**, **Apport** ou **Retrait**, avec motif.
- Consulter les **Ventes et encaissements par mode** de la session.
- Clôturer avec comptage.

## Pièges fréquents
- **« La session de caisse est fermée : ouvrez la caisse. »** : ouvrir la caisse avant de vendre.
- **« Une session est déjà ouverte sur cette caisse. »** : reprendre la session existante (**Voir la session**).
- **« Carte, chèque ou virement ne peuvent pas dépasser le total. »** : seul le paiement en espèces peut dépasser (monnaie rendue).
- **« Pas assez d'espèces dans la caisse. »** : un retrait ou une dépense ne peut pas dépasser les espèces présentes.
- **« Le numéro de série … est déjà dans le panier. »** : chaque unité a son propre numéro.
- **Écart de caisse** : compter deux fois avant de clôturer ; l'écart est définitif.

## Pour aller plus loin
- [Caisse et comptoir](../modules/caisse-comptoir.md)
- [Trésorerie et paiements](../modules/tresorerie-paiements.md)
- [Livraisons](../modules/livraisons.md)
- [Catalogue](../modules/catalogue.md)
