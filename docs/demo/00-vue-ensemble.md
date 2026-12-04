> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# Guide de démonstration et de recette — vue d'ensemble

> Ce guide se suit à la main dans l'entreprise de démonstration « Démo Guide », en accès interne (tunnel SSH, voir `docs/DEPLOY.md` « Internal access ») : elle n'est pas accessible depuis https://altima.ma.
> Le même parcours est rejoué automatiquement (sans écran) pour vérifier que tout reste juste.

## 1. Ce que montre la démo

Une histoire complète, de bout en bout, dans une entreprise fictive : **MD Distribution SARL**, distributeur de
produits dentaires et médicaux à Casablanca.

1. On crée l'équipe et on règle la société (TVA, droit de timbre).
2. On crée 3 produits : des gants (suivis par lot et DLC), un anesthésique (lot et DLC) et un thermomètre (numéro de série).
3. On crée deux listes de prix (cabinets, cliniques), un fournisseur et deux clients.
4. On achète au fournisseur, on reçoit en deux fois au scan, on reçoit la facture et un avoir du fournisseur.
5. On gère le stock : transfert, casse, inventaire, alertes de péremption, rappel de lot.
6. On vend : devis, commande, livraison, facture, avoir, blocage par le plafond de crédit.
7. On livre avec un livreur qui encaisse en espèces, puis il remet l'argent.
8. On encaisse un client (chèque + espèces), on vend au comptoir, on clôture la caisse.
9. On contrôle les chiffres : chiffre d'affaires, marge, stock, TVA, droit de timbre, soldes.

Chaque chiffre du guide est calculé à l'avance. À la fin, tout doit tomber juste **au centime**.

## 2. État de départ et remise à zéro

**État de départ** : l'entreprise « Démo Guide » est vide. Il n'y a ni produit, ni client, ni fournisseur, ni document.
Seuls existent :

- le compte administrateur `admin@md-guide.test` ;
- les rôles standard (Magasinier, Responsable stock, Acheteur, Commercial, Caissier, Comptable) ;
- les taux de TVA 20 / 14 / 10 / 7 / 0 % et les conditions de paiement ;
- l'entrepôt « Dépôt Casablanca » avec ses emplacements : QUAI (réception), A-01, A-02, B-01, QUAR (quarantaine) ;
- la caisse CAISSE-1.

**Remise à zéro** : pour rejouer la démo, il faut d'abord remettre l'entreprise « Démo Guide » dans cet état.
Commande à lancer depuis un ordinateur qui a l'accès au serveur :

```
ssh nocido /opt/medicaldentaire/app/deploy/reset-demo.sh
```

- **Qui la lance ?** Vous (ou le développeur) : il faut l'accès au serveur. Amine n'a pas cet accès.
- **Combien de temps ?** Environ une minute.
- **Qu'est-ce qui est effacé ?** Uniquement les données de l'entreprise « Démo Guide ». Rien d'autre n'est touché.
- **Amine peut-il rejouer la démo ?** Oui. Il vous demande une remise à zéro, vous la lancez, puis il refait le
  guide depuis le module 01 avec les mêmes comptes. Les modules se suivent : on ne peut pas commencer au milieu.

**Adresse du logiciel** : http://localhost:14133 (tunnel SSH vers le serveur) — l'adresse publique https://altima.ma est réservée à Altima Solutions

**Validité des dates** : les dates de péremption (DLC) sont fixes. Le guide est valable jusqu'à fin février 2027.
Après, le lot GNT-2702 (DLC 28/02/2027) serait périmé et ne pourrait plus être vendu : il faudra décaler les DLC.

## 3. Les comptes

Tous les comptes utilisent le **même mot de passe** : celui de la ligne « guide » du fichier `recette-accounts.txt`
sur le serveur. Il n'est jamais écrit dans ce guide : demandez-le au développeur.

