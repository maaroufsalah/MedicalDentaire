---
module: ventes
titre: FAQ Ventes — questions complexes avec exemples chiffrés
rôles: [commercial, magasinier, comptable, administrateur]
mots-clés: [livraison partielle, reliquat, facturation partielle, avoir, paiement partiel, crédit disponible, crédit client, encours, plafond de crédit, dépassement de plafond, dérogation, forcer avec dérogation, aucun plafond, palier de quantité, prix manuel, liste de prix, prix de base, annulation de commande, réservation, FEFO, échéance, facture en retard, conditions de paiement, TVA, relance, niveau de relance, niveau suggéré, relance groupée, e-mail]
langue: fr
mis_à_jour: 2026-12-03
---

# FAQ Ventes

Les montants sont fictifs. Le fonctionnement détaillé est dans [../modules/ventes.md](../modules/ventes.md).

## 1. Je n'ai pu livrer qu'une partie de la commande : comment facturer ?

**Situation.** Commande CMD-2026-00031 du Cabinet Dr Benali, confirmée :

- 40 boîtes de gants nitrile M à 37,50 MAD HT, TVA 20 % ;
- 6 boîtes d'anesthésique à 85,00 MAD HT, TVA 7 %.

Total de la commande : HT 1 500,00 + 510,00 = **2 010,00 MAD** ; TVA 300,00 + 35,70 = **335,70 MAD** ; TTC **2 345,70 MAD**.

Il n'y avait que 25 boîtes de gants libres à la confirmation : 25 gants et 6 anesthésiques ont été réservés.

1. **Première livraison.** Sur la commande, **Préparer la livraison** : le bon BL-2026-00020 propose 25 gants et 6 anesthésiques. Scannez, puis **Valider**. La commande passe en **Partiellement livrée**.
2. **Première facture.** Sur le bon (ou la commande), **Facturer**. Le brouillon contient :
   - gants : 25 × 37,50 = 937,50 MAD HT, TVA 187,50 MAD ;
   - anesthésique : 6 × 85,00 = 510,00 MAD HT, TVA 35,70 MAD ;
   - **Total HT 1 447,50 MAD ; TVA 223,20 MAD ; TTC 1 670,70 MAD**.
   **Émettre** → la facture reçoit son numéro FA-2026-00041.
3. **Reliquat.** Quand les gants arrivent, rouvrez la commande → **Préparer la livraison** : le nouveau bon ne propose que les **15** boîtes restantes. Validez : la commande passe en **Livrée**.
4. **Deuxième facture.** Sur la commande, **Facturer** : le brouillon ne reprend que ce qui n'est pas encore facturé, soit 15 × 37,50 = **562,50 MAD HT**, TVA **112,50 MAD**, TTC **675,00 MAD**. Émettez-la : la commande passe en **Facturée**.

Contrôle : 1 670,70 + 675,00 = **2 345,70 MAD**, le total de la commande.

Si les 15 boîtes restantes ne seront jamais livrées (client qui renonce, produit arrêté) : sur la commande, **Solder la commande**. Les réservations du reliquat sont libérées, un éventuel bon brouillon est annulé et la commande passe en **Clôturée** ; la facture FA-2026-00041 n'est pas touchée.

> Attention : les 15 boîtes manquantes n'étaient pas réservées. À leur arrivée, elles ne sont pas mises de côté automatiquement : préparez la livraison rapidement pour qu'une autre commande ne les prenne pas.

## 2. Le client a payé une partie de la facture puis renvoie des articles : que devient le reste dû ?

**Situation.** Facture FA-2026-00041 (question 1) : **1 670,70 MAD TTC**. Le Cabinet Dr Benali a payé **1 000,00 MAD** par chèque → statut **Partiellement payée**, **Reste dû 670,70 MAD**.

Il renvoie 4 boîtes d'anesthésique intactes.

1. Sur la facture, **Créer un avoir**. Ligne anesthésique : **Créditable** = 6, saisissez **4**.
2. **Motif** : « Retour client — surplus de commande ». Cochez **Remettre les articles en stock (retour client)**. **Créer**.
3. Avoir : 4 × 85,00 = **340,00 MAD HT** ; TVA 7 % = **23,80 MAD** ; **363,80 MAD TTC**.
4. **Émettre l'avoir** (comptable ou administrateur : un commercial ne peut que préparer l'avoir en brouillon).

