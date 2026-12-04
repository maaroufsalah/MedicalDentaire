---
module: catalogue
titre: Catalogue — produits, variantes, codes-barres, prix et étiquettes
rôles: [administrateur, acheteur, magasinier, commercial, caissier, comptable]
mots-clés: [produit, fiche produit, variante, SKU, code-barres, EAN-13, GTIN, GS1, scan, douchette, lot, numéro de série, péremption, DLC, dispositif médical, prix de vente HT, prix d'achat HT, TVA, liste de prix, palier de quantité, remise, import Excel, export Excel, étiquettes, ZPL, Zebra, catégorie, marque, unité]
langue: fr
mis_à_jour: 2026-12-03
---

# Catalogue

## À quoi il sert

Le Catalogue est la référence unique de tout ce que la société achète, stocke et vend : gants, composites, implants, instruments, consommables médicaux… Chaque produit y est décrit une seule fois (nom, catégorie, marque, unité, TVA, traçabilité) et toutes les autres fonctions s'appuient dessus : réception de marchandise, stock, devis, factures, vente comptoir.

Le Catalogue sert aussi à :
- retrouver un produit en un geste : on scanne son code-barres et sa fiche s'ouvre ;
- fixer les prix de vente HT et les prix négociés par type de client (listes de prix avec paliers de quantité) ;
- charger ou mettre à jour des centaines de produits d'un coup par fichier Excel ;
- imprimer des étiquettes code-barres (planche A4, rouleau thermique ou imprimante Zebra).

Menu : **Catalogue** → **Produits**, **Catégories**, **Marques**, **Listes de prix**, **Étiquettes**.

## Concepts clés

**Produit** — l'article tel que le client le connaît, par exemple « Gants d'examen nitrile non poudrés ». Il porte les informations communes : nom, nom en arabe, catégorie, marque, unité, TVA, description, traçabilité et informations « Dispositif médical ».

**Variante** — une déclinaison vendable du produit (taille, couleur, conditionnement…), par exemple « Taille M » et « Taille L ». C'est la variante qui a un SKU, un prix d'achat, un prix de vente, des seuils de stock et des codes-barres. Un produit a toujours au moins une variante.

**SKU** — la référence interne unique d'une variante (ex. `GANT-NIT-M`). Lettres, chiffres et `. _ / -` uniquement ; il est enregistré en majuscules. Deux variantes ne peuvent pas avoir le même SKU, même dans deux produits différents.

**Code-barres** — une variante peut avoir plusieurs codes (EAN-13, EAN-8, UPC, code fournisseur…). L'un d'eux est le code principal, imprimé sur les étiquettes. Un code-barres appartient à une seule variante dans toute la base.
- Code **fournisseur** : celui imprimé par le fabricant sur l'emballage.
- Code **interne** : si une variante n'a aucun code, le logiciel génère un EAN-13 interne à l'enregistrement. Il commence par le préfixe défini dans **Paramètres** → **Société** (« Préfixe des codes-barres internes (20 à 29) », par défaut 21). Il est marqué « interne » sur la fiche.

**GTIN / GS1** — sur les dispositifs médicaux, le code DataMatrix ou GS1-128 contient le GTIN du produit, souvent avec le numéro de lot, la date de péremption et le numéro de série. Au scan, le logiciel extrait le GTIN pour trouver le produit, et récupère lot et date quand l'écran en a besoin (étiquettes, réception).

**Traçabilité** — trois interrupteurs par produit, dans la carte « Traçabilité » :
- « Suivi par lot » : chaque entrée en stock exige un numéro de lot ;
- « Date de péremption (DLC) » : chaque lot porte une date de péremption ; les sorties se font du plus proche périmé au plus lointain (FEFO) ;
- « Numéros de série » : chaque unité est identifiée par son numéro de série (implants, appareils).
Par défaut, un nouveau produit est suivi par lot et par DLC, sans numéro de série.

**Dispositif médical** — carte de la fiche avec « Fabricant », « Référence fabricant », « Classe du dispositif » (Classe I, IIa, IIb ou III) et « N° d'enregistrement ».

**Prix** — sur chaque variante : « Prix d'achat HT » (prix d'achat de référence) et « Prix de vente HT » (prix de vente de base). Le coût moyen pondéré (CUMP) est ensuite tenu par le stock ; à la création, il démarre au prix d'achat.

**Liste de prix** — un tarif nommé (ex. « Revendeur », « Grossiste ») qui remplace le prix de base pour certains clients, avec des **paliers de quantité** (« À partir de »). Une liste peut être marquée « Par défaut ».

