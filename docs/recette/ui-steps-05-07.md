> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# Parcours écran — modules 05 à 07 (libellés FR exacts)

Chemins de menu, boutons et champs tels qu'affichés en français, suivis par les scripts `frontend/e2e/demo/05…07`.
Source des libellés : `frontend/messages/fr.json`. Données : `SCENARIO.md` §5–§7.

## Connexion et changement de compte
- Page **Connexion** : **Adresse e-mail**, **Mot de passe** → **Se connecter**.
- Changer de compte : bouton rond **Compte** → **Se déconnecter**, puis se reconnecter.

## 05 · Achats (`achats@md-guide.test`)
**Commande fournisseur CF-1**
- Menu **Achats › Commandes fournisseur** → bouton **Nouvelle commande**.
- **Fournisseur** : ouvrir la liste, taper « DentaPro » → choisir **DentaPro SARL**.
- **Entrepôt** : « Dépôt Casablanca » proposé par défaut. **Date** : aujourd'hui. **Livraison prévue** : facultatif.
- Lignes : champ **Scannez un produit pour l'ajouter…** (scan de l'EAN) ou **Ou choisir un produit…**.
- Par ligne : **Qté** et **P.U. HT** (gants 100 × 40 ; articaïne 20 × 180 ; thermomètre 5 × 250). Colonnes **Remise %**, **TVA**, **Total HT**.
- Pied : **Total HT** 8 850,00 · **TVA** 1 302,00 · **Total TTC** 10 152,00 MAD.
- Bouton **Enregistrer** (statut **Brouillon**) → bouton **Confirmer** → fenêtre « Confirmer la commande ? » → **Confirmer**. Statut **Confirmée** ; colonne **Reçu** à 0.
- Bouton **Imprimer** : bon de commande PDF (flèche à côté : **Français**, **Arabe**, **Bilingue (FR / AR)**).

## 06 · Réception (`magasin@`, puis `compta@`)
**Réception R1 (magasinier)**
- Menu **Achats › Commandes fournisseur** → ligne DentaPro → bouton **Réceptionner** (ouvre la réception en **Brouillon**, une carte par ligne avec **Attendu**).
- **Emplacement de rangement** : choisir **A-01** (le quai QUAI est seulement proposé).
- Champ **Scannez les articles reçus…** : un scan GS1 par carton apporte produit, **Lot** et **DLC** ; corriger ensuite **Reçu** si besoin.
- Gants : scan lot GNT-2702 → **Reçu** 30 ; scan lot GNT-2709 (nouvelle carte) → **Reçu** 32, **Refusé** 2 → l'**Écart** passe à **Endommagé** → **Motif** (obligatoire) ; bouton **Photo** facultatif.
- Articaïne : scan lot ART-2706 → **Reçu** 18 ; **Écart** = **Manquant** ; **Motif** = « BL fournisseur : 20 annoncées, 18 livrées ».
- Thermomètres : un scan par numéro de série (ou champ **Ajouter un n° de série…**) → **N° de série (3/3)**.
- Bandeau **Progression (reçu / attendu)** : 83 / 125.
- Bouton **Valider** → « Valider la réception ? » → **Confirmer** → message « Réception validée ».
- Fenêtre **Imprimer les étiquettes ?** → **Imprimer** (ou **Plus tard**) → écran **Étiquettes** prérempli (lots, DLC, quantités) → **Générer le PDF**.
- Plus tard : bouton **Étiquettes** sur la réception validée.

**Reliquat**
- **Achats › Commandes fournisseur** → CF-1 : statut **Partiellement reçue**, colonne **Reçu** 60 / 18 / 3.
- Bouton **Réceptionner** → nouvelle réception R2 : **Attendu** 40 / 2 / 2.

**Réception R2 (magasinier)**
- **Emplacement de rangement** A-01 ; scans : gants lot GNT-2712 (**Reçu** 40), articaïne lot ART-2706 ×2, séries TH-0004 et TH-0005.
- **Valider** → **Confirmer** → **Plus tard**. CF-1 passe en **Reçue**.

**CUMP (comptable — le magasinier ne voit pas la valorisation)**
- Menu **Stock › Niveaux de stock** : colonnes **Physique**, **Réservé**, **Disponible**, **CUMP**, **Valeur** ; carte **Valeur du stock (CUMP)**.
- Après R1 : gants 60 · 40,00 · 2 400,00 ; articaïne 18 · 180,00 · 3 240,00 ; thermomètre 3 · 250,00 · 750,00 ; total 6 390,00 MAD.
- Après R2 : 100 / 20 / 5 ; total 8 850,00 MAD.