**Résultat sur la facture :** Payé 1 000,00 MAD ; Avoirs 363,80 MAD ; **Reste dû = 1 670,70 − 1 000,00 − 363,80 = 306,90 MAD**. Le statut reste **Partiellement payée**. Les 4 boîtes reviennent en stock, avec le lot qui avait été livré.

**Variante — le client avait déjà payé 1 500,00 MAD.** Reste dû avant l'avoir : 170,70 MAD. L'avoir ne peut ramener le reste dû qu'à zéro : 170,70 MAD sont imputés, la facture passe en **Payée**, et **363,80 − 170,70 = 193,10 MAD** s'affichent sur l'avoir en **Crédit disponible** : à réutiliser sur une prochaine facture (**Imputer**) ou à rembourser (**Rembourser**, voir [caisse-et-paiements.md](caisse-et-paiements.md)).

## 3. Comment fonctionnent les paliers de quantité, et pourquoi mon prix ne bouge plus ?

**Situation.** La Clinique Atlas est de type Clinique ; ce type est associé à la liste « Cliniques ». Gants nitrile M : prix de base 45,00 MAD HT. Paliers de la liste :

| À partir de | Prix HT |
|---|---|
| 1 | 40,00 |
| 10 | 37,50 |
| 50 | 35,00 |

Sur un devis :

1. Vous scannez les gants : Qté 1 → **40,00 MAD**.
2. Vous tapez Qté **12** : une demi-seconde plus tard, le prix passe à **37,50 MAD** → Total HT 12 × 37,50 = **450,00 MAD**.
3. Vous tapez Qté **60** : prix **35,00 MAD** → **2 100,00 MAD HT**.
4. Le commercial négocie et tape lui-même **34,00 MAD** : Total HT 60 × 34,00 = **2 040,00 MAD**.
5. Le client réduit à **30** boîtes : le prix **reste 34,00 MAD** (et non 37,50), car il a été saisi à la main → **1 020,00 MAD HT**.

Pour revenir au prix de la liste, supprimez la ligne et ajoutez de nouveau le produit.

> À la réouverture d'un document enregistré, une ligne dont le prix est différent du prix de la liste pour sa quantité est considérée comme saisie à la main.

## 4. Le client a une liste de prix, mais le prix proposé est le prix de base : pourquoi ?

**Situation.** Composite dentaire A2 : prix de base **230,00 MAD HT**.

- La Pharmacie Al Amal a sur sa fiche la liste « Pharmacies partenaires », qui **ne contient pas** le composite.
- Son type (Pharmacie) est associé à la liste « Revendeur », où le composite est à **205,00 MAD**.

Prix proposé : **230,00 MAD**. Le logiciel retient **une seule** liste par client, dans l'ordre : liste de la fiche client → liste du type de client → liste **Par défaut**. Ici, c'est « Pharmacies partenaires ». Comme le produit n'y figure pas, c'est le prix de base qui s'applique : la liste du type n'est pas consultée.

**Comparaison.** Le Cabinet Dr Benali n'a pas de liste sur sa fiche et son type n'est associé à aucune liste. La liste par défaut « Standard » contient le composite à 220,00 MAD : prix proposé **220,00 MAD**.

**Solution :** ajoutez le composite à la liste « Pharmacies partenaires » (**Catalogue** → **Listes de prix**), ou retirez la liste de la fiche du client pour qu'il suive celle de son type. Voir [../modules/catalogue.md](../modules/catalogue.md) et [../modules/tiers.md](../modules/tiers.md).

## 5. Le client annule une commande déjà confirmée : que devient le stock réservé ?

**Situation.** Commande CMD-2026-00035 de la Clinique Atlas, **Confirmée** : 15 seringues de composite A2, réservées en FEFO :

| Lot | DLC | En stock | Réservé (dont cette commande) | Libre |
|---|---|---|---|---|
| CMP-2401 | 31/03/2027 | 10 | 10 (8) | 0 |
| CMP-2405 | 30/09/2027 | 20 | 7 (7) | 13 |

