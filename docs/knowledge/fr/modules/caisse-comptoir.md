---
module: caisse-comptoir
titre: Vente comptoir — caisse plein écran, grille d'articles, déclinaisons, ticket ou facture, paiement mixte, retours, ticket thermique, raccourcis
rôles: [caissier, administrateur]
mots-clés: [vente comptoir, caisse, POS, point de vente, plein écran, grille, catégories, déclinaisons, taille, couleur, scan, code-barres, panier, ticket, numéro de ticket, TK, facture, ICE, transformer en facture, client comptoir, anonyme, liste de prix, remise, mettre en attente, rappeler, retour, avoir, rembourser, avoir client, numéro de série, lot, paiement mixte, pavé numérique, montants rapides, monnaie à rendre, droit de timbre, ticket thermique, 80 mm, 58 mm, impression automatique, réimprimer, historique des tickets, raccourcis clavier, F1, F9, paramètres caisse]
langue: fr
mis_à_jour: 2026-12-04
---

# Vente comptoir

## 1. À quoi il sert

La **Vente comptoir** est la caisse du magasin : un écran plein écran, pensé pour l'écran tactile, le scanner et le clavier. Le caissier choisit les articles dans une grille ou les scanne, encaisse avec un ou plusieurs modes de paiement, rend la monnaie et imprime un ticket thermique. Il peut aussi émettre une facture au nom d'un client professionnel, reprendre un article rendu et retrouver un ancien ticket.

En un seul clic sur **Valider**, le logiciel crée la commande (canal **Comptoir**), sort le stock, émet le **ticket** (ou la **facture**) et enregistre les paiements dans la session de caisse.

Menus :
- **Caisse et paiements › Vente comptoir** : l'écran de caisse.
- **Caisse et paiements › Tickets de caisse** : l'historique des tickets et factures du comptoir.
- **Paramètres › Caisse** : modes de paiement, montants rapides, catégories affichées, impression.

L'ouverture, les mouvements et la clôture de la caisse sont décrits dans [tresorerie-paiements.md](tresorerie-paiements.md).

## 2. Concepts clés

- **Caisse** : le tiroir utilisé (ex. `CAISSE-1`), rattaché à un **entrepôt** : le stock vendu sort de cet entrepôt.
- **Session** : la caisse doit être **ouverte** (fond de caisse saisi) pour vendre. Sinon l'écran affiche **Caisse fermée**.
- **Écran de caisse** : en haut, la caisse, la session, le caissier et **Quitter la caisse** ; à gauche (à droite en arabe), la recherche, les onglets de catégories et la grille d'articles ; à droite, le **Ticket en cours** avec le très grand **Total à payer** ; en bas, les boutons **Client**, **Remise**, **Mettre en attente**, **Rappeler**, **Retour** et **Payer**.
- **Scan toujours actif** : un scanner fonctionne à tout moment, sans cliquer dans un champ.
- **Déclinaisons** : un article décliné (ex. taille × couleur) ouvre une grille qui montre le stock de chaque combinaison ; les combinaisons épuisées sont grisées.
- **Client comptoir (anonyme)** : le client par défaut, au prix de vente de base. Choisir un client recalcule le ticket avec **sa liste de prix**.
- **Ticket** : document de vente par défaut, avec sa propre numérotation (`TK-2026-…`).
- **Facture** : document légal numéroté (`FA-2026-…`), uniquement pour un client qui a un **ICE**.
- **Ticket mis en attente** : ticket mis de côté sur ce poste pour servir un autre client, puis rappelé.
- **Retour** : reprise d'articles d'un ticket ou d'une facture du comptoir. Il crée un **avoir**, remet le stock et rembourse le client.
- **Avoir client** : au lieu d'être remboursé, le client garde le montant pour un prochain achat.
- **Droit de timbre** : si le paramètre est activé, la part payée en **espèces** supporte un droit de timbre (0,25 % par défaut, à valider par le comptable).

## 3. Procédures pas à pas

