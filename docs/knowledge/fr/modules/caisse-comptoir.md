---
module: caisse-comptoir
titre: Vente comptoir — scan, panier, client, numéros de série, paiement mixte, monnaie, ticket 80 mm
rôles: [caissier, administrateur]
mots-clés: [droit de timbre, total à payer, vente comptoir, caisse comptoir, comptoir, POS, scan, code-barres, panier, client comptoir, anonyme, liste de prix, numéro de série, N/S, encaisser, F9, montant reçu, montant exact, monnaie à rendre, paiement mixte, reste à payer, carte, espèces, ticket, 80 mm, facture, caisse fermée, remboursement, rembourser en espèces, crédit client, avoir, plafond de crédit, encours]
langue: fr
mis_à_jour: 2026-12-03
---

# Vente comptoir

## 1. À quoi il sert

L'écran **Vente comptoir** permet de vendre rapidement à un client qui se présente à l'entrepôt : on scanne les articles, on encaisse, on rend la monnaie et on imprime un ticket. En un seul clic sur **Encaisser**, le logiciel crée la commande (canal **Comptoir**), sort le stock, émet la **facture** avec son numéro légal et enregistre les paiements dans la session de caisse.

Menu : **Caisse et paiements › Vente comptoir**. L'ouverture, les mouvements et la clôture de la caisse sont décrits dans [tresorerie-paiements.md](tresorerie-paiements.md).

## 2. Concepts clés

