> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 09 · Livraisons

Durée estimée : 25 min

## 1. À quoi ça sert

On livre le client avec notre propre livreur. Le livreur encaisse en espèces à la livraison, prouve qu'il a livré
(nom et signature), puis rend l'argent à l'entreprise. Le logiciel vérifie que l'argent rendu correspond à l'argent
attendu, et paie la facture du client.

**Vocabulaire**

- **Expédition** : le transport d'un ou plusieurs bons de livraison vers un client. Statuts : À préparer → Prête → En cours → Livrée.
- **Ma tournée** : l'écran du livreur, sur téléphone, avec ses livraisons du jour.
- **Paiement à la livraison** (contre-remboursement) : le livreur encaisse au moment de livrer.
- **Droit de timbre** : il s'applique aussi aux espèces encaissées par le livreur, comme à la caisse.
  Exemple : 4 531,20 × 0,25 % = 11,33 → le client paie **4 542,53**.
- **Preuve de livraison** : nom de la personne qui reçoit et signature.
- **Remise des fonds** : le livreur rend l'argent encaissé. **Écart de remise** = remis − attendu (0,00 si tout est rendu).
- **FEFO sur plusieurs lots** : 50 boîtes à livrer → 9 du lot qui périme le premier (GNT-2702), 30 du suivant
  (GNT-2709), 11 du dernier (GNT-2712).

## 2. Avec quel compte

| Étapes | Compte |
|---|---|
| Commande, BL, facture FA-3, expédition | `ventes@md-guide.test` (Commercial) |
| Tournée et preuve de livraison | `livreur@md-guide.test` (Livreur, Rachid Amrani) |
| Remise des fonds | `compta@md-guide.test` (Comptable) |

Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.

## 3. Étapes à refaire

### 3.1 Commande CC-2, BL et facture FA-3 — `ventes@`

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | **Ventes › Commandes client** | **Nouvelle commande** → Client Clinique Atlas ; gants **Qté** 50 ; articaïne **Qté** 4 ; thermomètre **Qté** 1 | **P.U. HT** gants **50** (palier dès 50, liste Cliniques) ; articaïne 240 ; thermomètre 420 ; 3 880,00 / 651,20 / **4 531,20** | |
| 2 | idem | **Enregistrer** → **Confirmer** | Statut **Confirmée** | |
| 3 | Commande | **Préparer la livraison** | Lots proposés en FEFO : gants **GNT-2702 : 9**, **GNT-2709 : 30**, **GNT-2712 : 11** (peut être réparti entre A-01 et A-02) ; articaïne ART-2706 : 4 | |
| 4 | BL | Scanner chaque unité : 9 × gants GNT-2702, 30 × gants GNT-2709, 11 × gants GNT-2712, 4 × articaïne ART-2706, 1 × TH-0002 | **Préparé** 55 / 55 | |
| 5 | idem | **Valider** | BL **Validé** | |
| 6 | BL | **Facturer** → **Émettre** | Facture FA-3 émise : 3 880,00 / 651,20 / **4 531,20** | |

### 3.2 Expédition — `ventes@`

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 7 | **Livraisons › Expéditions** | **Nouvelle expédition** ; bloc « Bons de livraison à expédier » : cocher le BL de Clinique Atlas | | |
| 8 | idem | Bloc « Expédition » : **Adresse** 25 boulevard Zerktouni ; **Ville** Casablanca ; **Contact** Dr Amina Kettani ; **Mode** Livreur interne ; **Livreur** Rachid Amrani | **Montant à encaisser** proposé : **4 542,53** (4 531,20 + droit de timbre 11,33) | |
| 9 | idem | **Créer l'expédition** | Statut **À préparer** | |
| 10 | idem | **Marquer prête** | Statut **Prête** | |

### 3.3 Tournée du livreur — `livreur@`

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 11 | Connexion `livreur@` → **Livraisons › Ma tournée** | Carte Clinique Atlas (**À encaisser** 4 542,53) → **Démarrer** | Livraison en cours | |
| 12 | idem | **Livrée** → fenêtre « Confirmer la livraison · Clinique Atlas » : **Nom du réceptionnaire** (ex. Dr Amina Kettani) ; **Signature** dans le cadre ; **Montant encaissé** 4 542,53 ; **Mode** Espèces | Fenêtre remplie | |
| 13 | idem | **Valider la livraison** | Message « Livraison enregistrée » ; la carte passe à **Livrée** | |

### 3.4 Remise des fonds — `compta@`

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 14 | Connexion `compta@` → **Livraisons › Remises des fonds** | Bloc « Fonds à remettre » : Rachid Amrani, 4 542,53 → **Créer la remise** | Remise créée | |
| 15 | idem | Ligne Clinique Atlas : **Remis** 4 542,53 | **Attendu** 4 542,53 ; **Écart** **0,00** ; **Caisse** « Aucune (trésorerie) » | |
| 16 | idem | **Valider la remise** → confirmer avec **Valider la remise** | Message « Remise validée » | |
| 17 | idem | Colonne **Encaissement** → lien vers le paiement | **Montant** 4 531,20 ; **Droit de timbre** 11,33 (payé par le client) ; imputation FA-3 4 531,20 | |
| 18 | Lien FA-3 | Lire | Statut **Payée** ; **Reste dû** 0,00 | |

## 4. Résultat attendu

| Élément | Valeur |
|---|---|
| FA-3 Clinique Atlas | gants 50 × 50 = 2 500 · articaïne 4 × 240 = 960 · thermomètre 1 × 420 → HT **3 880,00**, TVA 500 + 67,20 + 84 = **651,20**, TTC **4 531,20** |
| Lots livrés (FEFO) | GNT-2702 : 9 · GNT-2709 : 30 · GNT-2712 : 11 · ART-2706 : 4 · TH-0002 |
| Espèces encaissées par le livreur | 4 531,20 + droit de timbre 11,33 = **4 542,53** |
| Remise des fonds | attendu 4 542,53 · remis 4 542,53 · **écart 0,00** |
| Encaissement | 4 531,20 imputés sur FA-3 + droit de timbre 11,33 enregistré à part |
| FA-3 | **Payée**, reste dû 0,00 ; Clinique Atlas soldée (0,00) |
| Stock après ce module | gants 29 (lot GNT-2712 seulement) ; articaïne 8 ; thermomètres 2 (TH-0004, TH-0005) |

Notez les numéros : CC-2 ______ · FA-3 ______ · expédition ______ · remise ______

## 5. Ce qu'il faut montrer à Amine

1. La préparation suit la DLC sur trois lots (9 + 30 + 11) : la marchandise la plus ancienne part en premier.
2. Le livreur a un écran simple sur téléphone : il démarre, livre, fait signer et déclare l'argent reçu.
3. L'argent du livreur est contrôlé au centime (écart 0,00), le droit de timbre est calculé tout seul, et la facture
   passe à « Payée » sans ressaisie.