### 3.1 Ouvrir la caisse
1. Menu **Caisse et paiements › Vente comptoir**. L'écran passe en plein écran, sans le menu de l'ERP.
2. Si plusieurs caisses sont actives, choisissez la vôtre dans la liste en haut. Le poste s'en souvient.
3. Si l'écran affiche **Caisse fermée**, cliquez **Ouvrir la caisse**, saisissez le **Fond de caisse**, puis **Ouvrir la caisse**.
4. Sans le droit d'ouvrir la caisse, le message « Demandez à un responsable d'ouvrir la caisse. » s'affiche.

### 3.2 Faire une vente
1. Ajoutez les articles :
   - scannez-les (à tout moment) ;
   - ou touchez la catégorie puis la vignette de l'article ;
   - ou tapez un nom dans « Rechercher ou scanner un article… » pour filtrer la grille, ou un code-barres suivi de **Entrée**.
2. Article décliné : choisissez la case de la grille (ex. taille M, couleur Bleu). Une case grisée est **Épuisé**.
3. Quantité : **+** / **−** sur la ligne, ou touchez la quantité pour la saisir au pavé (**F10**). La corbeille retire la ligne.
4. Facultatif : **Client** (**F3**) pour choisir le client. Les prix sont recalculés.
5. Cliquez **Payer** (**F9**).

### 3.3 Payer
1. L'écran **Paiement** affiche **À payer** en grand.
2. **Document** : **Ticket** (par défaut) ou **Facture**. **Facture** n'est possible que si le client a un ICE (« Facture : choisissez un client avec ICE (F3). »).
3. Tapez le montant au pavé numérique, puis touchez le mode (**Espèces**, **Carte bancaire**, **Chèque**, **Virement**). Sans montant saisi, le mode prend le reste à payer.
4. En espèces, utilisez **Montant exact** ou un montant rapide (100,00, 200,00, 500,00 par défaut).
5. Paiement mixte : ajoutez un deuxième mode avec le reste. Chaque paiement s'affiche dans la liste ; la croix le retire.
6. Chèque ou virement : saisissez le **N° de chèque** ou la **Référence** sur la ligne.
7. **Monnaie à rendre** s'affiche en très grand. Cliquez **Valider** (ou **F9**).
8. La fenêtre **Vente enregistrée** rappelle le numéro du ticket ou de la facture et la monnaie. Le ticket s'imprime tout seul si l'impression automatique est activée ; sinon **Imprimer**. Puis **Nouvelle vente**.

### 3.4 Vendre un produit suivi par numéro de série
1. Scannez l'appareil. Si le code GS1 contient le numéro de série, l'unité est ajoutée directement.
2. Sinon, la fenêtre **Numéro de série** s'ouvre : scannez ou saisissez le numéro, puis **Ajouter**.
3. Pour une autre unité, cliquez **+** sur la ligne et scannez le numéro suivant. La croix à côté d'un numéro retire l'unité.

### 3.5 Remise
1. Touchez la ligne concernée, puis **Remise** (ou **F4**, ou le bouton **Remise** de la ligne).
2. Choisissez **Ligne choisie** ou **Tout le ticket**, tapez le pourcentage, puis **Confirmer**.

### 3.6 Mettre en attente et rappeler
1. **Mettre en attente** (**F5**) range le ticket en cours ; l'écran est libre pour un autre client.
2. **Rappeler** (**F6**) liste les tickets en attente du poste ; touchez-en un pour le reprendre. Si un ticket était en cours, il est mis en attente à son tour.

### 3.7 Faire un retour
1. **Retour** (**F8**).
2. Scannez le code du ticket ou de la facture, ou tapez son numéro, puis **Rechercher**.
3. Pour chaque article rendu, réglez la quantité (**+** / **−** ou **Tout**). Le lot, les numéros de série et la remise d'origine sont rappelés.
4. Saisissez le **Motif**. Laissez **Remettre en stock** coché si l'article est revendable.
5. **Remboursement** : **Espèces**, **Carte** ou **Avoir client**.
6. **Valider le retour**. L'écran affiche l'avoir créé et, en grand, le montant à rendre.

