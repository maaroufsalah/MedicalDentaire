---
module: tresorerie-paiements
titre: FAQ Caisse et paiements — questions complexes avec exemples chiffrés
rôles: [caissier, comptable, commercial, administrateur]
mots-clés: [écart de caisse, manque, excédent, espèces attendues, imputation, deux factures, avance, non imputé, solde client, chèque impayé, annulation, client comptoir, voir les tiers, session déjà ouverte, deux caisses, paiement mixte, monnaie, rembourser, remboursement, avoir, crédit disponible, crédit client, imputer un avoir, annulation de remboursement, relevé client]
langue: fr
mis_à_jour: 2026-12-03
---

# FAQ Caisse et paiements

Les montants sont fictifs. Le fonctionnement détaillé est dans [../modules/tresorerie-paiements.md](../modules/tresorerie-paiements.md) et [../modules/caisse-comptoir.md](../modules/caisse-comptoir.md).

## 1. Ma caisse affiche un écart à la clôture : d'où vient-il ?

**Situation.** Session CS-2026-00015 sur `CAISSE-1`, ouverte par le caissier avec un fond de 300,00 MAD.

| Mouvement de la journée | Montant |
|---|---|
| Fond de caisse | 300,00 MAD |
| Ventes comptoir en espèces | + 1 845,60 MAD |
| Encaissement espèces de Pharmacie Al Amal (saisi dans Paiements) | + 750,00 MAD |
| Apport « monnaie » | + 100,00 MAD |
| Dépense « livraison coursier » | − 60,00 MAD |
| Retrait « dépôt banque » | − 2 000,00 MAD |
| **Espèces attendues** | **935,60 MAD** |

Les ventes par carte (2 400,00 MAD) ne sont pas dans le tiroir et n'entrent pas dans le calcul ; elles apparaissent dans **Ventes et encaissements par mode** de la session.

Le caissier compte **925,60 MAD** et saisit ce montant dans **Espèces comptées**.
**Écart** = 925,60 − 935,60 = **− 10,00 MAD** (manque, en rouge).

**Pistes à vérifier avant de clôturer :**
1. Une dépense payée en espèces mais pas saisie (**Mouvement › Dépense**).
2. Une monnaie rendue en trop.
3. Un encaissement en espèces saisi par un collègue dans **Paiements** : il n'est rattaché qu'à la session ouverte **par la personne qui le saisit**. S'il a été saisi par quelqu'un qui n'avait pas de session ouverte, il n'est dans aucun tiroir.
4. Un écart positif (excédent, en orange) vient souvent d'une vente encaissée en espèces mais enregistrée en carte, ou d'un apport non saisi.

Une fois la session **Clôturée**, l'écart est définitif. Notez l'explication dans le champ **Notes** de la clôture.

## 2. Un client paie deux factures avec un seul chèque

**Situation.** Cabinet Dr Benali a deux factures ouvertes :
- FA-2026-00021, échéance 10/11/2026, reste dû **1 920,00 MAD** ;
- FA-2026-00027, échéance 10/12/2026, reste dû **3 180,00 MAD**.

Il remet un chèque n° 0045871 de **4 000,00 MAD**.