1. Sur la commande, **Annuler la commande** → « Annuler cette commande ? — Les réservations de stock sont libérées et les bons de livraison brouillons annulés. »
2. La commande passe en **Annulé** ; un bon de livraison resté en **Brouillon** pour cette commande passe en **Annulé**. Nouveau stock libre : **8** sur CMP-2401 (10 − 2) et **20** sur CMP-2405. Rien n'est sorti de l'entrepôt.

**Si une livraison a déjà été validée** (par exemple 5 seringues), l'annulation est refusée : « Commande déjà en partie livrée : annulation impossible. » Cliquez **Solder la commande** : le reste (10 seringues) est libéré et la commande passe en **Clôturée**. Facturez ce qui a été livré ; si le client renvoie la marchandise, faites ensuite un avoir avec retour en stock.

## 6. Comment savoir qu'une facture est en retard ?

**Situation.** La Clinique Atlas a pour conditions de paiement « 30 jours ». Facture FA-2026-00018 émise le 10/09/2026 : **2 844,03 MAD TTC** → **Échéance 10/10/2026**.

- Le 05/10/2026, la clinique paie 1 000,00 MAD → **Partiellement payée**, **Reste dû 1 844,03 MAD**.
- Le 02/12/2026, dans **Ventes** → **Factures**, activez **En retard uniquement** : FA-2026-00018 apparaît (échéance dépassée de 53 jours, reste dû 1 844,03 MAD).
- Quand la clinique paie les 1 844,03 MAD (**Encaisser**), la facture passe en **Payée** et sort de la liste des retards.

À retenir :

- « En retard » n'est pas un statut : la facture reste **Émise** ou **Partiellement payée** ; c'est le filtre qui la repère.
- Avec la condition « 60 jours fin de mois », une facture du 15/10/2026 a pour échéance 14/12/2026 ramené à la fin du mois, soit le **31/12/2026**.
- Un client **sans** conditions de paiement a une échéance égale à la date de la facture : la facture apparaît en retard dès le lendemain.
- L'échéance suit la date d'émission : à l'**Émettre**, la facture prend la date du jour et l'échéance est recalculée avec les conditions de paiement. Seule une échéance saisie à la main sur le brouillon est conservée telle quelle.

## 7. J'ai cliqué deux fois sur « Facturer » : ai-je facturé deux fois ?

Non, tant que les factures sont en **Brouillon** : les quantités ne sont comptées comme facturées qu'à l'**émission**.

**Situation.** Bon BL-2026-00020 (25 gants + 6 anesthésiques, 1 670,70 MAD TTC). Deux brouillons identiques ont été créés.

1. Émettez le premier : il devient FA-2026-00041.
2. Si vous tentez d'émettre le second : « Une partie de ces livraisons est déjà facturée. »
3. Ouvrez le second brouillon → **Supprimer** → « Supprimer cette facture brouillon ? ».

Le client ne doit donc que 1 670,70 MAD, pas 3 341,40 MAD.

## 8. Une facture manuelle fait-elle sortir le stock ?

Non. **Facture manuelle** sert aux frais, prestations ou régularisations. Exemple : frais de livraison urgente pour la Clinique Atlas, 150,00 MAD HT, TVA 20 % = 30,00 MAD, **180,00 MAD TTC** : aucun mouvement de stock.

Si vous facturez à la main 10 boîtes de gants sans bon de livraison, la facture est correcte mais le stock n'a pas bougé : l'inventaire affichera 10 boîtes de trop. Pour vendre de la marchandise, passez toujours par commande → livraison → facture (ou par la vente comptoir).

## 9. Pourquoi ma commande est-elle bloquée par le plafond de crédit ?

**Situation.** Le Cabinet Dr Benali a un **Plafond de crédit** de **20 000,00 MAD** (fiche client, carte « Conditions commerciales »). Sa situation :

| Élément | Montant |
|---|---|
| Factures émises non payées (reste dû) | 12 000,00 MAD |
| Commande confirmée, livrée en partie, non encore facturée | + 3 000,00 MAD |
| Avance versée non imputée | − 1 000,00 MAD |
| Avoir disponible (crédit client) | − 500,00 MAD |
| **Encours** | **13 500,00 MAD** |

