> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 10 · Paiements

Durée estimée : 10 min

## 1. À quoi ça sert

On enregistre l'argent reçu des clients et on le rattache à leurs factures. Un client peut payer en plusieurs fois
et avec plusieurs moyens (chèque, espèces…). Le relevé du client montre ce qu'il doit encore.

**Vocabulaire**

- **Encaissement** : argent reçu d'un client.
- **Imputer / imputation** : rattacher un paiement à une facture précise. Par défaut, le logiciel paie d'abord les
  factures les plus anciennes. Exemple : 1 215,40 → 119,00 sur FA-1 (qui reste due) puis 1 096,40 sur FA-2.
- **Reste dû** : ce qui reste à payer sur une facture.
- **Avance** : argent reçu en trop, gardé au crédit du client (ici 0,00).
- **Droit de timbre** : 0,25 % sur les **espèces** seulement. Exemple : 1 215,40 × 0,25 % = 3,04 → le client remet 1 218,44.
  Pas de droit de timbre sur le chèque.
- **Relevé** : la liste des factures, avoirs et paiements d'un client, avec le solde.

## 2. Avec quel compte

`compta@md-guide.test` (Comptable). Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.

## 3. Étapes à refaire

Avant ce module, Cabinet Dr Benali doit : FA-1 **3 119,00** (après l'avoir) + FA-2 **1 096,40** = **4 215,40**.

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | **Caisse et paiements › Paiements** | **Nouvel encaissement** → **Client** Cabinet Dr Benali ; **Mode** Chèque ; **Montant** 3 000 ; **N° de chèque** (au choix) | Bloc « Factures ouvertes » : FA-1 reste 3 119,00, FA-2 reste 1 096,40 | |
| 2 | idem | FA-1 : **Imputé** 3 000 → **Enregistrer** | Le détail du paiement s'ouvre (pas de droit de timbre sur un chèque) | |
| 3 | idem | **Fermer** | | |
| 4 | idem | Aussitôt (sans recharger la page) : **Nouvel encaissement** → Client Benali ; **Mode** Espèces ; **Montant** 1 215,40 | Message « Droit de timbre : 3,04 à ajouter — total à recevoir 1 218,44 » ; « Factures ouvertes » à jour : FA-1 reste **119,00**, FA-2 reste 1 096,40 | |
| 5 | idem | Laisser l'imputation automatique | FA-1 **119,00** + FA-2 **1 096,40** ; **Avance** 0,00 | |
| 6 | idem | **Enregistrer** | Encaissement enregistré : 1 215,40 imputés + droit de timbre 3,04 | |
| 7 | **Tiers › Clients** → Cabinet Dr Benali | **Relevé** | « Solde final au … » **0,00** MAD | |

À l'étape 4, si FA-1 affiche encore 3 119,00, notez **KO** : la liste des factures ouvertes doit être à jour tout de
suite après le chèque, sinon les espèces seraient mal imputées.

## 4. Résultat attendu

| Paiement | Montant | Droit de timbre | Le client remet | Imputation |
|---|---|---|---|---|
| Chèque | 3 000,00 | 0,00 | 3 000,00 | FA-1 : 3 000,00 |
| Espèces | 1 215,40 | **3,04** | **1 218,44** | FA-1 : 119,00 · FA-2 : 1 096,40 |
| **Total imputé** | **4 215,40** | | | FA-1 (3 119,00) et FA-2 (1 096,40) soldées |

Relevé Cabinet Dr Benali : solde **0,00**. FA-1 et FA-2 : **Payée**.

## 5. Ce qu'il faut montrer à Amine

1. Un même client paie en chèque et en espèces ; chaque somme est rattachée à la bonne facture.
2. Le droit de timbre est calculé seulement sur les espèces, et le montant exact à demander au client s'affiche.
3. Le relevé du client tombe à 0,00 : on voit d'un coup d'œil qu'il est à jour.