| Compte (e-mail) | Rôle | Nom affiché | Sert dans les modules |
|---|---|---|---|
| `admin@md-guide.test` | Administrateur | — (existe au départ) | 01, 02, 03, 04, 12 |
| `magasin@md-guide.test` | Magasinier | Youssef Alaoui | 06 |
| `stock@md-guide.test` | Responsable stock | Nadia Berrada | 07 |
| `achats@md-guide.test` | Acheteur | Hamza Tazi | 05 |
| `ventes@md-guide.test` | Commercial | Salma Idrissi | 08, 09 |
| `caisse@md-guide.test` | Caissier | Omar Fassi | 11 |
| `compta@md-guide.test` | Comptable | Leila Chraibi | 06, 08, 09, 10, 12 |
| `livreur@md-guide.test` | Livreur | Rachid Amrani | 09 |

Les comptes autres que `admin@` sont créés pendant le module 01.

**Changer de compte** : bouton rond **Compte** (en haut) → **Se déconnecter**, puis se reconnecter
(**Adresse e-mail**, **Mot de passe** → **Se connecter**).

## 4. Le parcours complet

```
 +---------------------------+     +---------------------------+     +---------------------------+
 | 01 Utilisateurs et        | --> | 02 Produits               | --> | 03 Prix                   |
 |    paramètres   (20 min)  |     |    3 fiches, étiquettes   |     |    listes Cabinets /      |
 |    société, TVA, timbre,  |     |               (20 min)    |     |    Cliniques   (10 min)   |
 |    7 comptes              |     |                           |     |                           |
 +---------------------------+     +---------------------------+     +---------------------------+
                                                                                   |
                                                                                   v
 +---------------------------+     +---------------------------+     +---------------------------+
 | 06 Réception    (35 min)  | <-- | 05 Achats       (10 min)  | <-- | 04 Tiers        (10 min)  |
 |    R1 partielle, R2       |     |    commande fournisseur   |     |    DentaPro, Dr Benali,   |
 |    reliquat, CUMP, FF-1,  |     |    CF-1 10 152,00 TTC     |     |    Clinique Atlas         |
 |    avoir AF-1             |     |                           |     |                           |
 +---------------------------+     +---------------------------+     +---------------------------+
              |
              v
 +---------------------------+     +---------------------------+     +---------------------------+
 | 07 Stock        (20 min)  | --> | 08 Ventes       (30 min)  | --> | 09 Livraisons   (25 min)  |
 |    transfert, casse,      |     |    devis, commande, BL,   |     |    livreur, encaissement  |
 |    inventaire, alertes,   |     |    facture, avoir,        |     |    espèces + timbre,      |
 |    rappel de lot          |     |    plafond de crédit      |     |    remise des fonds       |
 +---------------------------+     +---------------------------+     +---------------------------+
                                                                                   |
                                                                                   v
 +---------------------------+     +---------------------------+     +---------------------------+
 | 12 Analyse du CA (15 min) | <-- | 11 Caisse       (15 min)  | <-- | 10 Paiements    (10 min)  |
 |    CA 8 340,00, marge,    |     |    vente comptoir,        |     |    chèque + espèces,      |
 |    stock, TVA, timbre,    |     |    paiement mixte,        |     |    client soldé           |
 |    soldes                 |     |    clôture                |     |                           |
 +---------------------------+     +---------------------------+     +---------------------------+
```

| Module | Durée estimée (à la main) |
|---|---|
| Remise à zéro | 5 min |
| 01 Utilisateurs et paramètres | 20 min |
| 02 Produits | 20 min |
| 03 Prix | 10 min |
| 04 Tiers | 10 min |
| 05 Achats | 10 min |
| 06 Réception | 35 min |
| 07 Stock | 20 min |
| 08 Ventes | 30 min |
| 09 Livraisons | 25 min |
| 10 Paiements | 10 min |
| 11 Caisse | 15 min |
| 12 Analyse du CA | 15 min |
| **Total** | **3 h 45 environ** (prévoir deux demi-journées pour une première fois) |

Pour une présentation courte à Amine, on peut préparer les modules 01 à 05 à l'avance et ne faire en direct que les modules 06, 08 et 12.

## 5. Ordre de lecture

