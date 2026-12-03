---
module: role-livreur
titre: Guide du livreur
rôles: [livreur]
mots-clés: [livreur, ma tournée, tournée, feuille de route, livraison, livrée, échec, appeler, signature, photo, réceptionnaire, montant encaissé, espèces, chèque, contre-remboursement, remise des fonds, téléphone]
langue: fr
mis_à_jour: 2026-12-03
---

# Guide du livreur

## Mon rôle
Le livreur transporte les colis jusqu'aux clients, fait signer la réception, encaisse l'argent prévu (espèces ou chèque) et rapporte à l'entrepôt l'argent et les colis non livrés. Il travaille depuis son téléphone, sur l'écran **Ma tournée**. Compte de démonstration : **livreur@demo.ma** (« Livreur Démo »).

## Ce que je peux faire
Permission du rôle **Livreur** : **Livrer (ma tournée)**.
- Voir **mes** expéditions du jour dans **Ma tournée** (et celles encore **En cours de livraison** des jours précédents).
- **Appeler** le client, **Démarrer**, confirmer **Livrée** ou signaler un **Échec**.
- **Imprimer ma feuille de route**.

Ce que je ne fais pas : voir les expéditions des autres livreurs, créer ou modifier une expédition, la marquer **Prête**, la reprogrammer, faire un **Retour en stock**, enregistrer la remise des fonds. Le magasinier, le commercial ou le caissier s'en chargent.

## Ma première journée
1. Se connecter sur le téléphone : **Ma tournée** s'ouvre directement. Les arrêts du jour sont dans l'ordre de passage préparé par l'entrepôt.
2. **Imprimer ma feuille de route** (ou la récupérer à l'entrepôt) : elle liste les arrêts, les colis et le total à encaisser.
3. Charger les colis : vérifier le nombre de colis de chaque arrêt.
4. Avant de partir vers un client : **Appeler** pour prévenir, puis **Démarrer**.
5. Chez le client (ex. Cabinet Dr Benali), remettre les colis puis **Livrée** :
   - **Nom du réceptionnaire** ;
   - **Signature** du client sur l'écran (**Effacer** pour recommencer) ou **Photo** ;
   - **Montant encaissé** : il est prérempli avec le montant à encaisser (ex. 120,00 MAD). Corrigez-le si le client a payé un autre montant ;
   - **Mode : Espèces / Chèque** ; pour un chèque, saisir le **N° de chèque**.
6. Si le client est absent ou refuse : **Échec** et écrire le motif (ex. « Cabinet fermé »). Garder les colis.
7. Faire signer la colonne **Nom et signature du client** de la feuille de route à chaque arrêt.
8. Retour à l'entrepôt : remettre l'argent, les chèques et les colis non livrés au caissier. Il vérifie et vise la case **Retour à l'entrepôt : fonds et colis remis (visa)**, puis enregistre la remise des fonds.

## Mes tâches quotidiennes
- Suivre **Ma tournée** arrêt par arrêt.
- Confirmer chaque livraison immédiatement, chez le client.
- Compter l'argent encaissé à la fin de la tournée et le comparer au total de la feuille de route.
- Rendre les fonds et les colis non livrés le jour même.

## Pièges fréquents
- **« Le nom du réceptionnaire et une signature ou une photo sont obligatoires. »** : sans preuve, la livraison ne peut pas être confirmée. Si le client ne peut pas signer, prendre une photo.
- **« Encaissement en espèces ou par chèque uniquement. »** : un livreur n'encaisse ni carte ni virement. Si le client paie par virement, mettre 0 dans **Montant encaissé**.
- **Chèque sans numéro** : le **N° de chèque** est obligatoire.
- **Montant encaissé erroné** : il sert au contrôle à la remise des fonds. Un montant faux crée un écart à justifier.
- **Une expédition n'apparaît pas** : elle est peut-être attribuée à un autre livreur ou prévue un autre jour. Demander à l'entrepôt.

## Pour aller plus loin
- [Livraisons](../modules/livraisons.md)
- [FAQ Livraisons](../faq/livraisons.md)
- [Guide du magasinier](magasinier.md)
- [Guide du caissier](caissier.md)
