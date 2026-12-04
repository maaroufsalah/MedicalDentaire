> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# Parcours écran par écran — modules 08 à 12

Chemins de menu, boutons et champs exacts de l'interface FR (`frontend/messages/fr.json`), dans l'ordre des scripts
`frontend/e2e/demo/08-ventes` à `12-analyse`. Données : `SCENARIO.md` §8 à §12. Les confirmations s'acceptent avec
**Confirmer** sauf mention contraire.

## 08 · Ventes (`ventes@`, avoir émis par `compta@`)

**Devis DV-1**
- Ventes → Devis → **Nouveau devis**.
- **Client** : rechercher « Benali » → *Cabinet Dr Benali*. (Message tant qu'aucun client : « Choisissez d'abord le client : les prix viennent de sa liste de prix. »)
- **Ou choisir un produit…** : GNT-NIT-M, puis colonne **Qté** = 20 → **P.U. HT** passe de 60 à 55 (palier dès 10).
- Ajouter ART-4-50 (Qté 5, 260) et THERM-IR (Qté 1, 450).
- Pied du tableau : **Total HT** 2 850,00 · **TVA** 401,00 · **Total TTC** 3 251,00 MAD.
- **Enregistrer** → **Marquer comme envoyé** (statut Envoyé) → **Accepter** (statut Accepté).

**Commande CC-1**
- Sur le devis : **Transformer en commande** → fenêtre : **Entrepôt** (Dépôt Casablanca) → **Transformer en commande**.
- Commande brouillon → **Confirmer** (« Le stock disponible est réservé, lots à péremption la plus proche en premier. ») → statut Confirmée.
- Ligne **Encours** sous le client : 3 251,00 MAD.
- Contrôle : Stock → **Niveaux de stock**, recherche par SKU : colonnes **Physique / Réservé / Disponible** = gants 99 / 20 / 79, articaïne 19 / 5 / 14, thermomètre 5 / 1 / 4.

**Bon de livraison BL-1 (scan, FEFO)**
- Ventes → Commandes client → ligne Cabinet Dr Benali (Confirmée) → **Préparer la livraison**.
- Colonne **Lot** : gants GNT-2702 (DLC la plus proche), **À livrer** 20 ; articaïne ART-2706, 5.
- Champ « **Scannez chaque article préparé…** » : 20 scans gants (lot GNT-2702), 5 articaïne (ART-2706), 1 thermomètre (série TH-0001). **Préparé** : 26 / 26.
- **Valider** (« Le stock sort de l'entrepôt ; le bon de livraison n'est plus modifiable. ») → statut Validé.

**Facture FA-1**
- Sur le BL : **Facturer** → « Facture brouillon » (totaux 2 850,00 / 401,00 / 3 251,00) → **Émettre** (« Le numéro légal est attribué… »).
- Statut Émise ; **Échéance** = date + 30 jours ; **Reste dû** 3 251,00 MAD.
- Contrôle stock : Niveaux de stock → clic sur la ligne gants : lot GNT-2702 = 9 ; articaïne ART-2706 = 14.

**Avoir AV-1**
- Ventes → Factures → FA-1 → **Créer un avoir** → fenêtre « Avoir sur FA-… » :
  - ligne gants, **Qté** 2 ; **Motif** « Geste commercial » ;
  - décocher **Remettre les articles en stock (retour client)** → **Créer**.
- Avoir brouillon : 110,00 / 22,00 / 132,00 ; message « Brouillon : l'émission est faite par un utilisateur habilité… ».
- `compta@` : Ventes → **Avoirs** → ligne Benali (Brouillon) → **Émettre l'avoir** → statut Émise.
- Lien **Facture** → FA-1 : **Avoirs** 132,00 · **Reste dû** 3 119,00 ; **Encours** 3 119,00.

