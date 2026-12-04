---
module: stock
titre: Stock — entrepôts, niveaux, mouvements, inventaires, alertes et rappel de lot
rôles: [administrateur, magasinier, acheteur, commercial, caissier]
mots-clés: [stock, entrepôt, emplacement, quarantaine, physique, réservé, disponible, mouvement, ajustement, transfert, inventaire, comptage, scan, écart, alerte, rupture, stock bas, péremption, DLC, lot, numéro de série, rappel de lot, blocage, réservation, FEFO, CUMP, coût moyen, valorisation, valider un ajustement, en attente de validation, responsable stock, écart de prix d'achat, revalorisation, journal des mouvements, exporter Excel, historique]
langue: fr
mis_à_jour: 2026-12-04
---

# Stock

## 1. À quoi il sert

Le module Stock dit à tout moment **combien** de chaque article vous avez, **où** (entrepôt et emplacement), **dans quel lot** et **jusqu'à quelle date** (DLC). Il garde la trace de chaque entrée et de chaque sortie, calcule le **coût moyen (CUMP)** et la valeur du stock, et vous prévient des ruptures, des stocks bas et des péremptions proches.

C'est aussi l'outil de **traçabilité médicale** : à partir d'un numéro de lot ou de série, vous retrouvez le fournisseur, le stock restant et tous les clients livrés, et vous pouvez bloquer le lot en un clic.

Le stock n'est jamais modifié « à la main » dans une case : toute variation passe par un document (réception, livraison, vente comptoir, ajustement, transfert, inventaire, retour) qui crée un mouvement daté et signé.

## 2. Concepts clés

- **Entrepôt** : un lieu de stockage physique (par exemple « Dépôt Casablanca », « Agence Rabat »). Un seul entrepôt est l'**entrepôt par défaut**.
- **Emplacement** : une zone ou un rayonnage dans un entrepôt, identifié par un code court (ex. `A-01`, `QUAI`, `QUAR`). Quatre types : **Stockage**, **Réception**, **Quarantaine**, **Expédition**. Chaque entrepôt a un emplacement par défaut (`STOCK` à la création). Le code peut être imprimé en étiquette et scanné.
- **Physique** : la quantité réellement présente sur les étagères.
- **Réservé** : la part du physique déjà promise à des commandes client confirmées.
- **Disponible** = Physique − Réservé. C'est ce que vous pouvez encore vendre, transférer ou sortir.
- **Lot** : un numéro de fabrication imprimé sur la boîte, avec sa **DLC** (date limite). Un lot est **Actif** ou **Bloqué**. Pour un produit suivi par DLC sans numéro de lot, le logiciel crée un lot nommé d'après la date (ex. `20270331`).
- **Numéro de série** : identifiant unique d'un appareil (fauteuil, détartreur, lampe…). Chaque unité est suivie individuellement.
- **Mouvement** : une ligne du **Journal des mouvements** (entrée, sortie ou transfert), avec son document d'origine, le tiers ou le motif, l'utilisateur et le coût unitaire. Le journal est **immuable** : une erreur se corrige par un mouvement inverse.
- **Réservation** : à la confirmation d'une commande client, le disponible est réservé lot par lot, **le lot qui périme le plus tôt en premier (FEFO)**.
- **CUMP** (coût unitaire moyen pondéré) : le coût moyen d'achat d'un article, recalculé à chaque réception fournisseur. Il sert à valoriser le stock et à calculer la marge.
- **Seuil minimum** (« Stock minimum » sur la fiche produit) : en dessous, l'article passe en **Stock bas** ; à zéro disponible, en **Rupture**.

## 3. Procédures pas à pas

### 3.1 Créer un entrepôt et ses emplacements
1. Menu **Stock › Entrepôts** (page « Entrepôts et emplacements »).
2. Cliquez **Nouvel entrepôt**.
3. Saisissez le **Code** (ex. `RBT`), le **Nom** (ex. « Agence Rabat ») et l'**Adresse**.
4. Cochez **Entrepôt par défaut** si c'est l'entrepôt principal (l'ancien perd automatiquement ce rôle).
5. Dans **Emplacements**, cliquez **Ajouter** pour chaque zone : **Code** (lettres, chiffres, `.`, `_`, `-` uniquement), **Nom**, **Type** (Stockage, Réception, Quarantaine, Expédition).
6. Enregistrez. Pour modifier un entrepôt existant, cliquez l'icône crayon sur sa carte.

Un emplacement qui contient encore du stock ne peut pas être supprimé : videz-le d'abord par un transfert.

**Étiquettes d'emplacement** : sur la carte de l'entrepôt, cliquez l'icône étiquette (**Étiquettes d'emplacement**), cochez les emplacements (**Tous** par défaut), choisissez le **Format** (planche A4, thermique 50×30 ou 40×25 mm) puis **Générer le PDF**. Chaque étiquette porte le code, le nom et un code-barres Code-128 du code : le scanner dans l'inventaire sélectionne l'emplacement.

### 3.2 Consulter les niveaux de stock
1. Menu **Stock › Niveaux de stock**.
2. Le tableau affiche, par produit : **Physique**, **Réservé**, **Disponible**, **Min**, et le statut (**En stock**, **Stock bas**, **Rupture**). Si vous avez le droit de voir la valorisation, vous voyez aussi **CUMP**, **Valeur** et, en haut, la **Valeur du stock (CUMP)** et le nombre de **Références en stock**.
3. Filtrez par entrepôt (« Tous les entrepôts » par défaut) et par statut. La recherche accepte le nom, la référence ou un code-barres scanné.
4. Cliquez une ligne : le détail s'ouvre par **Entrepôt**, **Emplacement**, **Lot**, **DLC** (en rouge si périmée), **Physique** et **Réservé**, trié du lot qui périme le plus tôt au plus tard.
5. Le lien **Voir les mouvements** ouvre le journal filtré sur ce produit.

### 3.3 Consulter le journal des mouvements
1. Menu **Stock › Mouvements** (page « Journal des mouvements »).
2. Filtrez par produit (**Tous les produits**), par **Lot** (numéro), par entrepôt (**Tous les entrepôts** : un transfert apparaît pour l'entrepôt de départ et pour celui d'arrivée), par utilisateur (**Tous les utilisateurs**), par type (**Tous les types**, Réception, Livraison, Vente comptoir, Transfert, Ajustement +, Ajustement −, Inventaire +, Inventaire −, Retour fournisseur, Retour client) et par période (date de début, date de fin). La recherche trouve un numéro de document, un tiers, un lot ou un produit.
3. Chaque ligne se lit comme une phrase : « Karim (Magasinier) — Réception BR-2026-00008 : +75 Boîte de Gants nitrile M, lot L123, Entrepôt principal / A-01-02 ». Elle donne qui (nom et rôle), le type, le document d'origine, la quantité (+ pour une entrée, − pour une sortie, sans signe pour un transfert « départ → arrivée »), le produit, le lot ou le n° de série et l'emplacement, puis le tiers ou le motif en dessous. La date et la quantité ont leur colonne.
4. Cliquez la phrase pour ouvrir le document d'origine (réception, bon de livraison, ajustement, transfert, inventaire, retour, avoir, expédition).
5. **Exporter Excel** enregistre le journal filtré tel qu'il s'affiche (date, utilisateur, rôle, type, document, produit, référence, lot, péremption, n° de série, quantité, unité, emplacement, tiers ou motif, phrase complète), jusqu'à 5 000 lignes, les plus récentes d'abord.
6. Les mouvements créés à l'installation des données de démonstration n'ont pas d'utilisateur : ils s'affichent « Système ».

### 3.4 Faire un ajustement de stock
Pour une casse, un produit périmé détruit, un stock initial, une erreur constatée hors inventaire.
1. Menu **Stock › Ajustements**, puis **Nouvel ajustement**.
2. Choisissez l'**Entrepôt**, la **Date** et un **Motif** (obligatoire, ex. « Casse », « Péremption », « Stock initial »).
3. Scannez les produits (« Scannez un produit pour l'ajouter… ») ou choisissez-les dans « Ou choisir un produit… ». Un code GS1 remplit automatiquement le lot et la DLC.
4. Pour chaque ligne : **Emplacement**, **Lot**, **DLC** (pour une entrée), **N° de série** si le produit en a, et la **Quantité**. Le bouton **Sortie** (−) ou **Entrée** (+) fixe le sens.
5. **Enregistrer** garde un brouillon modifiable.
6. **Valider** demande confirmation (« Valider et mouvementer le stock ? ») puis crée les mouvements, qui deviennent définitifs. Ce bouton est réservé aux utilisateurs ayant le droit « Valider un ajustement » (Responsable stock, Administrateur).

Un utilisateur qui peut seulement « Ajuster le stock » prépare l'ajustement en brouillon : à la place du bouton **Valider**, il lit « En attente de validation par le responsable stock. ». Le responsable stock ouvre ensuite l'ajustement depuis **Stock › Ajustements**, le contrôle et clique **Valider**.

### 3.5 Transférer du stock (entre entrepôts ou entre emplacements)
1. Menu **Stock › Transferts**, puis **Nouveau transfert**.
2. Choisissez **Depuis** (entrepôt d'origine), **Vers** (entrepôt de destination) et la **Date**. Les deux peuvent être le même entrepôt (ex. étagère `A-01` → quarantaine `QUAR`) : seul l'emplacement de destination doit différer de l'origine.
3. Scannez ou ajoutez les produits. Pour chaque ligne, la **Source (emplacement · lot)** est proposée en **FEFO** (lot qui périme le plus tôt en premier) ; vous pouvez en choisir une autre. Choisissez la **Destination** et la **Quantité** (et les **N° de série** si besoin).
4. Si le produit n'a aucun stock dans l'entrepôt d'origine, le message « Aucun stock de … dans cet entrepôt. » s'affiche.
5. **Enregistrer** (brouillon) ou **Valider** : le stock sort de l'origine et entre à la destination en une seule opération.

### 3.6 Faire un inventaire par scan
1. Menu **Stock › Inventaires**, puis **Nouvel inventaire**.
2. Choisissez l'**Entrepôt** et la **Portée** :
   - **Inventaire tournant** : seuls les articles comptés sont corrigés.
   - **Inventaire total** : tout ce qui n'est pas compté sera mis à zéro à la validation.
3. Ajoutez une note si besoin et cliquez **Démarrer**.
4. Sur l'écran de comptage (pensé pour téléphone ou tablette) :
   - Scannez l'**étiquette d'un emplacement** : il devient l'**Emplacement courant** (message « Emplacement A-01 »).
   - Scannez chaque **produit** : chaque scan ajoute 1. Pour compter un carton de 50, tapez `50` dans **Quantité** puis scannez une fois.
   - Si le produit n'a pas de code GS1, saisissez le lot dans le champ **Lot** (« si pas de GS1 »).
   - Vous pouvez aussi corriger directement la colonne **Compté** d'une ligne : la valeur saisie **remplace** le comptage.
5. Le compteur indique « x / y lignes comptées » et le nombre d'**écart(s)**. Les lignes en écart sont surlignées, la colonne **Écart** est en vert (surplus) ou en rouge (manque).
6. Un utilisateur ayant le droit « Valider un inventaire » (Responsable stock, Administrateur) clique **Valider** (« Valider l'inventaire et corriger le stock ? ») : les écarts deviennent des mouvements **Inventaire +** ou **Inventaire −**. **Annuler** abandonne l'inventaire sans toucher au stock.

Un seul inventaire peut être en cours par entrepôt.

### 3.7 Suivre les alertes
1. Menu **Stock › Alertes**.
2. **Péremptions à venir** : tous les lots encore en stock dont la DLC tombe dans les 90 jours. La colonne **Échéance** affiche `J-45`, `J-12`… (orange à 30 jours ou moins, rouge **Périmé** une fois la date passée).
3. **Ruptures** : articles actifs avec un seuil minimum renseigné et un disponible à zéro.
4. **Stocks bas** : articles dont le disponible est supérieur à zéro mais inférieur ou égal au seuil minimum, les plus urgents en tête.

### 3.8 Rappel de lot
1. Menu **Stock › Rappel de lot**.
2. Tapez ou scannez le numéro de lot ou de série (un code GS1 est lu automatiquement).
3. Pour chaque lot trouvé, l'écran affiche : produit, référence, fabricant, DLC, statut (**Actif** / **Bloqué**), puis trois blocs :
   - **Réceptions (fournisseur)** : date, document, fournisseur, quantité ;
   - **Stock restant** : entrepôt, emplacement, quantité ;
   - **Clients livrés** : date, document (bon de livraison, ticket de caisse, avoir), client, quantité, n° de série. Un retour client apparaît en quantité négative.
4. **Bloquer le lot** (confirmation « Bloquer le lot … ? ») : plus aucune vente ni livraison de ce lot n'est possible, et il n'est plus réservé. **Débloquer** le remet en vente.
5. **CSV** exporte toute la traçabilité du lot (réceptions, livraisons, stock) pour l'envoyer au fournisseur ou à l'autorité sanitaire.

## 4. Règles métier et calculs

### 4.1 Physique, réservé, disponible et statut
- Disponible = Physique − Réservé.
- Statut : **Rupture** si disponible ≤ 0 ; **Stock bas** si disponible ≤ Stock minimum ; sinon **En stock**.
- Toute sortie (livraison, vente comptoir, ajustement −, transfert, inventaire −, retour fournisseur) est refusée si elle dépasse le **disponible** de l'emplacement et du lot concernés. Une livraison peut toutefois utiliser les unités réservées pour sa propre commande.
- Deux sorties simultanées ne peuvent jamais prendre la même dernière unité.

*Exemple* : gants nitrile M, Stock minimum 50. Physique 150 boîtes. La Clinique Atlas confirme une commande de 40 boîtes, le Cabinet Dr Benali une de 70. Réservé = 110, Disponible = 40 → statut **Stock bas** (40 ≤ 50).

### 4.2 Réservation FEFO à la confirmation d'une commande
- Quand une commande client est confirmée, le logiciel réserve, dans l'entrepôt de la commande, le disponible **lot par lot, la DLC la plus proche d'abord**. Les articles sans lot passent après les lots datés.
- Sont **exclus** : les emplacements de type **Quarantaine**, les lots **Bloqués**, les lots **périmés** (DLC dépassée ; un lot reste vendable le jour même de sa DLC).
- S'il n'y a pas assez de disponible, la commande est confirmée quand même : la partie non réservée reste visible sur la commande.
- L'annulation de la commande libère toutes ses réservations. À la livraison, la réservation est consommée, même si le préparateur prend un autre lot que celui réservé.

*Exemple* (aujourd'hui 02/12/2026) : composite A2, stock au Dépôt Casablanca : lot L-2611 (DLC 30/11/2026, 10 unités, périmé), lot L-2703 (DLC 31/03/2027, 30 unités), lot L-2709 (DLC 30/09/2027, 100 unités), lot L-2705 bloqué (20 unités). Commande de 50 unités confirmée : 30 réservées sur L-2703 puis 20 sur L-2709. L-2611 et L-2705 sont ignorés.

### 4.3 CUMP (coût unitaire moyen pondéré)
- Recalculé à la validation d'une réception fournisseur, avec le prix d'achat HT net de remise de la ligne reçue.
- Corrigé aussi à la validation d'une **facture fournisseur** dont le prix diffère du coût de la réception, ou d'un **avoir fournisseur de remise** : seule la part qui concerne les unités encore en stock modifie le CUMP ; la part des unités déjà vendues est enregistrée comme **écart de prix d'achat** (menu **Achats › Écarts de prix d'achat**). Calcul détaillé et exemples : [Achats et réception](achats-reception.md), § 4.7 et 4.8.
- Formule : nouveau CUMP = (quantité en stock × ancien CUMP + quantité reçue × prix d'achat) ÷ (quantité en stock + quantité reçue).
- La quantité en stock est celle de **tous les entrepôts** réunis : le CUMP est unique par article.
- Si le stock était à zéro (ou négatif), le nouveau CUMP est simplement le prix de la réception.
- Les sorties (ventes, transferts, ajustements −) **ne modifient pas** le CUMP. Les entrées hors réception (ajustement +, inventaire +, retour client) entrent au CUMP du moment et **ne le modifient pas** non plus. Un retour fournisseur sort au prix de la réception d'origine, sans modifier le CUMP.
- Le CUMP est arrondi à 4 décimales. Pour un nouvel article sans historique, le CUMP de départ est le **Prix d'achat HT** de la fiche produit.

*Exemple sur deux réceptions à prix différents* (empreinte silicone, boîte) :
| Étape | Quantité en stock | CUMP | Valeur du stock |
|---|---|---|---|
| Réception 1 : 100 boîtes à 45,00 MAD | 100 | 45,00 MAD | 4 500,00 MAD |
| Ventes : 40 boîtes sorties | 60 | 45,00 MAD | 2 700,00 MAD |
| Réception 2 : 90 boîtes à 50,00 MAD | 150 | (60 × 45,00 + 90 × 50,00) ÷ 150 = 7 200,00 ÷ 150 = **48,00 MAD** | 7 200,00 MAD |

### 4.4 Valorisation du stock
Valeur d'un article = Physique × CUMP. La **Valeur du stock (CUMP)** est la somme sur tous les articles en stock (ou sur un seul entrepôt si vous filtrez). Avec l'exemple ci-dessus : 150 × 48,00 = 7 200,00 MAD.

### 4.5 Inventaire : quantités théoriques et écarts
- **Inventaire total** : à l'ouverture, le logiciel liste les lignes à compter (emplacement + produit + lot en stock). À la validation, toute ligne non comptée est considérée comme comptée à 0.
- À la validation, le théorique est **recalculé** : quantité à l'ouverture + mouvements passés pendant l'inventaire. Exemple : théorique 10 à l'ouverture, livraison de 3 pendant le comptage, 7 comptés → théorique 7, aucun écart (et non une perte de 3 en plus de la livraison). Comptez donc chaque emplacement après les mouvements qui le concernent.
- **Inventaire tournant** : seules les lignes scannées sont prises en compte. La quantité théorique est le physique au moment du premier scan de la ligne.
- Écart = Compté − Théorique. Un écart positif crée un mouvement **Inventaire +**, un écart négatif un mouvement **Inventaire −**.
- Les écarts sont valorisés **au CUMP du moment**, qui reste inchangé.
- Un article trouvé mais absent du stock théorique crée une nouvelle ligne (théorique 0).

*Exemple* : CUMP des gants nitrile M = 48,00 MAD. Emplacement A-01 : théorique 120, compté 117 → écart −3, perte de 3 × 48,00 = **144,00 MAD**. Emplacement A-02 : théorique 40, compté 42 → écart +2, gain de 96,00 MAD. Effet net sur la valeur du stock : −48,00 MAD.

### 4.6 Lots, DLC et numéros de série
- Produit suivi par lot : chaque entrée exige un numéro de lot ; produit suivi par DLC : la date est obligatoire à la création du lot.
- Un même numéro de lot ne peut pas avoir deux DLC différentes.
- Une sortie (ajustement −, transfert) doit porter sur un lot existant.
- Un lot **périmé** ou **Bloqué** ne peut jamais être livré ni vendu au comptoir. Il peut en revanche être transféré vers un autre entrepôt (par exemple un entrepôt de quarantaine) ou sorti par ajustement (destruction).
- Produit suivi par n° de série : il faut exactement un numéro par unité ; un numéro déjà en stock ne peut pas rentrer une seconde fois ; un numéro ne peut sortir que de l'emplacement où il se trouve.

### 4.7 Alertes de péremption
Fenêtre fixe de 90 jours. Paliers : J-90 à J-31 (information), J-30 à J-0 (orange), dépassé (rouge **Périmé**). *Exemple* : le 02/12/2026, un lot de DLC 15/01/2027 affiche `J-44` ; un lot de DLC 20/12/2026 affiche `J-18` en orange.

## 5. Statuts et transitions

| Document | Statuts | Transitions |
|---|---|---|
| Ajustement | Brouillon → Validé | Préparé en Brouillon (droit « Ajuster le stock »), validé par le responsable stock (droit « Valider un ajustement »). Modifiable seulement en Brouillon. Validé = définitif. |
| Transfert | Brouillon → Validé | Idem. |
| Inventaire | En cours → Validé ou Annulé | Les comptages ne sont possibles qu'En cours. Annulé = aucun effet sur le stock. |
| Lot | Actif ⇄ Bloqué | Bloquer / Débloquer depuis Rappel de lot. |
| Statut de stock d'un article | En stock / Stock bas / Rupture | Calculé en permanence à partir du disponible et du Stock minimum. |

Un mouvement validé ne se supprime pas : pour corriger, faites un ajustement ou un transfert inverse.

## 6. Permissions

| Droit (écran Utilisateurs et rôles) | Ce qu'il permet | Rôles de démonstration |
|---|---|---|
| Voir le stock | Niveaux de stock, Mouvements, Alertes, Entrepôts (consultation) | Administrateur, Responsable stock, Magasinier, Acheteur, Commercial, Caissier, Comptable |
| Gérer les entrepôts | Créer / modifier entrepôts et emplacements | Administrateur |
| Ajuster le stock | Menu Ajustements : créer et modifier un ajustement en brouillon | Administrateur, Responsable stock |
| Valider un ajustement | Bouton **Valider** d'un ajustement | Administrateur, Responsable stock |
| Transférer du stock | Menu Transferts | Administrateur, Responsable stock, Magasinier |
| Compter le stock (inventaire) | Menu Inventaires, ouvrir un inventaire et scanner | Administrateur, Responsable stock, Magasinier |
| Valider un inventaire | Boutons Valider / Annuler d'un inventaire | Administrateur, Responsable stock |
| Voir la valorisation du stock | Colonnes CUMP et Valeur, total Valeur du stock | Administrateur, Responsable stock, Comptable |
| Gérer les rappels de lot | Recherche de lot, Bloquer / Débloquer, export CSV | Administrateur, Responsable stock, Magasinier |

Le menu n'affiche que les écrans autorisés. Un administrateur peut accorder un droit supplémentaire à un rôle (par exemple « Ajuster le stock » au magasinier en chef, pour qu'il prépare les ajustements que le responsable stock validera) depuis **Paramètres › Utilisateurs et rôles**.

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Stock insuffisant. | La sortie dépasse le disponible de cet emplacement / lot (une partie est peut-être réservée). | Vérifiez le détail dans Niveaux de stock ; choisissez un autre lot ou emplacement, ou libérez la réservation (annuler/modifier la commande). |
| Lot périmé : vente impossible. | La DLC du lot est dépassée. | Livrez un autre lot ; sortez le lot périmé par un ajustement (motif « Péremption »). |
| Lot bloqué. | Le lot a été bloqué depuis Rappel de lot. | Choisissez un autre lot, ou débloquez-le si le rappel est levé. |
| Numéro de lot obligatoire pour ce produit. | Produit suivi par lot, lot non saisi. | Saisissez le lot ou scannez le code GS1. |
| Lot inconnu pour ce produit. | Sortie ou transfert sur un lot qui n'existe pas pour cet article. | Vérifiez l'orthographe du lot dans Niveaux de stock. |
| Date de péremption obligatoire. | Nouveau lot d'un produit suivi par DLC sans date. | Saisissez la DLC. |
| Ce lot existe déjà avec une autre date de péremption. | La DLC saisie diffère de celle déjà connue pour ce lot. | Vérifiez la boîte ; corrigez la date saisie. |
| Un numéro de série par unité est requis. | Le nombre de n° de série ne correspond pas à la quantité. | Saisissez autant de numéros que d'unités. |
| Numéro de série absent de cet emplacement. | Le numéro est vendu, ailleurs ou inconnu. | Recherchez-le dans Rappel de lot. |
| Numéro de série déjà en stock. | Entrée d'un numéro déjà présent. | Vérifiez le numéro ; il s'agit sans doute d'un doublon de saisie. |
| Un inventaire est déjà ouvert pour cet entrepôt. | Un inventaire En cours existe. | Terminez ou annulez l'inventaire en cours. |
| Cet inventaire est clôturé. | Comptage sur un inventaire validé ou annulé. | Ouvrez un nouvel inventaire. |
| Ajoutez au moins une ligne. | Validation d'un document vide. | Ajoutez au moins un produit. |
| Cet emplacement contient encore du stock. | Suppression d'un emplacement non vide. | Transférez son stock ailleurs, puis supprimez-le. |
| Action impossible dans ce statut. | Modification d'un ajustement ou transfert déjà validé. | Créez un nouveau document inverse. |

## 8. Liens avec les autres modules

- [Catalogue](catalogue.md) : suivi par lot, DLC et n° de série, Stock minimum / Stock maximum, Prix d'achat HT (CUMP de départ), codes-barres.
- [Achats et réception](achats-reception.md) : la réception validée fait entrer le stock, crée les lots et recalcule le CUMP ; la facture fournisseur et l'avoir de remise corrigent le CUMP au prorata du stock restant (écarts de prix d'achat) ; le retour fournisseur fait sortir le stock.
- [Ventes](ventes.md) : la confirmation de commande réserve (FEFO), le bon de livraison sort le stock, l'avoir avec « Retour en stock » le fait revenir.
- [Caisse et comptoir](caisse-comptoir.md) : chaque vente comptoir sort le stock immédiatement.
- [Tableau de bord](tableau-de-bord.md) : valeur du stock, ruptures, péremptions, marge calculée au CUMP.
- [Paramètres](parametres.md) : droits des rôles, journal d'activité (validations d'ajustement, de transfert, d'inventaire, blocages de lot).
- Rôles : [responsable stock](../roles/responsable-stock.md), [magasinier](../roles/magasinier.md), [administrateur](../roles/administrateur.md), [acheteur](../roles/acheteur.md).
- FAQ détaillée : [Stock et coûts](../faq/stock-et-couts.md).

## 9. FAQ

**Pourquoi mon disponible est-il inférieur au physique ?**
Parce qu'une partie du stock est réservée pour des commandes confirmées et pas encore livrées. Disponible = Physique − Réservé.

**Le CUMP est-il différent d'un entrepôt à l'autre ?**
Non, il est unique par article, calculé sur le stock de tous les entrepôts. Un transfert ne le change pas.

**Puis-je saisir mon stock de départ ?**
Oui, par un ajustement d'entrée (motif « Stock initial »). Il est valorisé au CUMP de la fiche (le Prix d'achat HT si l'article n'a jamais été reçu).

**Le magasinier peut-il valider un inventaire ?**
Pas avec le rôle de démonstration : il compte, le responsable stock (ou un administrateur) valide. Le droit « Valider un inventaire » peut lui être accordé.

**J'ai préparé un ajustement mais je ne vois pas le bouton Valider : pourquoi ?**
Votre rôle peut préparer les ajustements mais pas les valider : le message « En attente de validation par le responsable stock. » s'affiche. Prévenez le responsable stock, qui validera depuis **Stock › Ajustements**. Tant qu'il n'est pas validé, l'ajustement ne touche pas au stock.

**Pourquoi le CUMP a-t-il changé sans nouvelle réception ?**
Une facture fournisseur à un prix différent de la réception, ou un avoir de remise, a été validé : le CUMP est corrigé pour les unités encore en stock. Le détail est dans **Achats › Écarts de prix d'achat**.

**Que se passe-t-il si un mouvement a lieu pendant un inventaire total ?**
Les quantités théoriques sont figées à l'ouverture. Si 10 boîtes sont livrées pendant le comptage, le compté sera inférieur de 10 au théorique et la validation enregistrera un manque de 10 en plus de la livraison. Bloquez les sorties de l'entrepôt pendant un inventaire total, ou utilisez un inventaire tournant par zone.

**Pourquoi un article à zéro n'apparaît-il pas dans les ruptures ?**
La liste des ruptures ne montre que les articles actifs ayant un Stock minimum renseigné. Renseignez le seuil sur la fiche produit.

**Comment isoler un lot douteux sans le détruire ?**
Bloquez-le dans Rappel de lot : il ne sera plus ni réservé ni livré. Si vous voulez aussi le séparer physiquement, transférez-le vers un entrepôt dédié à la quarantaine (un transfert se fait toujours entre deux entrepôts différents).