**Catégories, unités, marques** — classement du catalogue. Les catégories peuvent avoir une catégorie parente (deux niveaux). Les unités (Pièce, Boîte, Carton…) se gèrent dans l'onglet « Unités » de l'écran Catégories.

## Procédures pas à pas

### Retrouver un produit en scannant
1. Ouvrez **Catalogue** → **Produits**.
2. Scannez le code-barres avec la douchette (sans cliquer dans un champ), ou cliquez sur **Caméra** pour scanner avec la caméra du téléphone ou de la tablette.
3. La fiche du produit s'ouvre directement. Si le code n'existe pas, un bip d'erreur retentit et le message « Code inconnu : … » s'affiche.

Le scan fonctionne avec un EAN classique, un code GS1 (DataMatrix) ou le SKU. Vous pouvez aussi taper un nom, un SKU ou un code-barres complet dans la recherche de la liste, et filtrer par catégorie (« Toutes les catégories »).

### Créer un produit
1. **Catalogue** → **Produits** → **Nouveau produit**.
2. Carte « Informations générales » : saisissez le **Nom** (obligatoire), le « Nom en arabe », choisissez la **Catégorie**, l'**Unité** et la **TVA** (obligatoires ; la TVA par défaut est préremplie), éventuellement la « Marque » et la « Description ».
3. Carte « Traçabilité » : réglez « Suivi par lot », « Date de péremption (DLC) », « Numéros de série » et « Actif ».
4. Carte « Dispositif médical » (facultatif) : « Fabricant », « Référence fabricant », « Classe du dispositif », « N° d'enregistrement ».
5. Carte « Variantes et codes-barres » : pour la première variante, saisissez le **SKU**, la « Variante (taille, couleur…) », « Prix d'achat HT », « Prix de vente HT », « Stock minimum » et « Stock maximum ».
6. Pour ajouter le code-barres fournisseur, cliquez dans le champ « Ajouter un code… » et scannez l'emballage (ou tapez le code puis Entrée). Sans code, un EAN-13 interne sera généré.
7. Pour une autre taille ou couleur, cliquez sur **Ajouter une variante** et recommencez l'étape 5.

### Créer d'un coup toutes les tailles et couleurs (grille de variantes)
Pour un article décliné en tailles et en couleurs (blouse, chaussure, gant…) :
1. Sur la fiche produit, saisissez d'abord le **SKU** de la première variante (il sert de base, ex. `BLS`) et ses prix.
2. Carte « Variantes et codes-barres » → **Générer une grille**.
3. « Attribut 1 » : `Taille`, « Valeurs » : `S, M, L` ; « Attribut 2 » (facultatif) : `Couleur`, « Valeurs » : `Blanc, Bleu`. La fenêtre annonce « 6 variantes à créer ».
4. **Générer** : une variante par combinaison, avec un SKU déduit (`BLS-S-BLANC`, `BLS-S-BLEU`…), le nom « S / Blanc » et les prix de la première variante. Les combinaisons déjà présentes ne sont pas recréées.
5. Ajustez si besoin un prix ou un seuil, puis **Enregistrer**.

Chaque variante garde ses **Attributs** (ligne « Attributs » sous la variante) : vous pouvez les modifier, en ajouter (bouton **Attribut**, ex. « Longueur ») ou en retirer. Ce sont ces attributs qui permettent à la caisse d'afficher la grille taille × couleur avec le stock de chaque combinaison.
8. Cliquez sur **Enregistrer**. Le message « Enregistré » confirme la création.

### Modifier ou désactiver un produit
1. Ouvrez la fiche (clic dans la liste ou scan).
2. Modifiez les champs, puis **Enregistrer**.
3. Pour ne plus proposer un produit sans perdre son historique, décochez « Actif » (produit entier) ou l'interrupteur de la variante concernée.
4. **Supprimer** (avec confirmation « Supprimer cet élément ? ») retire le produit du catalogue ; les documents déjà émis le conservent.

### Exporter et importer le catalogue en Excel
Export :
1. **Catalogue** → **Produits** → **Exporter**. Le fichier `produits.xlsx` contient une ligne par variante.

Import (création ou mise à jour en masse) :
1. Préparez un fichier .xlsx avec ces colonnes (la première ligne porte les titres) : Produit, Nom arabe, SKU, Variante, Catégorie, Marque, Unité, TVA %, Prix achat HT, Prix vente HT, Code-barres, Stock min, Stock max, Lots, Péremption, Séries, Fabricant, Réf. fabricant, Classe DM, N° enregistrement. Le plus simple est de partir d'un export.
2. **Catalogue** → **Produits** → **Importer**, choisissez le fichier.
3. Le « Rapport d'importation » indique le nombre de produits créés, mis à jour et les erreurs, avec le numéro de « Ligne » de chaque erreur. Corrigez ces lignes et réimportez : les lignes déjà importées sont simplement mises à jour.