**Disponible** = 20 000,00 − 13 500,00 = **6 500,00 MAD**.

Vous confirmez une nouvelle commande de **8 000,00 MAD TTC** : 13 500,00 + 8 000,00 = **21 500,00 MAD** > 20 000,00. La confirmation est refusée et la fenêtre « Plafond de crédit dépassé » affiche **Encours** 13 500,00, **Montant de l'opération** 8 000,00, **Encours après opération** 21 500,00, **Plafond** 20 000,00. Message : « Plafond de crédit dépassé : encours 13 500,00 + 8 000,00 = 21 500,00 MAD pour un plafond de 20 000,00 MAD. »

**Comment débloquer ?**
- **Encaisser un règlement** : si le cabinet paie 2 000,00 MAD sur ses factures, l'encours tombe à 11 500,00 MAD ; 11 500,00 + 8 000,00 = 19 500,00 MAD ≤ 20 000,00 → la commande se confirme.
- **Réduire la commande** à 6 500,00 MAD TTC au plus.
- **Dérogation** : un utilisateur ayant « Déroger au plafond de crédit » (l'administrateur) saisit le **Motif de la dérogation** et clique **Valider avec dérogation**. La commande affiche « Dérogation au plafond de crédit : … » et la dérogation est inscrite au journal d'activité. Les autres utilisateurs lisent : « Demandez à un utilisateur habilité (droit « Déroger au plafond de crédit ») de valider cette opération, ou encaissez un règlement du client. »

**Bon à savoir.**
- Le contrôle a lieu à la **confirmation de la commande** (montant = Total TTC), à la **validation du bon de livraison** (bloqué seulement si le client dépasse déjà son plafond) et à l'**émission de la facture** (seulement pour la part non couverte par une commande, par exemple une facture manuelle). Une commande confirmée avec dérogation n'est plus contrôlée à la livraison ni à la facturation.
- Un plafond de **0** veut dire **Aucun plafond**.
- Les ventes au comptoir ne sont pas contrôlées.
- Pour une commande clôturée (**Solder la commande**), seule sa partie livrée et non facturée compte dans l'encours.

## 10. Quel niveau de relance l'application propose-t-elle, et quand ?

**Réglages.** Paramètres → E-mail, onglet **Niveaux de relance** : `0, 15, 30` (niveau 1 dès le lendemain de l'échéance, niveau 2 à J+15, niveau 3 à J+30).

**Situation au 03/12/2026** (écran **Ventes → Relances**) pour la **Clinique Atlas** :

| Facture | Échéance | Reste dû | Jours de retard | Dernière relance | Niveau suggéré |
|---|---|---:|---:|---|---|
| FA-2026-00041 | 31/10/2026 | 12 450,00 | 33 | Jamais | Niveau 1 |
| FA-2026-00052 | 20/11/2026 | 3 520,00 | 13 | Jamais | Niveau 1 |

FA-2026-00041 a plus de 30 jours de retard, mais elle n'a jamais été relancée : l'application propose le **niveau 1**, car les niveaux montent un par un.

**Envoi groupé.** Cochez les deux factures → **Envoyer les relances** : un seul e-mail de **Niveau 1** à la clinique, avec les deux factures listées et « Total restant dû : 15 970,00 MAD » (12 450,00 + 3 520,00).

**Prochain niveau de FA-2026-00041.** Niveau 2 = la date la plus tardive entre :
- l'échéance + 15 jours = 15/11/2026 ;
- la dernière relance + (15 − 0) jours = 03/12/2026 + 15 = **18/12/2026**.

La colonne affiche « Niveau suivant le 18/12/2026 ». Si le niveau 2 part le 18/12/2026, le niveau 3 sera proposé le **02/01/2027** (18/12/2026 + 15 jours ; l'échéance + 30 jours, le 30/11/2026, est déjà passée).

**Bon à savoir.**
- Si la clinique paie FA-2026-00052 avant le clic sur **Envoyer**, elle est retirée de la relance automatiquement.
- Une relance en **Échec** ne compte pas : la facture reste au même niveau suggéré.
- Rien n'est envoyé automatiquement : la liste est un outil de décision.
