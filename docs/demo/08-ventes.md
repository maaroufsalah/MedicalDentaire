> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 08 · Ventes

Durée estimée : 30 min

## 1. À quoi ça sert

Le circuit de vente complet pour un client professionnel : **devis → commande → bon de livraison → facture**, puis un
**avoir** si besoin. Le logiciel applique tout seul la bonne liste de prix, réserve le stock, fait sortir les lots
dans le bon ordre et surveille le plafond de crédit du client.

**Vocabulaire**

- **Devis** : proposition de prix. Il ne touche pas au stock.
- **Commande client** : à sa **confirmation**, le stock est **réservé** pour ce client.
- **Réservation** : quantité mise de côté. Exemple : 99 gants, commande de 20 → réservé 20, disponible 79.
- **FEFO** : le lot qui périme le plus tôt sort en premier. Exemple : GNT-2702 (DLC 28/02/2027) part avant GNT-2709 (30/09/2027).
- **Bon de livraison (BL)** : on prépare au scan, on valide, le stock sort.
- **Facture** : brouillon, puis **émise** (elle reçoit son numéro légal et ne se modifie plus).
- **Avoir** : annule une partie d'une facture. Il peut remettre les articles en stock ou non (geste commercial).
  Exemple : 2 boîtes × 55,00 = 110,00 HT + TVA 22,00 = 132,00 TTC.
- **Encours** : ce que le client doit (factures non payées + commandes confirmées non facturées).
- **Plafond de crédit** : encours maximum. Au-delà, la commande est refusée.
  Exemple : 3 119,00 + 4 942,00 = 8 061,00 > 5 000,00 → refus.

## 2. Avec quel compte

| Étapes | Compte |
|---|---|
| Devis, commandes, BL, factures, avoir en brouillon | `ventes@md-guide.test` (Commercial) |
| Émission de l'avoir AV-1 | `compta@md-guide.test` (Comptable) |

Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.

## 3. Étapes à refaire

### 3.1 Devis DV-1 et commande CC-1 (Cabinet Dr Benali)

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | **Ventes › Devis** | **Nouveau devis** | Message « Choisissez d'abord le client : les prix viennent de sa liste de prix. » | |
| 2 | idem | **Client** : « Benali » → Cabinet Dr Benali | | |
| 3 | idem | **Ou choisir un produit…** : GNT-NIT-M ; **Qté** 20 | **P.U. HT** passe de 60 à **55** (palier dès 10) ; 1 100,00 HT | |
| 4 | idem | ART-4-50 **Qté** 5 (260) ; THERM-IR **Qté** 1 (450) | 1 300,00 et 450,00 HT | |
| 5 | idem | Lire le pied | **Total HT** 2 850,00 · **TVA** 401,00 · **Total TTC** 3 251,00 MAD | |
| 6 | idem | **Enregistrer** → **Marquer comme envoyé** → **Accepter** | Statut **Envoyé**, puis **Accepté** | |
| 7 | Devis | **Transformer en commande** → **Entrepôt** Dépôt Casablanca → **Transformer en commande** | Commande **Brouillon** | |
| 8 | Commande | **Confirmer** (« Le stock disponible est réservé, lots à péremption la plus proche en premier. ») | Statut **Confirmée** ; ligne **Encours** sous le client : 3 251,00 MAD | |
| 9 | **Stock › Niveaux de stock** | Chercher chaque SKU | **Physique / Réservé / Disponible** : gants 99 / 20 / 79 ; articaïne 19 / 5 / 14 ; thermomètre 5 / 1 / 4 | |

### 3.2 Bon de livraison BL-1, facture FA-1

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 10 | **Ventes › Commandes client** → Cabinet Dr Benali (Confirmée) | **Préparer la livraison** | Colonne **Lot** : gants **GNT-2702** (la DLC la plus proche), **À livrer** 20 ; articaïne ART-2706, 5 | |
| 11 | BL | Champ « **Scannez chaque article préparé…** » : 20 fois le code gants GNT-2702, 5 fois l'articaïne ART-2706, 1 fois TH-0001 | **Préparé** : 26 / 26 | |
| 12 | idem | **Valider** (« Le stock sort de l'entrepôt ; le bon de livraison n'est plus modifiable. ») | Statut **Validé** | |
| 13 | BL | **Facturer** → « Facture brouillon » → **Émettre** (« Le numéro légal est attribué… ») | Facture **Émise** : 2 850,00 / 401,00 / 3 251,00 ; **Échéance** = date + 30 jours ; **Reste dû** 3 251,00 MAD | |
| 14 | **Stock › Niveaux de stock** → ligne gants | Lire le détail | Lot GNT-2702 = **9** (29 − 20) ; articaïne ART-2706 = **14** | |