1. Ce fichier.
2. Les modules **dans l'ordre, de 01 à 12**. Chaque module utilise ce qui a été créé avant.
3. Pour chaque module : lire « À quoi ça sert », puis refaire « Étapes à refaire » en remplissant la colonne OK / KO.

| Fichier | Contenu |
|---|---|
| [01-utilisateurs-et-parametres.md](01-utilisateurs-et-parametres.md) | Société, TVA, droit de timbre, rôles, comptes |
| [02-produits.md](02-produits.md) | Catégories, unités, fiches produits, étiquettes |
| [03-prix.md](03-prix.md) | Listes de prix et paliers |
| [04-tiers.md](04-tiers.md) | Fournisseur et clients |
| [05-achats.md](05-achats.md) | Commande fournisseur |
| [06-reception.md](06-reception.md) | Réception, CUMP, facture et avoir fournisseur |
| [07-stock.md](07-stock.md) | Transfert, ajustement, inventaire, alertes, rappel de lot |
| [08-ventes.md](08-ventes.md) | Devis, commande, livraison, facture, avoir, plafond |
| [09-livraisons.md](09-livraisons.md) | Expédition, tournée du livreur, remise des fonds |
| [10-paiements.md](10-paiements.md) | Encaissements chèque et espèces |
| [11-caisse.md](11-caisse.md) | Vente comptoir et clôture de caisse |
| [12-analyse-ca.md](12-analyse-ca.md) | Tableau de bord, stock final, TVA, timbre, soldes |

## 6. Colonne « OK / KO / Remarque »

Chaque tableau d'étapes se termine par une colonne vide à remplir.

- **OK** : l'écran affiche exactement le résultat attendu (mêmes chiffres, au centime, même statut).
- **KO** : le résultat est différent ou l'action est impossible. Notez ce que vous voyez (chiffre, message) et faites une capture.
- **Remarque** : le résultat est bon, mais quelque chose gêne (libellé peu clair, lenteur, clic de trop). Écrivez « OK — » puis la remarque.

Pour signaler un KO, donnez le **numéro du module et le N° de l'étape** (par exemple « 06 · étape 14 »).

## 7. Noms des documents

Le guide donne des noms courts aux documents : CF-1 (commande fournisseur), R1 et R2 (réceptions), FF-1 (facture
fournisseur), AF-1 (avoir fournisseur), DV-1 (devis), CC-1, CC-2, CC-3 (commandes client), BL-1 (bon de livraison),
FA-1, FA-2, FA-3 (factures), AV-1 (avoir client). Le logiciel attribue ses propres numéros, avec leurs préfixes
(par exemple BC-… pour une commande fournisseur, CMD-… pour une commande client). Notez les numéros obtenus à côté
de l'étape : c'est utile pour retrouver un document.

## 8. Saisir les codes sans lecteur de codes-barres

Les champs de scan acceptent un code tapé ou collé, suivi de la touche **Entrée**. Un code « GS1 » apporte d'un
coup le produit, le lot et la DLC (ou le numéro de série). Codes à copier-coller :

| Article | Code à coller dans le champ de scan |
|---|---|
| Gants, lot GNT-2702 (DLC 28/02/2027) | `(01)06119876500010(17)270228(10)GNT-2702` |
| Gants, lot GNT-2709 (DLC 30/09/2027) | `(01)06119876500010(17)270930(10)GNT-2709` |
| Gants, lot GNT-2712 (DLC 31/12/2027) | `(01)06119876500010(17)271231(10)GNT-2712` |
| Articaïne, lot ART-2706 (DLC 30/06/2027) | `(01)06119876500027(17)270630(10)ART-2706` |
| Thermomètre TH-0001 (remplacer par TH-0002 … TH-0005) | `(01)06119876500034(21)TH-0001` |
| Gants (sans lot, ex. vente comptoir) | `6119876500010` |
| Articaïne (sans lot) | `6119876500027` |
| Thermomètre (sans série) | `6119876500034` |

À la préparation d'une livraison, on scanne **chaque unité** : collez le code et appuyez sur Entrée autant de fois
que d'unités (par exemple 20 fois pour 20 boîtes de gants).

