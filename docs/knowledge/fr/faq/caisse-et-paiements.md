---
module: tresorerie-paiements
titre: FAQ Caisse et paiements — questions complexes avec exemples chiffrés
rôles: [caissier, comptable, commercial, administrateur]
mots-clés: [écart de caisse, manque, excédent, espèces attendues, imputation, deux factures, avance, non imputé, solde client, chèque impayé, annulation, client comptoir, voir les tiers, session déjà ouverte, deux caisses, paiement mixte, monnaie]
langue: fr
mis_à_jour: 2026-12-02
---

# FAQ Caisse et paiements

Les montants sont fictifs. Le fonctionnement détaillé est dans [../modules/tresorerie-paiements.md](../modules/tresorerie-paiements.md) et [../modules/caisse-comptoir.md](../modules/caisse-comptoir.md).

## 1. Ma caisse affiche un écart à la clôture : d'où vient-il ?

**Situation.** Session CS-2026-00015 sur `CAISSE-1`, ouverte par le caissier avec un fond de 300,00 DH.

| Mouvement de la journée | Montant |
|---|---|
| Fond de caisse | 300,00 DH |
| Ventes comptoir en espèces | + 1 845,60 DH |
| Encaissement espèces de Pharmacie Al Amal (saisi dans Paiements) | + 750,00 DH |
| Apport « monnaie » | + 100,00 DH |
| Dépense « livraison coursier » | − 60,00 DH |
| Retrait « dépôt banque » | − 2 000,00 DH |
| **Espèces attendues** | **935,60 DH** |

Les ventes par carte (2 400,00 DH) ne sont pas dans le tiroir et n'entrent pas dans le calcul.

Le caissier compte **925,60 DH** et saisit ce montant dans **Espèces comptées**.
**Écart** = 925,60 − 935,60 = **− 10,00 DH** (manque, en rouge).

**Pistes à vérifier avant de clôturer :**
1. Une dépense payée en espèces mais pas saisie (**Mouvement › Dépense**).
2. Une monnaie rendue en trop.
3. Un encaissement en espèces saisi par un collègue dans **Paiements** : il n'est rattaché qu'à la session ouverte **par la personne qui le saisit**. S'il a été saisi par quelqu'un qui n'avait pas de session ouverte, il n'est dans aucun tiroir.
4. Un écart positif (excédent, en orange) vient souvent d'une vente encaissée en espèces mais enregistrée en carte, ou d'un apport non saisi.

Une fois la session **Clôturée**, l'écart est définitif. Notez l'explication dans le champ **Notes** de la clôture.

## 2. Un client paie deux factures avec un seul chèque

**Situation.** Cabinet Dr Benali a deux factures ouvertes :
- FA-2026-00021, échéance 10/11/2026, reste dû **1 920,00 DH** ;
- FA-2026-00027, échéance 10/12/2026, reste dû **3 180,00 DH**.

Il remet un chèque n° 0045871 de **4 000,00 DH**.

1. **Caisse & paiements › Paiements › Encaissement**, client Cabinet Dr Benali, mode **Chèque**, montant 4 000,00, **N° de chèque** 0045871.
2. Imputation automatique (plus ancienne d'abord) :
   - FA-2026-00021 : 1 920,00 → **Payée** ;
   - FA-2026-00027 : 4 000,00 − 1 920,00 = 2 080,00 → reste 3 180,00 − 2 080,00 = **1 100,00 DH**, **Partiellement payée**.
3. **Avance** : 0,00. Cliquez **Enregistrer**.

Si le client précise qu'il paie d'abord la facture la plus récente, saisissez 3 180,00 sur FA-2026-00027 et 820,00 sur FA-2026-00021 (qui garde alors 1 100,00 DH de reste dû).

## 3. Un client verse une avance, puis la facture arrive plus tard

**Situation.** Clinique Atlas vire **2 000,00 DH** d'acompte (référence VIR-88412) avant toute facture.

1. **Encaissement**, mode **Virement**, Référence VIR-88412, montant 2 000,00. Aucune facture ouverte : **Avance** = 2 000,00 DH.
2. Le paiement apparaît avec **Non imputé** = 2 000,00 DH ; le solde de Clinique Atlas devient **− 2 000,00 DH** (en sa faveur).
3. Une semaine plus tard, la facture FA-2026-00031 de **2 640,00 DH TTC** est émise.
   - La facture reste **Émise** avec 2 640,00 DH de reste dû : l'avance ne s'impute pas toute seule sur une facture créée après.
   - Le solde client est juste : 2 640,00 − 2 000,00 = **640,00 DH**.
4. **Pour rattacher l'avance à la facture** (aucun écran de réimputation pour l'instant) :
   - ouvrez le paiement de 2 000,00, **Annuler le paiement**, motif « Réimputation sur FA-2026-00031 », **Confirmer l'annulation** ;
   - saisissez un nouvel **Encaissement** identique (Virement, VIR-88412, 2 000,00, date du virement) : il s'impute sur FA-2026-00031.
   - Résultat : FA-2026-00031 **Partiellement payée**, reste dû **640,00 DH** ; avance 0,00.