**Facture fournisseur FF-1 (comptable)**
- Depuis une réception validée : bouton **Facture fournisseur** (facture cette seule réception). FF-1 couvre R1 + R2 : brouillon préparé hors écran (voir remarque).
- Menu **Achats › Factures fournisseur** → ligne DentaPro **Brouillon** : une ligne par lot reçu.
- **Réf. fournisseur** = DP-2026-118 ; **P.U. HT** des 3 lignes de gants = 42.
- Pied : **Total HT** 9 050,00 · **TVA** 1 342,00 · **Total TTC** 10 392,00 MAD.
- **Valider** → « Valider la facture fournisseur ? » → **Confirmer**. Statut **Validé** ; **Reste dû** 10 392,00 MAD.

**Écarts de prix d'achat**
- Menu **Achats › Écarts de prix d'achat** : une ligne par lot de gants ; **Écart unitaire HT** 2,00 ; **CUMP avant → après** jusqu'à 42,00 ; **Revalorisation du stock** 200,00 au total ; **Écart de prix** 0,00 (tout le stock est encore là).
- **Stock › Niveaux de stock** : gants CUMP 42,00, valeur 4 200,00 ; **Valeur du stock (CUMP)** 9 050,00 MAD.

**Avoir fournisseur AF-1 (comptable)**
- Menu **Achats › Avoirs fournisseur** → **Nouvel avoir (remise)**.
- **Fournisseur** DentaPro SARL ; **Type** = **Remise** ; **Réf. avoir fournisseur** = DP-AV-031 ; **Motif** (obligatoire).
- Ligne articaïne (scan) : **Qté** 1, **P.U. HT** 100 → **Total HT** 100,00 · **TVA** 7,00 · **Total TTC** 107,00 MAD.
- **Enregistrer** → **Valider** → « Valider cet avoir fournisseur ? » → **Confirmer** ; **Disponible** 107,00 MAD ; lien **Écart de prix** −100,00 MAD.
- **Imputer** → fenêtre **Imputer …** (répartition automatique sur FF-1) → **Imputer**. Carte **Factures soldées par cet avoir**.
- Contrôles : CUMP articaïne inchangé (180,00) ; FF-1 **Avoirs imputés** 107,00 MAD, **Reste dû** 10 285,00 MAD ; **Tiers › Fournisseurs** : colonne **Solde** DentaPro 10 285,00.
- À éviter pour ce scénario : bouton **Avoir (remise)** de la facture FF-1 (lignes rattachées aux réceptions : la remise baisserait le CUMP de l'articaïne).

## 07 · Stock (`stock@md-guide.test`)
**Niveaux**
- **Stock › Niveaux de stock** : gants 100 / 0 / 100, articaïne 20, thermomètres 5. Clic sur une ligne : détail par **Emplacement**, **Lot**, **DLC**.

**Transfert A-01 → A-02**
- **Stock › Transferts** → **Nouveau transfert**. **Depuis** = Dépôt Casablanca ; **Vers** = Dépôt Casablanca (à choisir avant d'ajouter une ligne).
- Scan GS1 du lot GNT-2712 → **Source (emplacement · lot)** « A-01 · GNT-2712 » ; **Destination** = A-02 ; **Quantité** 10.
- **Valider** → « Valider et mouvementer le stock ? » → **Confirmer**.

**Ajustement (casse)**
- **Stock › Ajustements** → **Nouvel ajustement**. **Motif** = Casse.
- Scan GS1 articaïne lot ART-2706 → **Emplacement** A-01, **Lot** ART-2706 ; bouton **Sortie** (−) → **Quantité** 1.
- **Valider** → **Confirmer**. Articaïne 19 ; CUMP 180,00 ; valeur −180,00.

**Inventaire au scan**
- **Stock › Inventaires** → **Nouvel inventaire** : **Portée** = **Inventaire tournant** (« Seuls les articles comptés sont corrigés. ») ; **Notes** → **Démarrer**.
- Champ **Scannez un emplacement ou un produit…** : scanner l'étiquette **A-01** (message « Emplacement A-01 ») ; **Quantité** = 29 ; scanner le GS1 du lot GNT-2702.
- Ligne : **Théorique** 30, **Compté** 29, **Écart** −1 ; « 1 écart(s) ». **Valider** → « Valider l'inventaire et corriger le stock ? » → **Confirmer**. Gants 99.

**Alertes DLC**
- **Stock › Alertes**, carte **Péremptions à venir** (J-90 / J-30 / J-0) : lot GNT-2702, DLC 28/02/2027, 29 en stock.

**Rappel de lot (consultation)**
- **Stock › Rappel de lot** : champ **N° de lot ou de série (ou scannez un GS1)…** = ART-2706.
- Sections **Réceptions (fournisseur)** (DentaPro, 18 puis 2), **Stock restant** (A-01 : 19), **Clients livrés**. Bouton **Exporter en CSV**.
- Ne pas cliquer **Bloquer le lot** dans le guide.

## Remarque
- Facturer plusieurs réceptions en une facture n'existe pas à l'écran (bouton **Facture fournisseur** = une réception) ; le script prépare le brouillon FF-1 par l'API puis fait tout le reste à l'écran.