### 3.3 Avoir AV-1 (geste commercial)

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 15 | **Ventes › Factures** → FA-1 | **Créer un avoir** → fenêtre « Avoir sur FA-… » : ligne gants **Qté** 2 ; **Motif** « Geste commercial » ; **décocher** **Remettre les articles en stock (retour client)** → **Créer** | Avoir **Brouillon** 110,00 / 22,00 / 132,00 ; message « Brouillon : l'émission est faite par un utilisateur habilité… » | |
| 16 | Connexion `compta@` → **Ventes › Avoirs** → Benali (Brouillon) | **Émettre l'avoir** | Statut **Émise** | |
| 17 | Avoir → lien **Facture** (FA-1) | Lire | **Avoirs** 132,00 · **Reste dû** **3 119,00** ; **Encours** 3 119,00 | |

### 3.4 Plafond de crédit dépassé

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 18 | Connexion `ventes@` → **Ventes › Commandes client** | **Nouvelle commande** → Client Benali ; THERM-IR **Qté** 4 (450) ; ART-4-50 **Qté** 10 (260) → **Enregistrer** | 4 400,00 / 542,00 / **4 942,00** | |
| 19 | idem | **Confirmer** | Fenêtre « **Plafond de crédit dépassé** » : Encours 3 119,00 · Montant de l'opération 4 942,00 · Encours après opération **8 061,00** · Plafond 5 000,00 ; « Demandez à un utilisateur habilité… » (le commercial ne peut pas passer outre) | |
| 20 | idem | **Annuler** (fenêtre) → **Annuler la commande** | Statut **Annulé** ; rien n'est réservé | |

### 3.5 Commande CC-3 dans le plafond, facture FA-2

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 21 | **Ventes › Commandes client** | **Nouvelle commande** Benali : THERM-IR 1 (450) ; ART-4-50 2 (260) → **Enregistrer** → **Confirmer** | 970,00 / 126,40 / **1 096,40** ; statut **Confirmée** (pas de blocage) | |
| 22 | Commande | **Préparer la livraison** → scanner TH-0003 et 2 fois l'articaïne ART-2706 | **Préparé** 3 / 3 | |
| 23 | BL | **Valider** → **Facturer** → **Émettre** | Facture FA-2 émise, 1 096,40 ; **Encours** Benali **4 215,40** MAD (≤ 5 000) | |

## 4. Résultat attendu

| Document | Détail | HT | TVA | TTC |
|---|---|---|---|---|
| DV-1 → CC-1 → BL-1 → **FA-1** | gants 20 × 55 = 1 100 · articaïne 5 × 260 = 1 300 · thermomètre 1 × 450 | 2 850,00 | 220 + 91 + 90 = **401,00** | **3 251,00** |
| **AV-1** (sans retour en stock) | gants 2 × 55 | −110,00 | −22,00 | **−132,00** |
| Commande refusée (annulée) | thermomètres 4 × 450 + articaïne 10 × 260 | 4 400,00 | 542,00 | 4 942,00 |
| CC-3 → **FA-2** | thermomètre 1 × 450 + articaïne 2 × 260 | 970,00 | 90 + 36,40 = **126,40** | **1 096,40** |

**Encours Cabinet Dr Benali** : 3 251,00 → 3 119,00 (après AV-1) → **4 215,40** (après FA-2), sous le plafond de 5 000,00.

**Stock après ce module** : gants 79 (GNT-2702 : 9) ; articaïne 12 ; thermomètres 3 (TH-0002, TH-0004, TH-0005).
Sorties : TH-0001 (BL-1), TH-0003 (CC-3).

Notez les numéros : DV-1 ______ · CC-1 ______ · FA-1 ______ · AV-1 ______ · FA-2 ______

## 5. Ce qu'il faut montrer à Amine

1. Le bon prix arrive tout seul (palier 55,00 dès 10 boîtes) et la TVA par produit (20 % / 7 %) est juste.
2. Le stock est réservé à la commande et sort en FEFO : le lot qui périme le plus tôt part en premier, au scan.
3. Le plafond de crédit bloque vraiment : le commercial ne peut pas confirmer une commande qui ferait passer l'encours
   de Dr Benali à 8 061,00 pour un plafond de 5 000,00.
