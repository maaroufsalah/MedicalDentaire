---
module: journal-activite
titre: Journal d'activité et historique des fiches — qui a fait quoi, quand, sur quel document
rôles: [administrateur, comptable, magasinier, responsable-stock, acheteur, commercial, caissier]
mots-clés: [journal d'activité, journal d'audit, audit, historique, traçabilité, qui a fait quoi, modification, ancienne valeur, nouvelle valeur, avant après, prix modifié, validation, annulation, suppression, création, utilisateur, rôle, adresse IP, export Excel, immuable, preuve, contrôle interne, journal des mouvements]
langue: fr
mis_à_jour: 2026-12-04
---

# Journal d'activité

## 1. À quoi il sert

Le **Journal d'activité** garde la trace de tout ce qui se passe dans le logiciel : chaque création, modification, suppression, validation ou annulation, avec **qui** l'a faite (nom et rôle au moment de l'action), **quand** (date et heure), **depuis où** (adresse IP) et **sur quel document ou quelle fiche**.

Chaque action se lit comme une phrase, dans la langue de l'utilisateur :
- « Karim (Magasinier) a validé la réception BR-2026-00008 : 75 Boîte de Gants nitrile M, lot L123, Entrepôt principal / A-01-02 »
- « Sara (Commercial) a modifié « Prix de vente » de Gants nitrile M : 60,00 MAD → 55,00 MAD »
- « Nadia (Comptable) a émis la facture FA-2026-00042 »

On l'utilise pour le contrôle interne (prix modifiés, annulations, dérogations au plafond de crédit, changements de droits), pour répondre à une question (« qui a annulé cette commande ? ») et comme preuve en cas de litige.

Il existe sous deux formes :
- le **Journal d'activité** complet de l'entreprise (menu Paramètres) ;
- l'**Historique** d'une seule fiche ou d'un seul document, en bas de sa page.

## 2. Concepts clés

- **Entrée du journal** : une action sur une fiche ou un document. Une validation de réception de 20 lignes est **une seule** entrée, qui liste ce qui a été reçu.
- **Acteur** : la personne connectée qui a fait l'action, avec son rôle à ce moment-là. Si elle change de nom ou de rôle plus tard, les anciennes entrées gardent ce qui était vrai au moment de l'action. « Système » désigne une action faite par le logiciel lui-même (données de démonstration, traitements automatiques).
- **Avant → après** : pour une modification, chaque information changée apparaît avec son ancienne et sa nouvelle valeur (montants, quantités, dates, statuts, catégorie, fournisseur…). Les mots de passe apparaissent comme « valeur masquée ».
- **Module** : Catalogue, Clients et fournisseurs, Achats, Ventes, Stock, Règlements et caisse, Livraisons, Comptabilité, Utilisateurs et rôles, Paramètres.
- **Type d'action** : **Création**, **Modification**, **Suppression**, **Validation / statut** (valider, émettre, confirmer, annuler, clôturer, bloquer…), **Autre action** (envoi d'e-mail, mouvement de caisse, import…).
- **Immuable** : aucune entrée ne peut être modifiée ni supprimée, par personne, même un administrateur. Une erreur se corrige sur le document ; la correction devient une nouvelle entrée.

## 3. Procédures pas à pas