- **Caisse** : le tiroir utilisé (ex. `CAISSE-1`). Elle est rattachée à un **entrepôt** : le stock vendu sort de cet entrepôt.
- **Session** : la caisse doit être **ouverte** (fond de caisse saisi) pour vendre. Sinon l'écran affiche **Caisse fermée**.
- **Panier** : les articles scannés, avec quantité et prix TTC.
- **Client comptoir (anonyme)** : le client par défaut. Il paie le prix de vente de base.
- **Client** : facultatif. Si vous choisissez un client (ex. Pharmacie Al Amal), le panier est recalculé avec **sa liste de prix**.
- **Produit suivi par numéro de série** : chaque unité vendue doit avoir son numéro (affiché **N/S** sur le ticket).
- **À payer** : total TTC du panier.
- **Montant reçu** : ce que le client donne en espèces.
- **Monnaie à rendre** = Montant reçu − À payer (quand c'est positif).
- **Paiement mixte** : plusieurs modes pour une même vente (ex. carte + espèces).
- **Droit de timbre** : si le paramètre est activé, la part payée en **espèces** supporte un droit de timbre (0,25 % par défaut, à valider par le comptable) ; ajouté au montant à payer, il apparaît sur les lignes **Droit de timbre** et **Total à payer**.

## 3. Procédures pas à pas

### 3.1 Ouvrir la caisse depuis l'écran de vente
1. Menu **Caisse et paiements › Vente comptoir**.
2. Si plusieurs caisses sont actives, choisissez la vôtre dans la liste en haut à droite.
3. Si l'écran affiche **Caisse fermée**, cliquez **Ouvrir la caisse**, saisissez le **Fond de caisse** compté dans le tiroir, puis **Ouvrir la caisse**.
4. Sans le droit d'ouvrir la caisse, le message « Demandez à un responsable d'ouvrir la caisse. » s'affiche.

### 3.2 Faire une vente simple
1. Le curseur est dans le champ « Scannez un article… ». Scannez chaque article (ou tapez son code-barres puis Entrée).
2. Scanner deux fois le même article ajoute 1 à la quantité. Ajustez avec **Augmenter** / **Diminuer** ou tapez la quantité. L'icône corbeille retire la ligne.
3. Facultatif : dans **Client**, choisissez le client. Les prix sont recalculés.
4. Le total s'affiche sous **À payer**.
5. Saisissez le **Montant reçu**, ou cliquez **Montant exact**.
6. Vérifiez la **Monnaie à rendre**.
7. Cliquez **Encaisser** ou appuyez sur **F9**.
8. La fenêtre **Vente enregistrée** affiche le numéro de facture (lien vers la facture) et la monnaie. Cliquez **Imprimer le ticket** si le client le demande (la flèche à côté choisit **Français** ou **Arabe**), puis **Nouvelle vente**. Pour réimprimer plus tard : ouvrez la facture, bouton **Imprimer le ticket**.

**Vider le panier** annule la vente en cours sans rien enregistrer.

### 3.3 Vendre un produit suivi par numéro de série
1. Scannez l'appareil (ex. un détartreur à ultrasons).
2. Si le code-barres GS1 contient déjà le numéro de série, l'unité est ajoutée directement.
3. Sinon, la fenêtre **Numéro de série** s'ouvre : scannez ou saisissez le numéro de cette unité, puis **Ajouter**.
4. Pour une deuxième unité, cliquez le bouton **+** de la ligne (« Ajouter une unité (scanner son numéro de série) ») et scannez le numéro suivant. La quantité suit le nombre de numéros.
5. Pour retirer une unité, cliquez la croix à côté de son numéro.

### 3.4 Payer avec plusieurs modes
1. Dans le bloc de paiement, la première ligne est **Espèces**.
2. Cliquez **+ Payer le reste avec un autre mode** : une ligne **Carte bancaire** apparaît avec le reste à payer.
3. Changez le mode si besoin (Espèces, Carte bancaire, Chèque, Virement). Pour un chèque ou un virement, saisissez le **N° de chèque** ou la **Référence**.
4. Tant que le total n'est pas couvert, **Reste à payer** s'affiche en orange et **Encaisser** reste grisé.
5. Cliquez **Encaisser** (ou **F9**).

## 4. Règles métier et calculs

### 4.1 Monnaie à rendre
- La monnaie ne concerne que les espèces : seul le montant dû est enregistré dans la caisse.
- Carte, chèque et virement ne peuvent pas dépasser le total (« Carte, chèque ou virement ne peuvent pas dépasser le total. »).
- Les modes autres que les espèces sont imputés en premier ; les espèces couvrent le reste.

**Exemple (vente simple, client comptoir, TVA 20 %).**

| Article | Calcul | TTC |
|---|---|---|
| Gants nitrile, boîte de 100 | 2 × 45,00 HT × 1,20 | 108,00 MAD |
| Bain de bouche 500 ml | 1 × 22,00 HT × 1,20 | 26,40 MAD |
| **À payer** | | **134,40 MAD** |

Le client donne un billet de 200,00 MAD → **Monnaie à rendre** = 200,00 − 134,40 = **65,60 MAD**. La caisse enregistre une vente en espèces de 134,40 MAD.

**Exemple avec droit de timbre (à valider par le comptable).** Ticket de 1 230,00 MAD payé en espèces, droit de timbre activé à 0,25 % et ajouté au montant : **Droit de timbre** 3,08 → **Total à payer** 1 233,08. Le client donne 1 300,00 → **Monnaie à rendre** = 1 300,00 − 1 233,08 = **66,92 MAD**. La facture est payée (1 230,00) et la caisse enregistre 1 233,08. Si le client ne remet que 1 230,00, la facture n'est réglée que de la part que l'argent remis peut couvrir avec le droit (1 226,93 + 3,07 de droit) et reste **Partiellement payée**. Sur une vente mixte, seul le montant payé en espèces supporte le droit.

### 4.2 Paiement mixte
**Exemple.** Cabinet Dr Benali achète un détartreur à 2 500,00 MAD HT (3 000,00 MAD TTC) et une boîte de gants (54,00 MAD TTC) : **À payer 3 054,00 MAD**.
- Carte : 3 000,00 MAD.
- Espèces reçues : 100,00 MAD.
- Encaissé en espèces = 3 054,00 − 3 000,00 = **54,00 MAD** ; **Monnaie à rendre** = 100,00 − 54,00 = **46,00 MAD**.

La facture est entièrement payée par deux paiements (carte 3 000,00 et espèces 54,00).

### 4.3 Prix et client
- Client comptoir : prix de vente de base de la fiche produit.
- Client choisi : prix de sa liste de prix, y compris les remises par quantité. Le prix est recalculé quand vous changez la quantité.

### 4.4 Stock et numéros de série
- Le stock sort de l'entrepôt de la caisse, lot qui périme le plus tôt en premier (FEFO). Les lots périmés ou bloqués ne sont pas vendus.
- Chaque numéro de série doit appartenir au produit scanné, être en stock dans l'entrepôt de la caisse et ne pas être déjà vendu ou réservé.
- Un même numéro ne peut pas figurer deux fois dans le panier.

### 4.5 Ce que crée une vente
- Une commande client au canal **Comptoir** (filtrable dans **Ventes › Commandes client**).
- Une sortie de stock de type **Vente comptoir** dans le journal des mouvements.
- Une **facture émise** (numéro `FA-2026-…`) et **payée**.
- Un ou plusieurs paiements, tous rattachés à la session (visibles par mode dans la session), et pour les espèces un mouvement **Vente** dans le tiroir.
Tout est enregistré ensemble : si une étape échoue (stock, numéro de série…), rien n'est enregistré.
- Le **plafond de crédit** du client n'est pas contrôlé au comptoir : la vente est payée immédiatement, elle n'augmente pas son encours.

### 4.7 Remboursement en espèces d'un avoir
Quand un client récupère en espèces le crédit d'un avoir (**Rembourser**, mode **Espèces**, depuis l'avoir ou la fiche client), le montant sort de **votre** session de caisse ouverte : un mouvement **Remboursement** diminue les espèces attendues. Sans session ouverte : « Ouvrez votre session de caisse pour rembourser en espèces. » Le droit « Décaisser » est nécessaire (Comptable, Administrateur dans la démonstration).

