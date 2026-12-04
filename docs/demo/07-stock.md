> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 07 · Stock

Durée estimée : 20 min

## 1. À quoi ça sert

Le stock est suivi **par emplacement, par lot et par numéro de série**. On sait à tout moment ce qui est là, où, et
jusqu'à quand il peut être vendu. Ce module montre les opérations courantes du responsable stock.

**Vocabulaire**

- **Physique / Réservé / Disponible** : physique = ce qui est en rayon ; réservé = promis à des commandes clients
  confirmées ; **disponible = physique − réservé**. Exemple (module 08) : 99 gants, 20 réservés → 79 disponibles.
- **Transfert** : déplacer du stock d'un emplacement à un autre. La quantité totale ne change pas.
- **Ajustement** : correction manuelle avec un motif (casse, perte…). Exemple : 1 articaïne cassée → stock −1,
  perte de 180,00 au CUMP.
- **Inventaire tournant** : on compte seulement certains articles ; seuls ceux-là sont corrigés.
- **Écart d'inventaire** : compté − théorique. Exemple : 29 comptés, 30 attendus → écart −1.
- **Alerte DLC** : liste des lots qui périment dans 90, 30 jours ou aujourd'hui.
- **Rappel de lot** : retrouver d'où vient un lot, où il est encore, et à quels clients il a été livré.
- **FEFO** : « premier périmé, premier sorti ». Le lot qui périme le plus tôt sort en premier.

## 2. Avec quel compte

`stock@md-guide.test` (Responsable stock). Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.

## 3. Étapes à refaire

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | **Stock › Niveaux de stock** | Lire | Gants 100 / 0 / 100 ; articaïne 20 / 0 / 20 ; thermomètre 5 / 0 / 5 (**Physique / Réservé / Disponible**) | |
| 2 | idem | Cliquer sur la ligne gants | Détail par **Emplacement**, **Lot**, **DLC** : A-01 · GNT-2702 · 30 ; A-01 · GNT-2709 · 30 ; A-01 · GNT-2712 · 40 | |
| 3 | **Stock › Transferts** | **Nouveau transfert** → **Depuis** Dépôt Casablanca ; **Vers** Dépôt Casablanca (à choisir avant d'ajouter une ligne) | | |
| 4 | idem | Scanner le code gants lot GNT-2712 ; **Source (emplacement · lot)** « A-01 · GNT-2712 » ; **Destination** A-02 ; **Quantité** 10 | Ligne prête | |
| 5 | idem | **Valider** → « Valider et mouvementer le stock ? » → **Confirmer** | Transfert validé | |
| 6 | **Stock › Niveaux de stock** → ligne gants | Lire le détail | Toujours **100** gants ; GNT-2712 : 30 en A-01 et 10 en A-02 | |
| 7 | **Stock › Ajustements** | **Nouvel ajustement** → **Motif** Casse ; scanner l'articaïne lot ART-2706 ; **Emplacement** A-01 ; **Lot** ART-2706 ; bouton **Sortie** (−) ; **Quantité** 1 | Ligne −1 | |
| 8 | idem | **Valider** → **Confirmer** | Articaïne **19** ; CUMP 180,00 ; valeur 3 420,00 (−180,00) | |
| 9 | **Stock › Inventaires** | **Nouvel inventaire** → **Portée** **Inventaire tournant** (« Seuls les articles comptés sont corrigés. ») ; **Notes** au choix → **Démarrer** | Inventaire ouvert | |
| 10 | idem | Champ **Scannez un emplacement ou un produit…** : taper A-01 + Entrée | Message « Emplacement A-01 » | |
| 11 | idem | **Quantité** 29, puis scanner le code gants lot GNT-2702 | Ligne : **Théorique** 30, **Compté** 29, **Écart** −1 ; « 1 écart(s) » | |
| 12 | idem | **Valider** → « Valider l'inventaire et corriger le stock ? » → **Confirmer** | Gants **99** (GNT-2702 : 29) | |
| 13 | **Stock › Alertes** | Carte **Péremptions à venir** (J-90 / J-30 / J-0) | Lot **GNT-2702**, DLC 28/02/2027, 29 en stock | |
| 14 | **Stock › Rappel de lot** | **N° de lot ou de série (ou scannez un GS1)…** → ART-2706 | **Réceptions (fournisseur)** : DentaPro, 18 puis 2 ; **Stock restant** : A-01 : 19 ; **Clients livrés** : aucun pour l'instant ; bouton **Exporter en CSV** | |

Ne **pas** cliquer **Bloquer le lot** pendant la démo : l'articaïne ne pourrait plus être vendue.

L'alerte de l'étape 13 dépend de la date du jour : le lot GNT-2702 apparaît dès qu'il reste moins de 90 jours avant sa DLC (à partir du 30 novembre 2026).

## 4. Résultat attendu

| Produit | Physique | Détail | CUMP | Valeur |
|---|---|---|---|---|
| Gants | **99** | GNT-2702 : 29 (A-01) · GNT-2709 : 30 (A-01) · GNT-2712 : 30 (A-01) + 10 (A-02) | 42,00 | 4 158,00 |
| Articaïne | **19** | ART-2706 : 19 (A-01) | 180,00 | 3 420,00 |
| Thermomètre | **5** | TH-0001 à TH-0005 (A-01) | 250,00 | 1 250,00 |
| **Valeur du stock** | | | | **8 828,00** |

Calcul : 9 050,00 − 180,00 (casse) − 42,00 (écart d'inventaire au CUMP de 42,00) = 8 828,00.

## 5. Ce qu'il faut montrer à Amine

1. Le stock est visible au lot et à l'emplacement près, avec la DLC : rien ne se perd entre A-01 et A-02.
2. Casse et inventaire passent par un motif et une validation : chaque écart est tracé et chiffré au coût moyen.
3. Le rappel de lot répond en quelques secondes à « d'où vient ce lot, où est-il, à qui l'a-t-on livré ? »
   (indispensable en cas de rappel du fabricant).