### 3.1 Consulter le journal de l'entreprise
1. Menu **Paramètres › Journal d'activité**.
2. Le tableau montre, de la plus récente à la plus ancienne : **Date**, **Utilisateur** (avec son rôle), **Action** (la phrase), **Module** (avec le type d'action).
3. Cliquez la phrase pour ouvrir le document ou la fiche concernée.
4. Cliquez **Détails** sous la phrase pour voir chaque valeur avant → après et chaque ligne (produits ajoutés ou retirés, quantités, lots, emplacements).
5. Cliquez un titre de colonne (**Date**, **Utilisateur**, **Module**) pour trier.

### 3.2 Filtrer
- **Tous les utilisateurs** : une personne (y compris un compte désactivé depuis).
- **Tous les modules** : par exemple **Achats** ou **Stock**.
- **Tous les types d'action** : par exemple **Validation / statut** pour ne voir que les validations et annulations.
- **Document ou numéro** : tapez un numéro (« BR-2026-00008 ») ou un nom de fiche (« Gants nitrile ») puis Entrée.
- **Du** / **Au** : la période.
- La zone de recherche trouve aussi un nom d'utilisateur, un rôle ou une adresse IP.

### 3.3 Exporter vers Excel
1. Réglez les filtres.
2. Cliquez **Exporter Excel**.
3. Le fichier `journal-activite.xlsx` contient les colonnes **Date**, **Utilisateur**, **Rôle**, **Module**, **Type d'action**, **Document**, **Action**, **Détail** et **Adresse IP**, rédigées comme à l'écran, dans votre langue. L'export est limité aux 5 000 entrées les plus récentes du filtre : réduisez la période si besoin.

### 3.4 Voir l'historique d'une fiche ou d'un document
1. Ouvrez la fiche (produit, fournisseur) ou le document (devis, commande, bon de livraison, facture, avoir, commande fournisseur, réception, facture fournisseur, retour fournisseur, avoir fournisseur, ajustement, transfert, inventaire, session de caisse, expédition, remise des fonds).
2. En bas de la page, carte **Historique** : cliquez **Afficher l'historique**.
3. Pour un client : onglet **Historique** (à côté de **Fiche** et **Relances**).
4. **Voir plus** charge les actions plus anciennes. L'historique d'un produit inclut celui de ses variantes (prix, références, stock minimum).

## 4. Règles métier et exemples

### 4.1 Ce qui est enregistré
- Toute création, modification et suppression d'une fiche (produit, client, fournisseur, entrepôt, utilisateur, rôle, taux de TVA…) ou d'un document.
- Toute validation et tout changement de statut : réception, bon de livraison, facture, avoir, ajustement, transfert, inventaire, ouverture et clôture de caisse, règlement, annulation, clôture de période.
- Les lignes d'un document sont regroupées dans l'entrée du document (« ligne ajoutée : 10 × Gants nitrile M »), pas dans des entrées séparées.
- Les changements de droits : « rôle attribué : Magasinier », « permission accordée : Valider une réception ».
- Les accès refusés pour raison de sécurité : une session d'un utilisateur de votre société présentée sur l'adresse web d'une autre société (« Karim : accès refusé, session présentée sur l'adresse d'une autre société »). L'application refuse la demande et l'inscrit au journal de votre société.

### 4.2 Exemple : une réception validée
Karim (Magasinier) valide la réception BR-2026-00008 de 75 boîtes de Gants nitrile M, lot L123, rangées en Entrepôt principal / A-01-02. Le journal affiche **une** entrée :
« Karim (Magasinier) a validé la réception BR-2026-00008 : 75 Boîte de Gants nitrile M, lot L123, Entrepôt principal / A-01-02 » — 04/12/2026 14:32.
**Détails** montre aussi « Statut : Brouillon → Validée ». Le même mouvement apparaît dans **Stock › Mouvements** : « Karim (Magasinier) — Réception BR-2026-00008 : +75 Boîte Gants nitrile M, lot L123, Entrepôt principal / A-01-02 ».

### 4.3 Exemple : un prix modifié
Sara (Commercial) passe le prix de vente de Gants nitrile M de 60,00 à 55,00 MAD HT. Entrée : « Sara (Commercial) a modifié « Prix de vente » de Gants nitrile M : 60,00 MAD → 55,00 MAD ». Si elle change aussi le stock minimum (50 → 80) dans le même enregistrement, l'entrée devient « Sara (Commercial) a modifié la variante Gants nitrile M » et **Détails** liste les deux changements.

### 4.4 Exemple : une validation de plusieurs lignes
Un inventaire validé avec 3 écarts affiche les 3 premières lignes dans la phrase et « + N autres lignes » au-delà ; **Détails** liste tout (jusqu'à 200 lignes par entrée).

## 5. Statuts et transitions

Le journal n'a pas de statut : une entrée est écrite au moment de l'action et ne change plus jamais. Ce sont les documents qu'il décrit qui changent de statut (« a passé la commande fournisseur CF-2026-00012 de « Confirmée » à « Partiellement reçue » »).

## 6. Permissions

| Permission | Ce qu'elle permet | Rôles par défaut |
|---|---|---|
| Voir le journal d'activité | Menu **Paramètres › Journal d'activité**, filtres, **Exporter Excel** | Administrateur, Comptable |
| Droit de voir la fiche ou le document (ex. « Voir les achats », « Voir le stock », « Voir les ventes ») | Carte **Historique** de cette fiche ou de ce document | Tous les rôles qui voient la page |

Un magasinier voit donc l'historique d'une réception qu'il peut ouvrir, sans voir le journal complet de l'entreprise.

## 7. Erreurs fréquentes

| Message ou situation | Cause | Solution |
|---|---|---|
| « Accès refusé » sur Paramètres › Journal d'activité | Le rôle n'a pas « Voir le journal d'activité » | Demander à l'administrateur |
| « Aucune activité enregistrée. » dans l'historique | La fiche n'a pas été modifiée depuis la mise en service du journal, ou les filtres sont trop étroits | Élargir la période ; consulter le journal complet |
| L'export s'arrête à 5 000 lignes | Limite de l'export | Exporter par période (un mois à la fois) |
| « Système » à la place d'un nom | Action faite par le logiciel (données de démonstration, traitement automatique) | Normal |
| Une entrée ancienne montre peu de détails | Entrée écrite avant le journal d'activité (ancien journal d'audit) | Normal : seules l'action, la date et la personne sont connues |

## 8. Liens avec les autres modules

- **Stock** : le **Journal des mouvements** (Stock › Mouvements) détaille chaque entrée et sortie de stock de la même façon ; voir [stock.md](stock.md).
- **Achats, Ventes, Caisse, Livraisons** : chaque validation y crée une entrée, visible aussi dans l'**Historique** du document.
- **Paramètres › Utilisateurs et rôles** : les changements de rôles et de permissions sont tracés ; voir [parametres.md](parametres.md).
- **Comptabilité** : clôture et réouverture de période apparaissent avec leur motif ; voir [comptabilite.md](comptabilite.md).

## 9. FAQ

**Qui a annulé la commande CC-2026-00031 ?**
Paramètres › Journal d'activité → **Document ou numéro** « CC-2026-00031 » → type **Validation / statut**. Ou ouvrez la commande → **Afficher l'historique**.

**Puis-je supprimer une entrée faite par erreur ?**
Non. Le journal est une preuve : il ne se modifie ni ne se supprime, même par un administrateur. Corrigez le document ; la correction apparaît comme une nouvelle entrée.

**Un utilisateur a changé de rôle : ses anciennes actions affichent-elles le nouveau rôle ?**
Non. Chaque entrée garde le nom et le rôle au moment de l'action. Exemple : Karim, Magasinier jusqu'en novembre puis Responsable stock, apparaît « Karim (Magasinier) » sur ses réceptions d'octobre.

**Comment retrouver toutes les baisses de prix du mois ?**
Filtres : module **Catalogue**, type **Modification**, **Du** 01/12/2026 **Au** 31/12/2026 → **Exporter Excel**, puis filtrer la colonne **Action** sur « Prix de vente ».

**Le journal est-il partagé entre plusieurs sociétés ?**
Non. Chaque société ne voit que son propre journal et ses propres mouvements de stock. Cette séparation est garantie par la base de données elle-même, pas seulement par les écrans : une donnée d'une autre société reste invisible même en cas d'erreur dans un écran.

**Que signifie « accès refusé, session présentée sur l'adresse d'une autre société » ?**
Un utilisateur de votre société a tenté d'utiliser sa session sur l'adresse web propre à une autre société (par exemple un lien ouvert sur le site d'un autre client de la plateforme). La demande a été refusée, aucune donnée n'a été montrée. Si cela se répète sans explication, changez le mot de passe de l'utilisateur concerné.
