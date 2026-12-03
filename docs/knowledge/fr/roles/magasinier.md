---
module: role-magasinier
titre: Guide du magasinier
rôles: [magasinier]
mots-clés: [magasinier, réception, scan, GS1, lot, DLC, numéro de série, livraison, préparation, transfert, inventaire, étiquettes, rappel de lot, valider une réception, ajustement, responsable stock]
langue: fr
mis_à_jour: 2026-12-03
---

# Guide du magasinier

## Mon rôle
Le magasinier reçoit la marchandise, la range, prépare les livraisons, déplace le stock et réalise les comptages. Presque tout se fait au **scan**. Rôle de démonstration : **Magasinier**.

## Ce que je peux faire
Permissions du rôle **Magasinier** :
- **Voir le catalogue** et **Imprimer des étiquettes** (Catalogue → Produits, Étiquettes).
- **Voir les tiers** (clients et fournisseurs, en lecture).
- **Voir le stock** : Niveaux de stock, Mouvements, Alertes, Entrepôts.
- **Transférer du stock** (Stock → Transferts).
- **Compter le stock (inventaire)** (Stock → Inventaires).
- **Gérer les rappels de lot** (Stock → Rappel de lot).
- **Voir les achats**, **Réceptionner la marchandise** et **Valider une réception** (Achats → Réceptions).
- **Voir les ventes** et **Livrer (bons de livraison)** (Ventes → Bons de livraison).
- **Voir les livraisons** et **Gérer les expéditions et transporteurs** : bouton **Expédier** sur un bon validé, expéditions, tournées et feuilles de route (Livraisons). Voir [Livraisons](../modules/livraisons.md).

Ce que ce rôle **ne fait pas** par défaut : valider un inventaire, préparer ou valider un ajustement de stock, voir la valeur du stock. Le **responsable stock** (ou l'administrateur) s'en charge : voir [Guide du responsable stock](responsable-stock.md).

## Ma première journée
1. Se connecter, puis ouvrir Stock → Entrepôts pour repérer les entrepôts et emplacements.
2. Ouvrir Stock → Niveaux de stock : colonnes **Physique**, **Réservé**, **Disponible** par produit et lot.
3. **Réceptionner une commande** : Achats → Commandes fournisseur → ouvrir la commande confirmée (par exemple de Dentalis Maroc) → **Réceptionner**.
4. Saisir le **N° BL fournisseur** et choisir l'**Emplacement de rangement**.
5. Scanner chaque article dans « Scannez les articles reçus… ». Un code GS1 remplit automatiquement le lot et la DLC. Pour un produit suivi par série, **Ajouter un n° de série…** pour chaque unité.
6. En cas de problème, indiquer l'**Écart** (Manquant, Excédent, Endommagé, Non conforme), le **Motif** et une **Photo**.
7. Cliquer **Valider** puis confirmer « Valider la réception ? » : le stock entre et le coût moyen est recalculé. Imprimer ensuite les **Étiquettes** proposées.
8. **Préparer une livraison** : Ventes → Bons de livraison → ouvrir le bon. Les lignes indiquent l'emplacement et le lot à prendre (FEFO). Scanner chaque article (« Scannez chaque article préparé… »), suivre la barre de progression, puis **Valider**.

## Mes tâches quotidiennes
- Réceptions du jour au scan et validation (Achats → Réceptions).
- Préparation et validation des bons de livraison (Ventes → Bons de livraison).
- Consultation de Stock → Alertes : **Ruptures**, **Stocks bas**, **Péremptions à venir** (J-90, J-30, J-0).
- Transferts entre entrepôts : Stock → Transferts → **Nouveau transfert**, choisir **Depuis** / **Vers**, scanner les produits ; les lots sont proposés en FEFO.
- Inventaires tournants : Stock → Inventaires → **Nouvel inventaire** → **Inventaire tournant** → **Démarrer**. Scanner d'abord l'emplacement, puis les produits. Le responsable stock valide l'inventaire.
- Casse ou produit périmé à détruire : prévenir le responsable stock, qui prépare et valide l'ajustement (Stock → Ajustements).
- Étiquettes : Catalogue → Étiquettes, choisir le **Format**, puis **Générer le PDF** ou **Télécharger le ZPL**.

## Pièges fréquents
- **« Numéro de lot obligatoire pour ce produit. »** / **« Date de péremption obligatoire. »** : scanner le code GS1 complet ou saisir lot et DLC à la main.
- **« Ce lot existe déjà avec une autre date de péremption. »** : vérifier l'étiquette fournisseur, signaler l'écart.
- **« Produit absent de ce bon de livraison (ou déjà entièrement préparé). »** : mauvais article scanné ou quantité déjà atteinte.
- **Préparation incomplète** : si tout n'a pas été préparé, seules les quantités préparées sont livrées ; le reste reste à livrer sur la commande.
- **« Lot bloqué. »** / **« Lot périmé : vente impossible. »** : ne pas livrer ce lot, prévenir le responsable.
- **Valider une réception trop vite** : la validation est définitive (stock et coût). Vérifier lots, DLC, écarts et motifs avant de cliquer **Valider** ; une erreur ne se corrige ensuite que par un retour fournisseur.
- **Inventaire total** : tout ce qui n'est pas compté sera mis à zéro à la validation. En cas de doute, choisir **Inventaire tournant**.

## Pour aller plus loin
- [Guide du responsable stock](responsable-stock.md)
- [Achats et réception](../modules/achats-reception.md)
- [Stock](../modules/stock.md)
- [Ventes](../modules/ventes.md)
- [Livraisons](../modules/livraisons.md)
- [Catalogue](../modules/catalogue.md)