**Plafond de crédit**
- `ventes@` : Ventes → Commandes client → **Nouvelle commande** → Client Benali ; THERM-IR Qté 4 (450), ART-4-50 Qté 10 (260) → 4 400,00 / 542,00 / 4 942,00 → **Enregistrer**.
- **Confirmer** → fenêtre « **Plafond de crédit dépassé** » : Encours 3 119,00 · Montant de l'opération 4 942,00 · Encours après opération 8 061,00 · Plafond 5 000,00 ; le commercial n'a pas le droit de déroger (« Demandez à un utilisateur habilité… »).
- **Annuler** (fenêtre) → **Annuler la commande** → statut Annulé.

**Commande CC-3 et facture FA-2**
- **Nouvelle commande** Benali : THERM-IR 1 (450), ART-4-50 2 (260) → 970,00 / 126,40 / 1 096,40 → **Enregistrer** → **Confirmer**.
- **Préparer la livraison** → scan série TH-0003 + 2 articaïne ART-2706 (3 / 3) → **Valider** → **Facturer** → **Émettre**.
- **Encours** Benali 4 215,40 MAD (≤ 5 000).

## 09 · Livraisons (`ventes@` → `livreur@` → `compta@`)

**Commande CC-2, BL, FA-3** (`ventes@`)
- Ventes → Commandes client → **Nouvelle commande** → Client *Clinique Atlas* ; gants Qté 50 → **P.U. HT** 50 (palier dès 50), articaïne 4 × 240, thermomètre 1 × 420 → 3 880,00 / 651,20 / 4 531,20 → **Enregistrer** → **Confirmer**.
- **Préparer la livraison** : lots proposés GNT-2702 (9), GNT-2709 (30), GNT-2712 (11 ; peut être réparti sur A-01 / A-02), ART-2706 (4).
- Scanner chaque unité (GS1 lot + DLC) et le thermomètre TH-0002 → 55 / 55 → **Valider** → **Facturer** → **Émettre**.

**Expédition**
- Livraisons → **Expéditions** → **Nouvelle expédition**.
- Bloc « Bons de livraison à expédier » : cocher le BL de Clinique Atlas.
- Bloc « Expédition » : **Adresse** (25 boulevard Zerktouni), **Ville** (Casablanca), **Contact** (Dr Amina Kettani), **Mode** = Livreur interne, **Livreur** = Rachid Amrani.
- **Montant à encaisser** proposé : 4 542,53 (FA-3 4 531,20 + droit de timbre 11,33) → **Créer l'expédition** (statut À préparer).
- **Marquer prête** → statut Prête.

**Tournée** (`livreur@`)
- Livraisons → **Ma tournée** → carte *Clinique Atlas* (À encaisser 4 542,53) → **Démarrer** → **Livrée**.
- Fenêtre « Confirmer la livraison · Clinique Atlas » : **Nom du réceptionnaire**, **Signature** (signer dans le cadre), **Montant encaissé** 4 542,53, **Mode** Espèces → **Valider la livraison** (« Livraison enregistrée »).

**Remise des fonds** (`compta@`)
- Livraisons → **Remises des fonds** → bloc « Fonds à remettre » : Rachid Amrani, 4 542,53 → **Créer la remise**.
- Ligne Clinique Atlas : **Attendu** 4 542,53 ; **Remis** 4 542,53 → **Écart** 0,00 ; **Caisse** : « Aucune (trésorerie) ».
- **Valider la remise** → confirmer avec **Valider la remise** → « Remise validée ».
- Colonne **Encaissement** → lien vers le paiement : **Montant** 4 531,20, **Droit de timbre** 11,33 (payé par le client), imputation FA-3 4 531,20.
- Lien FA-3 : statut Payée, **Reste dû** 0,00.

## 10 · Paiements (`compta@`)