### 3.8 Retrouver, réimprimer, transformer en facture
1. **Historique** (**F7**) sur la caisse, ou menu **Caisse et paiements › Tickets de caisse**.
2. Cherchez par numéro, client ou dates ; filtrez **Ticket** ou **Facture**.
3. Touchez une ligne pour voir le détail, puis :
   - **Réimprimer** ;
   - **Transformer en facture** : choisissez le client avec ICE si le ticket n'en a pas ;
   - **Faire un retour** (depuis le menu Tickets de caisse, le retour s'ouvre sur la caisse).

### 3.9 Régler la caisse (administrateur)
**Paramètres › Caisse** :
- **Modes de paiement proposés** ;
- **Montants rapides (espèces)**, séparés par « ; » (8 au maximum) ;
- **Imprimer automatiquement** ;
- **Largeur du papier** : 80 mm ou 58 mm ;
- **Message en bas du ticket** (horaires, conditions d'échange…) ;
- **Catégories affichées** : les onglets de la grille. Aucune case cochée : toutes les catégories qui ont des articles actifs.

Cliquez **Enregistrer**.

## 4. Règles métier et calculs

### 4.1 Monnaie à rendre
- Seules les espèces donnent lieu à monnaie ; la caisse n'enregistre que le montant dû.
- Carte, chèque et virement ne peuvent pas dépasser le reste à payer.

**Exemple (client comptoir, TVA 20 %).** Gants nitrile 2 × 45,00 HT = 108,00 TTC ; bain de bouche 1 × 22,00 HT = 26,40 TTC ; **À payer 134,40 MAD**. Le client donne 200,00 → **Monnaie à rendre** = 200,00 − 134,40 = **65,60 MAD**.

### 4.2 Droit de timbre (à valider par le comptable)
Il porte seulement sur la part payée en espèces.

**Exemple.** Ticket de 1 230,00 MAD payé en espèces, droit à 0,25 % ajouté au montant : 1 230,00 × 0,25 % = 3,075 → **3,08 MAD**. **À payer** = **1 233,08 MAD**. Le client donne 1 300,00 → monnaie = **66,92 MAD**.

**Exemple mixte.** Ticket de 900,00 MAD : carte 500,00, puis espèces. Part en espèces = 400,00 → droit = **1,00 MAD** ; **À payer** = 901,00. Le client donne 500,00 en espèces → monnaie = 500,00 − 401,00 = **99,00 MAD**.

Si le paramètre indique « à la charge de la société », le droit n'est pas ajouté au montant du client.

### 4.3 Ticket ou facture
- **Ticket** : numéro `TK-…`, client comptoir ou client choisi.
- **Facture** : numéro légal `FA-…`, client avec ICE obligatoire ; l'ICE est imprimé.
- **Transformer en facture** : la facture prend un nouveau numéro `FA-…`, garde la date de la vente et mentionne « Réf. ticket ». Impossible si le ticket a déjà eu un retour, ou si son paiement règle aussi d'autres documents.
- Les tickets n'apparaissent pas dans **Ventes › Factures** ; ils restent dans **Tickets de caisse**. Ils comptent dans la TVA et le chiffre d'affaires comme les factures.

### 4.4 Retour au prorata, remise comprise
Chaque article rendu est repris au prix et à la remise du ticket d'origine.

**Exemple.** Ticket de Clinique Atlas : 3 boîtes de gants à 45,00 HT, remise 10 %, TVA 20 %.
- Ligne vendue : 3 × 45,00 × 0,90 = 121,50 HT ; TVA 24,30 ; **145,80 TTC**.
- Retour de 1 boîte : 1 × 45,00 × 0,90 = 40,50 HT ; TVA 8,10 ; **avoir de 48,60 TTC**.
- Un deuxième retour ne peut porter que sur les 2 boîtes restantes.

Le **droit de timbre** payé à la vente n'est **pas** remboursé.

### 4.5 Stock au retour
- Avec **Remettre en stock**, les articles reviennent dans l'entrepôt de la caisse, **dans le même lot** et **avec les mêmes numéros de série** que ceux vendus.
- Sans cette case (article abîmé), l'avoir est créé mais le stock ne bouge pas.

### 4.6 Remboursement
- **Espèces** : le montant sort de votre session de caisse (mouvement **Remboursement**). Il faut assez d'espèces dans le tiroir.
- **Carte** : remboursement enregistré sur la carte, sans effet sur le tiroir.
- **Avoir client** : l'avoir reste disponible sur la fiche du client pour un prochain règlement. Impossible pour le client comptoir anonyme.

*Exemple* : fond de caisse 500,00, ventes en espèces 669,60, retour remboursé en espèces 48,60 → espèces attendues = 500,00 + 669,60 − 48,60 = **1 121,00 MAD**.

### 4.7 Prix et client
- Client comptoir : prix de vente de base.
- Client choisi : prix de sa liste de prix, y compris les remises par quantité, recalculés quand la quantité change.

### 4.8 Stock vendu
- Sortie de l'entrepôt de la caisse, lot qui périme le plus tôt en premier (FEFO). Les lots périmés ou bloqués ne sont pas vendus.
- Le stock affiché sur la grille est le stock vendable (hors réservations et quarantaine).
- Un numéro de série doit appartenir au produit, être en stock dans l'entrepôt et ne pas figurer deux fois sur le ticket.

### 4.9 Ce que crée une vente
- Une commande client au canal **Comptoir**, sa sortie de stock **Vente comptoir**, un ticket (ou une facture) émis et payé.
- Les paiements rattachés à la session ; pour les espèces, un mouvement **Vente** dans le tiroir.
- Tout est enregistré ensemble : si une étape échoue, rien n'est enregistré.
- Le plafond de crédit du client n'est pas contrôlé : la vente est payée immédiatement.

### 4.10 Ticket thermique
Ticket PDF de 80 mm (ou 58 mm selon le réglage), en français ou en arabe : logo et coordonnées de la société, numéro et date, caissier, caisse, client (et son ICE pour une facture), lignes avec numéros de série, **Total HT**, **TVA** par taux, **Total TTC**, droit de timbre, paiements par mode, **Montant reçu** et **Monnaie rendue**, puis le message de bas de ticket. Une réimpression affiche les mêmes montants.

## 5. Statuts et transitions

- **Caisse fermée** → (Ouvrir la caisse) → écran de caisse actif.
- Ticket en cours → **Mettre en attente** → en attente sur ce poste → **Rappeler** → ticket en cours.
- **Payer** → **Valider** → ticket (ou facture) **Payé**.
- Ticket → **Transformer en facture** → facture (numéro `FA-…`, « Réf. ticket »).
- Ticket ou facture → **Retour** → avoir émis ; un ticket avec retour est marqué **Retour** dans l'historique.

## 6. Permissions

| Permission (libellé à l'écran) | Ce qu'elle permet | Rôles de démonstration |
|---|---|---|
| Vendre au comptoir | Écran de caisse, historique, réimpression, transformation en facture | Administrateur, Caissier |
| Faire des retours au comptoir | Bouton **Retour** et remboursement | Administrateur, Caissier |
| Ouvrir / fermer la caisse | Bouton **Ouvrir la caisse** | Administrateur, Caissier |
| Voir les tiers | Choisir un **Client** | Administrateur, Caissier et les autres rôles |
| Voir / gérer les paramètres | Lire / modifier **Paramètres › Caisse** | Administrateur |

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Caisse fermée | Aucune session ouverte. | **Ouvrir la caisse** avec le fond de caisse. |
| Une facture exige un client avec un ICE. | **Facture** choisie pour un client sans ICE. | Choisissez un client avec ICE, ou émettez un ticket. |
| Ce mode de paiement n'est pas activé pour la caisse. | Mode retiré dans Paramètres › Caisse. | Utilisez un autre mode ou demandez à l'administrateur. |
| Stock insuffisant. | Quantité supérieure au stock vendable. | Réduisez la quantité ; vérifiez **Stock › Niveaux de stock**. |
| Le numéro de série {N/S} est déjà dans le panier. | Même numéro scanné deux fois. | Scannez l'unité suivante. |
| Numéro de série indisponible : déjà vendu, réservé ou dans un autre entrepôt. | Unité non vendable ici. | Prenez une autre unité. |
| Aucun ticket ni facture de caisse ne correspond à ce code. | Numéro mal saisi, ou document qui n'a pas été vendu au comptoir. | Vérifiez le numéro ; un document de **Ventes** se traite par un avoir dans Ventes. |
| Un avoir conservé exige un client identifié (pas le client comptoir). | **Avoir client** sur un ticket anonyme. | Remboursez en espèces ou par carte. |
| Pas assez d'espèces dans la caisse. | Remboursement en espèces supérieur au tiroir. | Remboursez par carte ou en avoir client. |
| Ce ticket a déjà fait l'objet d'un retour : il ne peut plus devenir une facture. | Transformation après un retour. | Faites la facture avant tout retour. |
| L'impression n'a pas pu démarrer : réimprimez depuis l'historique. | Navigateur ou imprimante indisponible. | **Historique** (F7) › **Réimprimer**. |
| **Valider** grisé | Total non couvert, chèque/virement sans référence, ou facture sans ICE. | Complétez le paiement, la référence ou le client. |

## 8. Liens avec les autres modules

- [Paiements et sessions de caisse](tresorerie-paiements.md) : ouverture, mouvements, clôture, écart ; ventes et remboursements en espèces.
- [Ventes](ventes.md) : commande au canal Comptoir, avoirs créés par les retours ; les factures du comptoir apparaissent dans Ventes › Factures.
- [Stock](stock.md) : sortie FEFO, retour dans le même lot et avec les mêmes numéros de série.
- [Catalogue](catalogue.md) : catégories, déclinaisons, codes-barres, prix, TVA.
- [Tiers](tiers.md) : listes de prix, ICE des clients.
- [Paramètres](parametres.md) : société imprimée sur le ticket, réglages de la caisse.
- [Comptabilité et conformité](comptabilite.md) : droit de timbre et période clôturée.
- Rôles : [caissier](../roles/caissier.md), [administrateur](../roles/administrateur.md).
- FAQ détaillée : [Caisse et paiements](../faq/caisse-et-paiements.md).

## 9. FAQ

**Puis-je vendre à crédit au comptoir ?**
Non : **Valider** n'est possible que lorsque le total est couvert. Pour une vente à crédit, passez par **Ventes**.

**Le client veut une facture à son nom.**
Choisissez-le (**F3**) puis **Facture** dans l'écran Paiement : il faut son ICE. Après coup, retrouvez le ticket dans l'historique et **Transformer en facture**.

**Pourquoi la facture d'un ticket transformé porte-t-elle la date de la vente ?**
La facture reprend la vente telle qu'elle a eu lieu ; seul le numéro change (numéro légal `FA-…`), et le ticket d'origine est rappelé par « Réf. ticket ».

**Le droit de timbre est-il rendu lors d'un retour ?**
Non. L'avoir porte sur les articles (prix et remise d'origine), pas sur le droit de timbre.

**Les touches F1 à F12 ne font rien.**
Elles sont inactives quand une fenêtre est ouverte (paiement, client…). **F1** affiche la liste des raccourcis ; **Échap** ferme la fenêtre.

**Un ticket mis en attente est-il visible sur un autre poste ?**
Non : il reste sur le poste où il a été mis en attente et n'est pas une vente enregistrée.

**Le scanner ne réagit pas.**
Fermez la fenêtre ouverte : le scan permanent reprend dès que l'écran de caisse est au premier plan.