### Gérer les listes de prix et les paliers
1. **Catalogue** → **Listes de prix**.
2. **Nouvelle liste** : saisissez le **Code** (ex. `REVENDEUR`), le **Nom** et cochez « Par défaut » si cette liste doit s'appliquer à tous les clients sans tarif particulier. **Enregistrer**.
3. Sélectionnez la liste à gauche, puis **Ajouter un prix** : choisissez le **Produit** (variante), le « Prix HT » et la quantité « À partir de ». Pour un palier, ajoutez une deuxième ligne pour le même produit avec une quantité plus élevée.
4. Le tableau affiche pour chaque prix le « Prix de base », le « Prix HT » de la liste et la « Remise » calculée.
5. Pour rattacher une liste à des clients : sur la fiche client (champ « Liste de prix ») ou par type de client avec **Tiers** → **Clients** → **Listes de prix par type** (voir [tiers.md](tiers.md)).

### Imprimer des étiquettes
1. **Catalogue** → **Étiquettes** (ou bouton **Étiquettes** à côté des codes-barres d'une variante sur la fiche produit, qui préremplit la variante).
2. Ajoutez les produits avec « Ajouter un produit… » ou scannez-les : chaque scan ajoute une étiquette ; un code GS1 remplit aussi le lot et la DLC.
3. Pour chaque ligne, complétez si besoin le « Lot », la date de péremption et la « Quantité » (1 à 1 000).
4. Choisissez le « Format » : « Planche A4 (24 étiquettes 70×37 mm) », « Thermique 50×30 mm » ou « Thermique 40×25 mm ». Activez « Afficher le prix TTC » si l'étiquette doit porter le prix.
5. Cliquez sur **Générer le PDF** (ouvre le PDF à imprimer) ou **Télécharger le ZPL** pour une imprimante Zebra (formats thermiques uniquement).

### Gérer catégories, unités et marques
1. **Catalogue** → **Catégories** : onglet « Catégories » (**Nouvelle catégorie**, avec « Catégorie parente » facultative) ou onglet « Unités » (**Nouvelle unité**).
2. **Catalogue** → **Marques** → **Nouvelle marque**.

## Règles métier et calculs

### Quel prix est proposé sur un devis, une commande ou au comptoir ?
Pour un client et une quantité donnés, le prix unitaire HT est cherché dans cet ordre :
1. la liste de prix inscrite sur la fiche du client ;
2. sinon, la liste associée à son type de client (« Listes de prix par type ») ;
3. sinon, la liste marquée « Par défaut » ;
4. dans la liste retenue, le palier le plus élevé dont la quantité « À partir de » est atteinte ;
5. si la liste ne contient pas ce produit (ou aucun palier n'est atteint), le prix « Prix de vente HT » de la variante.

Quand la quantité change sur une ligne, le prix est recalculé automatiquement, sauf si vous l'avez saisi à la main.

**Exemple chiffré** — Gants nitrile taille M, « Prix de vente HT » = 45,00 MAD, TVA 20 %. La liste « Revendeur » contient trois paliers : à partir de 1 → 40,00 MAD ; à partir de 10 → 37,50 MAD ; à partir de 50 → 35,00 MAD. La Clinique Atlas, de type Clinique, n'a pas de liste sur sa fiche mais le type Clinique est associé à « Revendeur ».
- Commande de 24 boîtes : palier atteint = 10 → prix 37,50 MAD HT.
- Total HT = 24 × 37,50 = 900,00 MAD ; TVA 20 % = 180,00 MAD ; TTC = 1 080,00 MAD.
- Colonne « Remise » dans la liste de prix pour ce palier : 1 − 37,50 / 45,00 = 16,67 %.
- Si le Cabinet Dr Benali (Cabinet dentaire, sans liste ni liste par type, et sans liste par défaut) commande 24 boîtes, il paie le prix de base : 24 × 45,00 = 1 080,00 MAD HT, soit 1 296,00 MAD TTC.

### TVA et prix TTC sur les étiquettes
Chaque produit porte un taux de TVA (taux marocains : 20 %, 14 %, 10 %, 7 % ou 0 %). Le prix TTC imprimé sur l'étiquette = « Prix de vente HT » × (1 + taux), arrondi au centime.
Exemple : composite dentaire à 289,90 MAD HT, TVA 20 % → 289,90 × 1,20 = 347,88 MAD TTC. Un médicament à 7 % vendu 120,00 MAD HT → 128,40 MAD TTC.
L'étiquette utilise le prix de base, pas les prix des listes.

### Codes-barres
- Un code de 8, 12 ou 13 chiffres doit avoir une clé de contrôle valide, sinon il est refusé.
- Un même code ne peut pas figurer deux fois sur un produit, ni appartenir à deux produits.
- Le code interne généré est un EAN-13 : préfixe société (2 chiffres, 20 à 29) + compteur sur 10 chiffres + clé de contrôle, par exemple `2100000000012`. Le compteur ne revient jamais en arrière et saute les codes déjà utilisés.
- Si aucun code n'est marqué principal, le premier code de la variante devient le code principal.

### Coût moyen à la création
Quand une variante est créée (à la main ou par import), son coût moyen démarre à son prix d'achat HT. Exemple : variante créée avec « Prix d'achat HT » = 30,00 MAD → coût moyen 30,00 MAD jusqu'à la première réception, qui le recalcule (voir [stock.md](stock.md)).

### Seuils de stock
« Stock maximum » doit être supérieur ou égal à « Stock minimum » quand il est renseigné (0 = pas de maximum). Ces seuils alimentent les alertes de stock.

### Import Excel
- Une ligne = une variante ; les lignes qui ont le même nom dans la colonne « Produit » forment un seul produit.
- Le SKU sert de clé : un SKU existant met à jour la variante, un SKU nouveau la crée.
- Obligatoires : Produit, SKU, Catégorie. Une catégorie, une marque ou une unité inconnue est créée automatiquement (unité « Pièce » si la colonne est vide).
- « TVA % » doit correspondre à un taux existant, sinon la TVA par défaut est utilisée.
- Colonnes Lots / Péremption / Séries : Oui / Non (ou 1 / 0, X). Une cellule vide ne change pas la valeur existante.
- Une ligne en erreur est ignorée, les autres sont importées.

Exemple : un fichier de 120 lignes dont 100 SKU nouveaux, 17 existants et 3 erreurs donne « 100 créé(s) », « 17 mis à jour », « 3 erreur(s) ».

### Étiquettes
Au maximum 1 000 étiquettes par ligne et 5 000 par impression. Le ZPL n'est disponible que pour les formats thermiques.

## Statuts et transitions

Les produits n'ont pas de cycle de vie documentaire, seulement deux états :

| État | Effet |
|---|---|
| Actif | Proposé dans les recherches de produits (devis, commandes, réceptions, comptoir, listes de prix). |
| Inactif | N'est plus proposé dans les recherches ; reste visible dans la liste Produits et dans les documents existants. |

L'état se règle au niveau du produit (« Actif » dans la carte Traçabilité) et de chaque variante (interrupteur sur la ligne). Une variante retirée de la fiche, ou un produit supprimé, est masqué mais conservé pour l'historique.

La traçabilité (lots, DLC, séries) peut être modifiée sur la fiche ; changez-la de préférence avant toute entrée en stock.

## Permissions

| Action | Permission | Rôles de démonstration |
|---|---|---|
| Voir les produits, catégories, marques, listes de prix ; scanner ; **Exporter** | Voir le catalogue | Tous les rôles |
| Créer, modifier, supprimer un produit, une catégorie, une marque, une unité | Gérer les produits | Administrateur, Acheteur |
| **Importer** un fichier Excel | Importer des produits | Administrateur |
| Créer ou modifier une liste de prix et ses prix ; **Listes de prix par type** | Gérer les prix | Administrateur |
| Menu **Étiquettes** et impression | Imprimer des étiquettes | Administrateur, Magasinier |

Sans « Gérer les produits », la fiche produit s'ouvre en lecture seule (pas de bouton **Enregistrer**). Les rôles se règlent dans **Paramètres** → **Utilisateurs et rôles** (voir [parametres.md](parametres.md)). Guides par rôle : [administrateur](../roles/administrateur.md), [acheteur](../roles/acheteur.md), [magasinier](../roles/magasinier.md), [commercial](../roles/commercial.md), [caissier](../roles/caissier.md), [comptable](../roles/comptable.md).

## Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Code inconnu : 6111234567890 | Le code scanné n'est enregistré sur aucune variante. | Ouvrez le produit concerné et ajoutez ce code dans « Ajouter un code… », ou créez le produit. |
| Ce code-barres appartient déjà à un autre produit. | Le code saisi est déjà rattaché à une autre variante. | Recherchez ce code dans la liste Produits pour trouver la fiche qui le porte ; retirez-le de la mauvaise fiche. |
| Le même code-barres est saisi deux fois. | Deux variantes du même produit portent le même code. | Chaque taille ou couleur doit avoir son propre code. |
| Clé de contrôle du code-barres invalide. | Erreur de saisie : le dernier chiffre ne correspond pas. | Rescannez l'emballage plutôt que de taper le code. |
| Ce SKU est déjà utilisé. | Le SKU existe déjà sur une autre variante. | Choisissez un SKU unique (ex. ajoutez la taille : `GANT-NIT-M`). |
| Valeur invalide (sous le SKU) | Le SKU contient un espace ou un caractère interdit. | Utilisez seulement lettres, chiffres et `. _ / -`. |
| Champ obligatoire | Nom, catégorie, unité, TVA ou SKU manquant. | Complétez les champs en rouge. |
| Vérifiez les champs en rouge. | Une valeur est refusée (prix négatif, stock max inférieur au stock min…). | Corrigez les champs signalés. |
| Rapport d'importation : « Ligne 14 — … » | La ligne 14 du fichier est incomplète ou incohérente (SKU en double dans le fichier, prix négatif, classe DM inconnue, code-barres déjà utilisé…). | Corrigez la ligne dans Excel et réimportez le fichier. |
| Action non autorisée. | Votre rôle n'a pas la permission nécessaire. | Demandez-la à l'administrateur. |
| Bouton « Télécharger le ZPL » grisé | Le format « Planche A4 » est sélectionné. | Choisissez un format thermique. |

## Liens avec les autres modules

- **Stock** ([stock.md](stock.md)) : niveaux, lots, numéros de série, FEFO, coût moyen et alertes min/max s'appuient sur les variantes et leur traçabilité.
- **Achats et réception** ([achats-reception.md](achats-reception.md)) : le scan GS1 à la réception identifie le produit par son GTIN et impose lot, DLC ou série selon la fiche ; après réception, on peut imprimer les étiquettes des lots reçus.
- **Ventes** ([ventes.md](ventes.md)) : prix proposés par les listes de prix et les paliers ; TVA de chaque ligne issue du produit.
- **Vente comptoir** ([caisse-comptoir.md](caisse-comptoir.md)) : vente par scan ; le choix d'un client recalcule les prix selon sa liste.
- **Tiers** ([tiers.md](tiers.md)) : liste de prix sur la fiche client et listes de prix par type de client.
- **Paramètres** ([parametres.md](parametres.md)) : taux de TVA, préfixe des codes-barres internes, rôles et permissions.

## FAQ

**Comment mettre un produit en vitrine sur le site public ?** Ouvrez la fiche produit, carte **Site vitrine** : cochez **Mis en avant sur le site** (12 produits au maximum) et ajoutez la **Photo du produit** (JPEG, PNG ou WebP, 4 Mo maximum). La même photo s'affiche à la caisse. Les catégories visibles sur le site se règlent dans **Paramètres** → **Site vitrine**, bloc **Catégories affichées**.

**Un produit existe en 3 tailles : un produit ou trois ?**
Un seul produit avec trois variantes (S, M, L). Chaque variante a son SKU, son prix et son code-barres ; le stock est suivi par variante.

**Le fournisseur n'a pas mis de code-barres sur l'emballage. Comment scanner ?**
Laissez la variante sans code : un EAN-13 interne est créé à l'enregistrement. Imprimez ensuite les étiquettes depuis le bouton **Étiquettes** de la fiche et collez-les sur les boîtes.

**Pourquoi le prix proposé au client n'est pas le prix de la fiche produit ?**
Parce qu'une liste de prix s'applique : celle du client, celle de son type, ou la liste par défaut, avec éventuellement un palier de quantité. Exemple : 24 boîtes à 37,50 MAD au lieu de 45,00 MAD pour un revendeur.

**Je change le prix de vente d'un produit : les devis déjà faits changent-ils ?**
Non. Le nouveau prix s'applique aux lignes saisies ensuite ; les documents existants gardent leurs prix.

**Peut-on mettre à jour tous les prix d'un coup ?**
Oui : **Exporter**, modifiez la colonne « Prix vente HT » dans Excel, puis **Importer**. Les SKU existants sont mis à jour.

**Le scan d'une boîte d'implants ouvre bien la fiche, mais où est le lot ?**
Sur l'écran Produits, le scan sert seulement à ouvrir la fiche. Le lot, la date et le numéro de série contenus dans le code GS1 sont utilisés là où ils comptent : réception, étiquettes, livraison et comptoir.

**Puis-je supprimer un produit déjà vendu ?**
Oui, il disparaît du catalogue mais les factures et mouvements de stock passés restent intacts. Il est souvent préférable de le passer simplement en « Inactif ».