1. **Caisse et paiements › Paiements › Encaissement**, client Cabinet Dr Benali, mode **Chèque**, montant 4 000,00, **N° de chèque** 0045871.
2. Imputation automatique (plus ancienne d'abord) :
   - FA-2026-00021 : 1 920,00 → **Payée** ;
   - FA-2026-00027 : 4 000,00 − 1 920,00 = 2 080,00 → reste 3 180,00 − 2 080,00 = **1 100,00 MAD**, **Partiellement payée**.
3. **Avance** : 0,00. Cliquez **Enregistrer**.

Si le client précise qu'il paie d'abord la facture la plus récente, saisissez 3 180,00 sur FA-2026-00027 et 820,00 sur FA-2026-00021 (qui garde alors 1 100,00 MAD de reste dû).

## 3. Un client verse une avance, puis la facture arrive plus tard

**Situation.** Clinique Atlas vire **2 000,00 MAD** d'acompte (référence VIR-88412) avant toute facture.

1. **Nouvel encaissement**, mode **Virement**, Référence VIR-88412, montant 2 000,00. Aucune facture ouverte : **Avance** = 2 000,00 MAD.
2. Le paiement apparaît avec **Non imputé** = 2 000,00 MAD ; le solde de Clinique Atlas devient **− 2 000,00 MAD** (en sa faveur).
3. Une semaine plus tard, la facture FA-2026-00031 de **2 640,00 MAD TTC** est émise.
   - La facture reste **Émise** avec 2 640,00 MAD de reste dû : l'avance ne s'impute pas toute seule sur une facture créée après.
   - Le solde client est juste : 2 640,00 − 2 000,00 = **640,00 MAD**.
4. **Pour rattacher l'avance à la facture** : ouvrez le paiement de 2 000,00 → **Imputer**. FA-2026-00031 est proposée avec 2 000,00 ; cliquez **Imputer**.
   - Résultat : FA-2026-00031 **Partiellement payée**, reste dû **640,00 MAD** ; avance 0,00. Le paiement garde son numéro et sa date.
5. Quand le client paie les 640,00 MAD, la facture passe en **Payée**.

## 4. Un chèque revient impayé

**Situation.** Pharmacie Al Amal a réglé la facture FA-2026-00018 (**4 200,00 MAD**) par chèque : paiement ENC-2026-00042, facture **Payée**. Dix jours plus tard, la banque rejette le chèque.

1. **Caisse et paiements › Paiements**, cliquez la ligne ENC-2026-00042.
2. **Annuler le paiement**, motif « Chèque impayé — provision insuffisante », **Confirmer l'annulation**.
3. Effets :
   - le paiement passe en **Annulé** (il reste visible, avec le motif dans les notes) ;
   - FA-2026-00018 retrouve **4 200,00 MAD** de reste dû et redevient **Émise** ; si l'échéance est passée, elle apparaît avec le filtre « En retard uniquement » ;
   - le solde de Pharmacie Al Amal remonte de 4 200,00 MAD ;
   - l'annulation est inscrite au **Journal d'activité**.
4. Quand le client régularise (ex. virement de 4 200,00 MAD), enregistrez un nouvel encaissement.

Un chèque ne passe pas par le tiroir-caisse : son annulation ne change pas les espèces attendues. En revanche, un paiement en **espèces** dont la session est déjà clôturée ne peut plus être annulé (« Ce paiement en espèces appartient à une session de caisse clôturée… ») : enregistrez un **Retrait** avec motif dans la session en cours.

## 5. Le caissier ne peut pas choisir le client

**Situation.** Un caissier dont le rôle n'a pas la permission **Voir les tiers** (rôle personnalisé, par exemple) :
- dans **Vente comptoir**, le champ **Client** est figé sur **Client comptoir (anonyme)** ; la vente se fait au prix de base ;
- dans **Paiements › Encaissement**, le formulaire affiche « Encaissez depuis la facture (Ventes → Factures → Encaisser) : la liste des partenaires n'est pas accessible avec vos droits. »

**Conséquence chiffrée.** Cabinet Dr Benali a une liste de prix à 259,60 MAD HT au lieu de 295,00 MAD HT pour un article. Vendu au client comptoir, il paie 295,00 × 1,20 = **354,00 MAD TTC** au lieu de 259,60 × 1,20 = **311,52 MAD TTC**.

**Solutions :**
- un administrateur ajoute **Voir les tiers** au rôle (**Paramètres › Utilisateurs et rôles › Rôles**) ; le rôle de démonstration Cashier l'a déjà ;
- pour encaisser une facture existante, passer par **Ventes › Factures**, bouton **Encaisser** (le client est prérempli, avec le droit **Voir les ventes**).

## 6. Impossible d'ouvrir une deuxième session sur la même caisse

**Situation.** À 8 h 30, Samira ouvre `CAISSE-1` avec 500,00 MAD. À 9 h, Youssef, sur un autre poste, tente lui aussi d'ouvrir `CAISSE-1`.

Message : « Une session est déjà ouverte sur cette caisse. »

**Pourquoi.** Un tiroir physique = une session ouverte à la fois. Sinon les espèces attendues seraient comptées deux fois et l'écart deviendrait faux.

**Solutions :**
- Youssef travaille dans la session existante : **Sessions de caisse**, carte `CAISSE-1` (marquée **Ouverte**), **Voir la session**, ou directement **Vente comptoir** ;
- deux comptoirs avec deux tiroirs : un administrateur crée une deuxième caisse (**Nouvelle caisse**, ex. `CAISSE-2`), chacun ouvre la sienne avec son propre fond ;
- relève d'équipe : Samira clôture (comptage), puis Youssef ouvre une nouvelle session avec le fond qu'il compte.

Note : un encaissement en espèces saisi dans **Paiements** ne va que dans une session ouverte par la personne qui le saisit. Si Youssef encaisse dans la session de Samira sans l'avoir ouverte, utilisez l'écran **Vente comptoir** ou demandez à Samira de saisir l'encaissement.

## 7. Paiement mixte au comptoir : combien entre dans le tiroir ?

**Situation.** Vente comptoir de **1 450,00 MAD TTC**. Le client paie **1 000,00 MAD** par carte et donne **500,00 MAD** en espèces.

- Carte : 1 000,00 MAD (imputée en premier).
- Espèces dues : 1 450,00 − 1 000,00 = **450,00 MAD** → c'est ce qui entre dans les espèces attendues.
- **Monnaie à rendre** : 500,00 − 450,00 = **50,00 MAD**.

Si le caissier saisit par erreur 1 500,00 MAD en carte, le message « Carte, chèque ou virement ne peuvent pas dépasser le total. » bloque l'encaissement.

## 8. Comment rembourser un avoir à un client ?

**Situation.** Clinique Atlas a une facture de **1 200,00 MAD TTC**, payée en totalité. Elle renvoie de la marchandise : un avoir de **300,00 MAD TTC** est émis.

1. **À l'émission de l'avoir** : la facture est déjà payée, rien ne peut lui être imputé. Sur l'avoir : **Imputé sur factures** 0,00, **Remboursé** 0,00, **Crédit disponible** **300,00 MAD**. Le solde de la clinique baisse de 300,00 MAD.
2. **Facture suivante de 1 000,00 MAD** : ouvrez l'avoir (**Ventes** → **Avoirs**) → **Imputer**, montant **200,00**.
   - Reste dû de la nouvelle facture : 1 000,00 − 200,00 = **800,00 MAD**.
   - Crédit disponible de l'avoir : 300,00 − 200,00 = **100,00 MAD**. La section **Utilisation de l'avoir** affiche « Imputé sur facture » 200,00.
3. **La clinique demande le reste en argent** : sur l'avoir → **Rembourser** (ou **Tiers** → **Clients** → Clinique Atlas → **Rembourser**). Dans « Rembourser le client » : **Montant** 100,00, **Mode** **Espèces**, **Date**, **Notes**, puis **Rembourser**.
   - Il faut avoir sa session de caisse ouverte : « Le remboursement en espèces sort de votre session de caisse ouverte. » Les espèces attendues baissent de **100,00 MAD** (mouvement **Remboursement**).
   - Crédit disponible : **0,00**. L'avoir affiche **Remboursé** 100,00.
   - Le relevé de la clinique affiche « Remboursement 100,00 » au débit ; le paiement sortant apparaît dans **Caisse et paiements** → **Paiements**.

**Par chèque ou virement ?** Choisissez **Chèque** (saisissez le **N° de chèque**) ou **Virement** (saisissez la **Référence**) : la caisse n'est pas touchée.

**Erreur de remboursement ?** Ouvrez le paiement de remboursement → **Annuler le paiement** avec un motif : le crédit revient sur l'avoir et le relevé affiche « Annulation de remboursement ». Si le remboursement était en espèces, la session doit encore être ouverte.

**Messages possibles.**
- « Ouvrez votre session de caisse pour rembourser en espèces. » : ouvrez la caisse ou changez de mode.
- « Le montant dépasse le crédit disponible (100,00 MAD). » : réduisez le montant.
- « Mode de remboursement : espèces, chèque ou virement. » : la carte n'est pas acceptée pour un remboursement.
- « L'avoir n'est pas émis. » : l'avoir est encore en brouillon ; faites-le émettre par le comptable ou l'administrateur.

**Qui peut rembourser ?** Les utilisateurs ayant le droit « Décaisser » (Comptable et Administrateur dans la démonstration).