5. Quand le client paie les 640,00 DH, la facture passe en **Payée**.

## 4. Un chèque revient impayé

**Situation.** Pharmacie Al Amal a réglé la facture FA-2026-00018 (**4 200,00 DH**) par chèque : paiement ENC-2026-00042, facture **Payée**. Dix jours plus tard, la banque rejette le chèque.

1. **Caisse & paiements › Paiements**, cliquez la ligne ENC-2026-00042.
2. **Annuler le paiement**, motif « Chèque impayé — provision insuffisante », **Confirmer l'annulation**.
3. Effets :
   - le paiement passe en **Annulé** (il reste visible, avec le motif dans les notes) ;
   - FA-2026-00018 retrouve **4 200,00 DH** de reste dû et redevient **Émise** ; si l'échéance est passée, elle apparaît avec le filtre « En retard uniquement » ;
   - le solde de Pharmacie Al Amal remonte de 4 200,00 DH ;
   - l'annulation est inscrite au **Journal d'audit**.
4. Quand le client régularise (ex. virement de 4 200,00 DH), enregistrez un nouvel encaissement.

Un chèque ne passe pas par le tiroir-caisse : son annulation ne change pas les espèces attendues. En revanche, un paiement en **espèces** dont la session est déjà clôturée ne peut plus être annulé (« La session de caisse est fermée : ouvrez la caisse. »).

## 5. Le caissier ne peut pas choisir le client

**Situation.** Un caissier dont le rôle n'a pas la permission **Voir les tiers** (rôle personnalisé, par exemple) :
- dans **Vente comptoir**, le champ **Client** est figé sur **Client comptoir (anonyme)** ; la vente se fait au prix de base ;
- dans **Paiements › Encaissement**, le formulaire affiche « Encaissez depuis la facture (Ventes → Factures → Encaisser) : la liste des partenaires n'est pas accessible avec vos droits. »

**Conséquence chiffrée.** Cabinet Dr Benali a une liste de prix à 259,60 DH HT au lieu de 295,00 DH HT pour un article. Vendu au client comptoir, il paie 295,00 × 1,20 = **354,00 DH TTC** au lieu de 259,60 × 1,20 = **311,52 DH TTC**.

**Solutions :**
- un administrateur ajoute **Voir les tiers** au rôle (**Paramètres › Utilisateurs & rôles › Rôles**) ; le rôle de démonstration Cashier l'a déjà ;
- pour encaisser une facture existante, passer par **Ventes › Factures**, bouton **Encaisser** (le client est prérempli, avec le droit **Voir les ventes**).

## 6. Impossible d'ouvrir une deuxième session sur la même caisse

**Situation.** À 8 h 30, Samira ouvre `CAISSE-1` avec 500,00 DH. À 9 h, Youssef, sur un autre poste, tente lui aussi d'ouvrir `CAISSE-1`.

Message : « Une session est déjà ouverte sur cette caisse. »

**Pourquoi.** Un tiroir physique = une session ouverte à la fois. Sinon les espèces attendues seraient comptées deux fois et l'écart deviendrait faux.

**Solutions :**
- Youssef travaille dans la session existante : **Sessions de caisse**, carte `CAISSE-1` (marquée **Ouverte**), **Voir la session**, ou directement **Vente comptoir** ;
- deux comptoirs avec deux tiroirs : un administrateur crée une deuxième caisse (**Nouvelle caisse**, ex. `CAISSE-2`), chacun ouvre la sienne avec son propre fond ;
- relève d'équipe : Samira clôture (comptage), puis Youssef ouvre une nouvelle session avec le fond qu'il compte.

Note : un encaissement en espèces saisi dans **Paiements** ne va que dans une session ouverte par la personne qui le saisit. Si Youssef encaisse dans la session de Samira sans l'avoir ouverte, utilisez l'écran **Vente comptoir** ou demandez à Samira de saisir l'encaissement.

## 7. Paiement mixte au comptoir : combien entre dans le tiroir ?

**Situation.** Vente comptoir de **1 450,00 DH TTC**. Le client paie **1 000,00 DH** par carte et donne **500,00 DH** en espèces.

- Carte : 1 000,00 DH (imputée en premier).
- Espèces dues : 1 450,00 − 1 000,00 = **450,00 DH** → c'est ce qui entre dans les espèces attendues.
- **Monnaie à rendre** : 500,00 − 450,00 = **50,00 DH**.

Si le caissier saisit par erreur 1 500,00 DH en carte, le message « Carte, chèque ou virement ne peuvent pas dépasser le total. » bloque l'encaissement.