*Exemple* : fond de caisse 500,00 MAD, ventes en espèces 669,60 MAD, remboursement de 100,00 MAD à Clinique Atlas → espèces attendues = 500,00 + 669,60 − 100,00 = **1 069,60 MAD**.

### 4.6 Ticket 80 mm
Le ticket est un PDF de 80 mm de large (la longueur suit le contenu), en français ou en arabe. Il reprend le logo, le nom de la société, l'adresse, l'ICE, le numéro de facture, la date et l'heure, le caissier, la caisse, le client s'il est choisi, les lignes (quantité × prix TTC, numéros de série), le **Total HT**, la **TVA** par taux, le **Total TTC**, les paiements par mode, le **Montant reçu** et le **Monnaie rendue**, le droit de timbre s'il y en a (« Droit de timbre (0,25 %) », puis « Total payé », ou la mention « à la charge de la société »), le montant en lettres, « Merci de votre visite » et les mentions légales. Le montant remis par le client est conservé avec la vente : une réimpression depuis la facture affiche le même **Montant reçu** et le même **Monnaie rendue**.

## 5. Statuts et transitions

- **Caisse fermée** → (Ouvrir la caisse) → écran de vente actif.
- Panier vide → articles scannés → **Encaisser** possible quand le total est couvert.
- Après **Encaisser** : **Vente enregistrée** ; la facture est **Payée**, la commande est au canal Comptoir.
- Une vente comptoir ne s'annule pas depuis la caisse : la correction se fait par un **avoir** sur la facture (voir [ventes.md](ventes.md)).

## 6. Permissions