- Caisse et paiements → **Paiements** → **Nouvel encaissement**.
- Chèque : **Client** Benali ; **Mode** Chèque ; **Montant** 3 000 ; **N° de chèque** ; bloc « Factures ouvertes » : FA-1 (reste 3 119,00) **Imputé** 3 000 → **Enregistrer**. Le détail du paiement s'ouvre → **Fermer**.
- Espèces : **Nouvel encaissement** → Client Benali ; **Mode** Espèces ; **Montant** 1 215,40 → message « Droit de timbre : 3,04 à ajouter — total à recevoir 1 218,44 » ; imputation automatique FA-1 119,00 + FA-2 1 096,40 ; **Avance** 0,00 → **Enregistrer**.
- Tiers → **Clients** → Cabinet Dr Benali → **Relevé** → « Solde final au … » 0,00 MAD.

## 11 · Caisse (`caisse@`)

- Caisse et paiements → **Vente comptoir** → « Caisse fermée » → **Ouvrir la caisse** → **Fond de caisse** 500 → **Ouvrir la caisse**.
- Champ « **Scannez un article…** » : thermomètre (GS1 avec série TH-0004), puis gants ; quantité gants 5 (prix de base 60, client « Client comptoir (anonyme) »).
- Récapitulatif : **Total HT** 750,00 · **TVA** 150,00 · **Total à payer** 900,00 MAD.
- Paiement : mode **Carte bancaire**, 500 → **+ Payer le reste avec un autre mode** → mode **Espèces**, **Montant reçu** 500 → **Droit de timbre** 1,00, **Total à payer** 901,00, **Monnaie à rendre** 99,00.
- **Encaisser** (F9) → « Vente enregistrée » (Total TTC 900,00, droit de timbre 1,00, monnaie 99,00) → **Nouvelle vente**.
- **Session** → **Fond de caisse** 500,00, **Espèces attendues** 901,00, « Carte bancaire: 500,00 ».
- **Clôturer la caisse** → **Espèces comptées** 900 → **Écart** −1,00 → **Clôturer la caisse** (« Caisse clôturée »).

## 12 · Analyse (`admin@`, puis `compta@`)

- Vue d'ensemble → **Tableau de bord** :
  - **CA du mois** 8 340,00 MAD ;
  - **Marge brute du mois** 2 210,00 MAD, « Taux de marge : 26,5 % », « Coût des ventes : 6 130,00 MAD » ;
  - **Valeur du stock (CUMP)** 2 698,00 MAD ;
  - « Les 10 produits les plus vendus du mois », colonne **CA HT** : gants 3 900,00 · articaïne 2 780,00 · thermomètre 1 770,00 (avant avoir ; le net gants 3 790,00 n'est affiché nulle part).
- Stock → **Niveaux de stock** : **Valeur du stock (CUMP)** 2 698,00 ; gants 24 (CUMP 42,00, valeur 1 008,00), articaïne 8 (180,00 ; 1 440,00), thermomètre 1 (250,00 ; 250,00) ; clic sur gants : lot GNT-2712 = 24.
- `compta@` : Comptabilité → **Journaux comptables** : **Écart débit − crédit** 0,00 ; onglet **Ventes** : Débit = Crédit = 9 910,60 ; onglet **Achats** : 10 499,00.
- Comptabilité → **TVA** : onglet **TVA collectée** : **Total HT** 8 340,00, **TVA collectée** 1 306,60 ; onglet **TVA déductible** : **Total HT** 8 950,00, **TVA déductible** 1 335,00.
- Comptabilité → **Droit de timbre** (mois en cours) : **Encaissements** 3, **Total du droit de timbre** 15,37 (Benali 3,04 ; Atlas 11,33 ; comptoir 1,00).
- Tiers → Clients → Cabinet Dr Benali → **Relevé** : 0,00 ; Clinique Atlas → **Relevé** : 0,00.
- Tiers → **Fournisseurs** → DentaPro SARL → **Relevé** : 10 285,00 MAD.
- Vérifié par l'API seulement (aucun écran ne le liste) : seul le lot GNT-2712 reste en stock pour les gants ; seul le n° de série TH-0005 reste en stock.
