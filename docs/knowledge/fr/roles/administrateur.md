---
module: role-administrateur
titre: Guide de l'administrateur
rôles: [administrateur]
mots-clés: [administrateur, paramètres, société, utilisateurs, rôles, permissions, TVA, numérotation, audit, mise en route]
langue: fr
mis_à_jour: 2026-12-02
---

# Guide de l'administrateur

## Mon rôle
L'administrateur met le logiciel en route et le garde en ordre : informations de la société, TVA, utilisateurs, rôles et contrôle du journal d'audit. Dans le logiciel, le rôle s'appelle **Administrator**.

## Ce que je peux faire
- Le rôle **Administrator** a **toutes les permissions**, y compris celles ajoutées plus tard. Tous les menus sont visibles.
- Ce rôle est protégé : il ne peut être ni modifié ni supprimé (message « Le rôle administrateur ne peut pas être modifié. »).
- Je suis le seul, par défaut, à pouvoir : modifier les paramètres, gérer les utilisateurs et les rôles, voir le journal d'audit, gérer les entrepôts, ajuster le stock, valider un inventaire, voir la valorisation du stock, gérer les prix, importer des produits, émettre des avoirs, faire une réception sans commande et gérer les caisses.

## Ma première journée
1. **Se connecter** : saisir l'**Adresse e-mail** et le **Mot de passe**, puis **Se connecter**.
2. **Renseigner la société** : Paramètres → Société. Compléter la **Raison sociale**, le **Nom commercial**, l'**ICE**, l'**Identifiant fiscal (IF)**, le **Registre de commerce (RC)**, la **Patente**, la **CNSS**, l'adresse, la **Banque** et le **RIB**. Ces mentions sont imprimées sur tous les documents. **Enregistrer**.
3. **Vérifier la TVA et les conditions** : Paramètres → TVA & conditions. Onglet **TVA** : les taux 20 % (par défaut), 14 %, 10 %, 7 % et 0 % sont prêts. Onglet **Conditions de paiement** : Comptant, 30 jours, 60 jours, 30 jours fin de mois. Onglet **Numérotation** : ajuster si besoin le **Préfixe** et le **Nombre de chiffres** de chaque type de document.
4. **Créer les entrepôts et emplacements** : Stock → Entrepôts → **Nouvel entrepôt**, puis ajouter les emplacements (stockage, réception, quarantaine, expédition).
5. **Créer les rôles** : Paramètres → Utilisateurs & rôles → onglet **Rôles** → **Ajouter**. Donner un nom (par exemple « Comptable ») et cocher les **Permissions**. Les rôles de démonstration **Warehouse**, **Purchasing**, **Sales** et **Cashier** peuvent servir de modèles.
6. **Créer les utilisateurs** : onglet **Utilisateurs** → **Ajouter**. Saisir nom, **E-mail**, **Mot de passe** (8 caractères minimum, une majuscule, un chiffre), **Langue** et **Rôles**.
7. **Créer une caisse** si l'entreprise vend au comptoir : Caisse & paiements → Sessions de caisse → **Nouvelle caisse**.

## Mes tâches quotidiennes
- Contrôler le **Journal d'audit** (Paramètres → Journal d'audit) avec les filtres **Du** / **Au** : réceptions sans commande, annulations, modifications de prix.
- Valider les **inventaires** comptés par les magasiniers (Stock → Inventaires → ouvrir l'inventaire → **Valider**).
- Passer les **ajustements** de stock (casse, périmés) : Stock → Ajustements → **Nouvel ajustement**.
- Émettre les **avoirs** demandés par les commerciaux : Ventes → Factures → ouvrir la facture → **Faire un avoir**.
- Réinitialiser un mot de passe oublié : Utilisateurs & rôles → ligne de l'utilisateur → **Réinitialiser le mot de passe**.

## Pièges fréquents
- **Un utilisateur ne voit pas un menu** : son rôle n'a pas la permission correspondante. Le menu se limite à ce que le rôle autorise.
- **« Retirez d'abord ce rôle de ses utilisateurs. »** : un rôle encore attribué ne peut pas être supprimé.
- **« Vous ne pouvez pas désactiver votre propre compte. »** : passer par un autre administrateur.
- **Numérotation** : le compteur ne recule jamais. Ne pas modifier le préfixe en cours d'année sans raison.
- **Garder au moins deux administrateurs** pour ne jamais être bloqué.

## Pour aller plus loin
- [Paramètres](../modules/parametres.md)
- [Stock](../modules/stock.md)
- [Catalogue](../modules/catalogue.md)
- [Caisse et comptoir](../modules/caisse-comptoir.md)
- [Tableau de bord](../modules/tableau-de-bord.md)