| Permission (libellé à l'écran) | Ce qu'elle permet | Rôles de démonstration |
|---|---|---|
| Vendre au comptoir | Accéder à l'écran et encaisser une vente | Administrateur, Caissier (Cashier) |
| Ouvrir / fermer la caisse | Bouton **Ouvrir la caisse** | Administrateur, Caissier |
| Voir les tiers | Choisir un **Client** dans la vente | Administrateur, Caissier et les autres rôles de démonstration |

Sans **Voir les tiers**, le champ Client reste figé sur **Client comptoir (anonyme)** : la vente se fait au prix de base.

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Caisse fermée | Aucune session ouverte sur cette caisse. | **Ouvrir la caisse** avec le fond de caisse. |
| La session de caisse est fermée : ouvrez la caisse. | La caisse a été clôturée pendant que l'écran était ouvert. | Rechargez la page et rouvrez la caisse. |
| Stock insuffisant. | Quantité supérieure au stock vendable de l'entrepôt de la caisse. | Réduisez la quantité ; vérifiez **Stock › Niveaux de stock**. |
| Aucun stock vendable pour cette commande. | Tout le stock est réservé, périmé ou bloqué. | Vérifiez les lots dans Niveaux de stock. |
| Le numéro de série {N/S} est déjà dans le panier. | Même numéro scanné deux fois. | Scannez l'unité suivante. |
| Numéro de série inconnu. | Numéro jamais entré en stock. | Vérifiez l'étiquette ; contrôlez la réception. |
| Ce numéro de série appartient à un autre produit. | Mauvais appareil scanné. | Scannez le bon article. |
| Numéro de série indisponible : déjà vendu, réservé ou dans un autre entrepôt. | Unité vendue, réservée pour une commande ou dans un autre entrepôt. | Prenez une autre unité ; recherchez le numéro dans **Stock › Rappel de lot**. |
| Un numéro de série par unité est requis. | Quantité et nombre de numéros différents. | Ajoutez les numéros manquants. |
| Carte, chèque ou virement ne peuvent pas dépasser le total. | Montant carte/chèque/virement trop élevé. | Réduisez-le ; seule l'espèce donne lieu à monnaie. |
| **Encaisser** grisé | Panier vide, total non couvert, ou chèque/virement sans numéro. | Complétez le paiement ou la référence. |

## 8. Liens avec les autres modules

- [Paiements et sessions de caisse](tresorerie-paiements.md) : ouverture, mouvements, clôture et écart ; les ventes en espèces alimentent les espèces attendues.
- [Ventes](ventes.md) : la vente crée commande, bon de livraison et facture ; un retour client passe par un avoir.
- [Stock](stock.md) : sortie de stock immédiate (FEFO), contrôle des numéros de série.
- [Catalogue](catalogue.md) : codes-barres, prix de vente, TVA, suivi par numéro de série.
- [Tiers](tiers.md) : listes de prix des clients.
- [Paramètres](parametres.md) : nom de la société imprimé sur le ticket, droits.
- [Comptabilité et conformité](comptabilite.md) : réglage et état mensuel du droit de timbre ; une vente ne peut pas être datée dans une période clôturée.
- Rôles : [caissier](../roles/caissier.md), [administrateur](../roles/administrateur.md).
- FAQ détaillée : [Caisse et paiements](../faq/caisse-et-paiements.md).

## 9. FAQ

**Puis-je vendre à crédit au comptoir ?**
Non : **Encaisser** n'est possible que lorsque le total est entièrement couvert. Pour une vente à crédit, passez par **Ventes** (commande, livraison, facture).

**Le client veut une facture à son nom.**
Choisissez-le dans **Client** avant d'encaisser : la facture et le ticket portent son nom, au prix de sa liste.

**J'ai changé de client après avoir scanné : les prix ont changé, est-ce normal ?**
Oui. Le panier est recalculé avec la liste de prix du nouveau client.

**Le raccourci F9 ne marche pas.**
Il est inactif pendant la saisie d'un numéro de série, et tant que le paiement ne couvre pas le total.

**Le client rapporte un article vendu au comptoir.**
Faites un avoir sur la facture de la vente (**Ventes › Factures**, **Créer un avoir**, en cochant « Remettre les articles en stock (retour client) »).

**Le client rapporte un article et veut être remboursé en espèces.**
1) Faites l'avoir sur la facture de la vente (avec retour en stock) ; 2) un utilisateur habilité l'émet : la facture étant déjà payée, l'avoir devient du **Crédit disponible** ; 3) sur l'avoir, **Rembourser**, mode **Espèces**, avec votre session de caisse ouverte. Le caissier de démonstration n'a pas le droit « Décaisser » : le remboursement est fait par le comptable ou l'administrateur.

**Le client a dépassé son plafond de crédit : puis-je lui vendre au comptoir ?**
Oui. Les ventes comptoir sont payées sur-le-champ et ne sont pas soumises au contrôle du plafond.

**Où retrouver une vente comptoir ?**
Dans **Ventes › Factures** (lien depuis **Vente enregistrée**) et dans **Ventes › Commandes client** avec le filtre de canal Comptoir.
