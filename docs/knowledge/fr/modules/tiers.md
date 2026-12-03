---
module: tiers
titre: Tiers — clients et fournisseurs
rôles: [administrateur, commercial, acheteur, comptable, magasinier, caissier]
mots-clés: [tiers, client, fournisseur, fiche client, type de client, cabinet dentaire, clinique, laboratoire, revendeur, particulier, ICE, identifiant fiscal, IF, registre de commerce, RC, condition de paiement, échéance, fin de mois, liste de prix, plafond de crédit, solde, encours, avance, contacts, adresses, disponible, crédit client, aucun plafond, dérogation, rembourser, remboursement, avoir fournisseur, relances, onglet Relances, envoyer le relevé par e-mail, contacts e-mail]
langue: fr
mis_à_jour: 2026-12-03
---

# Tiers

## À quoi il sert

Le module Tiers regroupe les fiches de tous les partenaires commerciaux :
- les **clients** : cabinets dentaires, médecins, cliniques, laboratoires de prothèse, revendeurs et particuliers ;
- les **fournisseurs** : laboratoires, fabricants et distributeurs.

Chaque fiche contient l'identification légale marocaine (ICE, identifiant fiscal, registre de commerce), les coordonnées, les contacts, les adresses et les conditions commerciales (condition de paiement, liste de prix, plafond de crédit). La liste affiche aussi le **solde** de chaque tiers : ce qu'il reste à encaisser auprès d'un client ou à payer à un fournisseur.

Menu : **Tiers** → **Clients** et **Tiers** → **Fournisseurs**.

## Concepts clés

**Code tiers** — attribué automatiquement à la création : `CL00001`, `CL00002`… pour les clients, `FR00001`… pour les fournisseurs. Il ne se modifie pas et apparaît sous le nom dans la liste.

**Type de client** (clients uniquement, obligatoire) — « Cabinet dentaire », « Médecin », « Clinique », « Laboratoire », « Revendeur » ou « Particulier ». Le type sert à filtrer la liste et à appliquer automatiquement une liste de prix (voir « Listes de prix par type »).

**Identification** — « ICE » (Identifiant Commun de l'Entreprise, 15 chiffres), « Identifiant fiscal », « Registre de commerce ». Ces mentions sont reprises sur les documents. L'ICE est facultatif (un particulier n'en a pas), mais s'il est saisi il doit compter exactement 15 chiffres.

**Condition de paiement** — par exemple « Comptant », « 30 jours », « 60 jours fin de mois ». Elle détermine la date d'échéance des factures du client. Les conditions se créent dans **Paramètres** → **TVA et conditions**, onglet « Conditions de paiement ».

**Liste de prix** (clients) — le tarif négocié du client. Si le champ est vide (« Liste par défaut »), le client reçoit la liste de son type, sinon la liste par défaut du catalogue, sinon le prix de base des produits.

**Plafond de crédit** (clients) — montant maximum d'encours accordé au client, renseigné sur la fiche (0 = **Aucun plafond**). Il est contrôlé à la confirmation des commandes, à la validation des bons de livraison et à l'émission des factures (voir [ventes.md](ventes.md), § 4.7). La fiche client affiche « Encours / Plafond / Disponible / Crédit client » et un bouton **Rembourser** quand le client a du crédit disponible.

**Solde** — pour un client : ce qu'il doit encore (factures émises non payées et non couvertes par un avoir) moins les paiements reçus non encore imputés à une facture (avances). Pour un fournisseur : ce que la société lui doit encore sur ses factures validées moins les paiements faits d'avance. Un solde positif s'affiche en couleur d'alerte.

**Contacts** — les interlocuteurs du tiers : nom, « Fonction », « Téléphone », « E-mail ».

**Adresses** — une ou plusieurs adresses avec un « Type d'adresse » : « Facturation », « Livraison » ou « Autre ».

**Actif / Inactif** — un tiers inactif est conservé avec tout son historique.

## Procédures pas à pas

### Créer un client
1. **Tiers** → **Clients** → **Nouveau client**.
2. Carte « Identification » : saisissez le **Nom** (obligatoire), choisissez le **Type** (« Cabinet dentaire » par défaut), puis « ICE », « Identifiant fiscal », « Registre de commerce », « Téléphone », « E-mail », « Ville » et éventuellement des « Notes ».
3. Carte « Conditions commerciales » : choisissez la « Condition de paiement », la « Liste de prix » (laissez « Liste par défaut » pour appliquer le tarif du type de client), le « Plafond de crédit », et laissez « Actif » coché.
4. Carte « Contacts » : **Ajouter**, puis nom, fonction, téléphone et e-mail de chaque interlocuteur (ex. le Dr Benali et son assistante).
5. Carte « Adresses » : **Ajouter**, choisissez le « Type d'adresse », saisissez l'« Adresse », la « Ville » (obligatoires) et le « Code postal ».
6. **Enregistrer**. Le code client (`CL…`) s'affiche sous le nom.

### Créer un fournisseur
1. **Tiers** → **Fournisseurs** → **Nouveau fournisseur**.
2. Même fiche qu'un client, sans type, sans liste de prix et sans plafond de crédit : nom, ICE, IF, RC, coordonnées, « Condition de paiement », contacts, adresses.
3. **Enregistrer**. Le code fournisseur (`FR…`) est attribué.

### Rechercher un tiers et consulter son solde
1. **Tiers** → **Clients** (ou **Fournisseurs**).
2. Tapez dans la recherche un nom, un code, un ICE, un téléphone ou un e-mail (téléphone et e-mail : clients uniquement).
3. Pour les clients, filtrez par type avec la liste « Tous les types ».
4. La colonne « Solde » donne l'encours de chaque tiers. Cliquez sur le nom pour ouvrir la fiche.

### Éditer le relevé de compte d'un client ou d'un fournisseur
1. **Tiers** → **Clients** (ou **Fournisseurs**) → cliquez sur le nom pour ouvrir la fiche.
2. Cliquez **Relevé** en haut de la fiche (bouton visible avec la permission « Voir les paiements »). L'écran « Relevé de compte » s'ouvre.
3. Choisissez la période avec les champs « Du » et « Au ». Par défaut : du 1er janvier de l'année en cours à aujourd'hui.
4. Le tableau affiche les colonnes **Date**, **Opération**, **N°**, **Référence**, **Débit**, **Crédit**, **Solde** :
   - première ligne « Solde initial au … » : ce qui était dû avant le début de la période ;
   - une ligne par mouvement, du plus ancien au plus récent, avec le solde courant ; cliquez sur le N° pour ouvrir le document ;
   - en bas, « Totaux de la période » (débit, crédit) et « Solde final au … ».
5. **Exporter en Excel** télécharge le relevé (`releve-<code>-<du>-<au>.xlsx`, en arabe si l'interface est en arabe).
6. **Imprimer** ouvre le PDF (français par défaut ; la flèche propose Français, العربية ou bilingue) avec l'en-tête de la société, prêt à envoyer au tiers.
7. **Envoyer par e-mail** (clients uniquement, si l'envoi est activé dans **Paramètres → E-mail**) : le relevé de la période affichée part en PDF au client, en français ou en arabe ; le bloc **E-mails envoyés** apparaît sous le relevé. Voir [emails-relances.md](emails-relances.md).

Opérations prises en compte :
- **Client** — au débit : « Facture » (factures émises) et « Annulation de règlement » ; au crédit : « Avoir » (part imputée sur la facture) et « Règlement ».
- **Fournisseur** — au crédit : « Facture fournisseur » (factures validées) et « Annulation de règlement » ; au débit : « Règlement » versé.
- Un règlement annulé apparaît deux fois (à sa date, puis à la date d'annulation) : l'effet net est nul.
- Les brouillons, factures annulées et retours fournisseur (sans montant) n'apparaissent pas.

Le « Solde final » d'un relevé arrêté à aujourd'hui est exactement le solde de la colonne « Solde » de la liste.

**Exemple chiffré — Cabinet Benali, relevé du 01/01/2026 au 02/12/2026**

| Date | Opération | Débit | Crédit | Solde |
|---|---|---:|---:|---:|
| 01/01/2026 | Solde initial au 01/01/2026 | | | 0,00 |
| 10/11/2026 | Facture FA-2026-00120 | 1 200,00 | | 1 200,00 |
| 15/11/2026 | Règlement (Virement) | | 500,00 | 700,00 |
| 20/11/2026 | Avoir AV-2026-00008 (sur FA-2026-00120) | | 200,00 | 500,00 |
| | Totaux de la période | 1 200,00 | 700,00 | |
| | **Solde final au 02/12/2026** | | | **500,00** |

Solde final = 0,00 + 1 200,00 − 700,00 = **500,00 MAD**, le même montant que la colonne « Solde » de la liste des clients.

### Voir les relances envoyées à un client
1. **Tiers** → **Clients** → ouvrez le client.
2. Onglet **Relances** (à côté de **Fiche**, visible avec la permission « Relancer les clients (factures échues) ») : chaque relance avec sa date, ses destinataires, son objet et son niveau, son statut (**En attente**, **Envoyé**, **Échec**), son auteur et les factures qu'elle listait.
3. Pour envoyer une nouvelle relance : **Ventes → Relances** (voir [emails-relances.md](emails-relances.md) §3.4).

L'**E-mail** de la fiche et les e-mails des **Contacts** sont proposés comme destinataires de tous les envois (le premier : e-mail de la fiche, sinon le premier contact). Un client sans aucune adresse est signalé « Pas d'adresse e-mail » dans les relances.

### Associer une liste de prix à un type de client
1. **Tiers** → **Clients** → **Listes de prix par type**.
2. Pour chaque type (Cabinet dentaire, Clinique, Revendeur…), choisissez une liste de prix, ou « Liste par défaut ».
3. **Enregistrer**. Tous les clients de ce type sans liste propre sur leur fiche reçoivent désormais ce tarif.

### Modifier, désactiver ou supprimer un tiers
1. Ouvrez la fiche, modifiez, puis **Enregistrer**.
2. Pour ne plus travailler avec un tiers, décochez « Actif ».
3. **Supprimer** (confirmation « Supprimer cet élément ? ») retire la fiche des listes ; les documents passés gardent le nom du tiers.

## Règles métier et calculs

### Calcul du solde client
Solde = somme, sur les factures émises (ni brouillon, ni annulées), de (Total TTC − montant payé − montant des avoirs) − paiements validés non imputés à une facture − crédit disponible des avoirs (avoirs émis non imputés et non remboursés).

**Exemple chiffré — Clinique Atlas**
- Facture FA-2026-00010 : 12 000,00 MAD TTC, déjà payée 5 000,00 MAD, avoir de 1 200,00 MAD → reste 5 800,00 MAD.
- Facture FA-2026-00014 : 3 480,00 MAD TTC, non payée → reste 3 480,00 MAD.
- Facture brouillon de 2 400,00 MAD : ignorée tant qu'elle n'est pas émise.
- Un chèque de 1 000,00 MAD reçu et pas encore imputé à une facture (avance).

Solde = 5 800,00 + 3 480,00 − 1 000,00 = **8 280,00 MAD**.

Si la Clinique Atlas a un plafond de crédit de 10 000,00 MAD et aucune commande confirmée non facturée, son encours est de 8 280,00 MAD et il lui reste 1 720,00 MAD **Disponible**. Une commande confirmée non facturée de 2 000,00 MAD TTC s'ajouterait à l'encours (voir [ventes.md](ventes.md), § 4.7).

Un solde négatif signifie que le client a payé d'avance plus qu'il ne doit (crédit en sa faveur).

### Calcul du solde fournisseur
Solde = somme, sur les factures fournisseur validées (ni brouillon, ni annulées), de (Total TTC − montant payé − avoirs imputés) − règlements validés non imputés − crédit disponible des avoirs fournisseur. Le relevé fournisseur affiche les lignes « Avoir fournisseur ».
Exemple — Dentalis Maroc : facture de 18 600,00 MAD TTC réglée à hauteur de 10 000,00 MAD, plus un virement d'avance de 2 000,00 MAD non imputé → solde = 8 600,00 − 2 000,00 = **6 600,00 MAD** à payer.

### Date d'échéance selon la condition de paiement
Échéance = date de la facture + nombre de jours ; si l'option « Fin de mois » est cochée, on va ensuite au dernier jour du mois obtenu. Sans condition, l'échéance est la date de la facture.
- « 30 jours » : facture du 15/03/2026 → échéance 14/04/2026.
- « 60 jours fin de mois » : facture du 15/03/2026 → 14/05/2026 → fin de mois → **31/05/2026**.
Une facture non soldée après son échéance apparaît avec le filtre « En retard uniquement » des factures (voir [ventes.md](ventes.md)).

### Quelle liste de prix s'applique ?
Ordre de priorité : 1) la liste de la fiche client ; 2) la liste du type de client ; 3) la liste par défaut du catalogue ; 4) le prix de base de la variante.
Exemple : Pharmacie Al Amal est de type « Revendeur », sans liste sur sa fiche ; le type Revendeur est associé à la liste « Revendeur » → elle paie les prix « Revendeur » (ex. 37,50 MAD HT au lieu de 45,00 MAD à partir de 10 boîtes). Si on lui attribue sur sa fiche la liste « Grossiste », c'est cette dernière qui s'applique. Détail des paliers : [catalogue.md](catalogue.md).

### Contrôles à l'enregistrement
- Nom obligatoire ; type obligatoire pour un client.
- ICE : vide ou exactement 15 chiffres (ex. `001234567000089`).
- E-mail : format valide s'il est saisi (enregistré en minuscules).
- Plafond de crédit : 0 ou plus.
- Contacts : nom obligatoire. Adresses : adresse et ville obligatoires ; pays Maroc par défaut.

## Statuts et transitions

| État | Effet |
|---|---|
| Actif | Le tiers est utilisable normalement. |
| Inactif | La fiche et l'historique sont conservés ; à utiliser pour un client ou fournisseur avec qui on ne travaille plus. |
| Supprimé | La fiche n'apparaît plus dans les listes ; les documents existants restent intacts. |

Le passage Actif ↔ Inactif se fait avec l'interrupteur « Actif » de la carte « Conditions commerciales », puis **Enregistrer**.

## Permissions

| Action | Permission | Rôles de démonstration |
|---|---|---|
| Voir les listes et fiches Clients / Fournisseurs, le solde | Voir les tiers | Tous les rôles |
| Créer, modifier, supprimer un client ou un fournisseur | Gérer les tiers | Administrateur, Commercial, Acheteur |
| **Listes de prix par type** | Gérer les prix | Administrateur |
| **Relevé** de compte (écran, Excel, PDF) | Voir les tiers + Voir les paiements | Administrateur, Commercial, Acheteur, Caissier |
| **Envoyer par e-mail** le relevé | + Envoyer des documents par e-mail | Administrateur, Commercial, Comptable |
| Onglet **Relances** du client | Relancer les clients (factures échues) | Administrateur, Commercial, Comptable |

Sans « Gérer les tiers », la fiche s'ouvre en lecture seule. Un caissier sans « Voir les tiers » ne peut vendre au comptoir qu'à un client de passage (voir [caisse-comptoir.md](caisse-comptoir.md)). Guides par rôle : [administrateur](../roles/administrateur.md), [commercial](../roles/commercial.md), [acheteur](../roles/acheteur.md), [comptable](../roles/comptable.md), [magasinier](../roles/magasinier.md), [caissier](../roles/caissier.md).

## Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Valeur invalide (sous ICE) | L'ICE ne fait pas 15 chiffres ou contient des espaces / lettres. | Saisissez les 15 chiffres sans espace, ou laissez vide pour un particulier. |
| Adresse e-mail invalide | Format d'e-mail incorrect. | Corrigez (ex. `contact@cabinet-benali.ma`). |
| Champ obligatoire | Nom manquant, ou contact sans nom, ou adresse sans adresse / ville. | Complétez ou supprimez la ligne vide de contact / d'adresse. |
| Vérifiez les champs en rouge. | Une valeur a été refusée à l'enregistrement. | Corrigez les champs signalés. |
| Action non autorisée. | Votre rôle n'a pas « Gérer les tiers » (ou « Gérer les prix »). | Demandez la permission à l'administrateur. |
| Le client ne reçoit pas le tarif attendu | Une liste est inscrite sur sa fiche (prioritaire sur celle du type), ou son type n'a pas de liste associée. | Vérifiez le champ « Liste de prix » de la fiche et **Listes de prix par type**. |
| Le solde ne baisse pas après un encaissement | Le paiement a été annulé ou n'a pas été enregistré. (Un paiement validé fait toujours baisser le solde, qu'il soit imputé à une facture ou gardé comme avance.) | Vérifiez le paiement dans **Caisse et paiements** → **Paiements** (voir [tresorerie-paiements.md](tresorerie-paiements.md)). |

## Liens avec les autres modules

- **Ventes** ([ventes.md](ventes.md)) : devis, commandes, livraisons et factures sont établis pour un client ; la liste de prix et la condition de paiement de la fiche s'appliquent automatiquement.
- **Achats et réception** ([achats-reception.md](achats-reception.md)) : commandes, réceptions et factures fournisseur sont rattachées à un fournisseur.
- **Trésorerie et paiements** ([tresorerie-paiements.md](tresorerie-paiements.md)) : encaissements clients et règlements fournisseurs ; ils font baisser le solde.
- **Vente comptoir** ([caisse-comptoir.md](caisse-comptoir.md)) : client facultatif ; le choisir applique son tarif.
- **Catalogue** ([catalogue.md](catalogue.md)) : listes de prix et paliers de quantité.
- **Paramètres** ([parametres.md](parametres.md)) : conditions de paiement, numérotation des codes tiers, rôles.
- **Tableau de bord** ([tableau-de-bord.md](tableau-de-bord.md)) : suivi global de l'activité.
- **E-mails et relances** ([emails-relances.md](emails-relances.md)) : destinataires proposés, relevé par e-mail, onglet **Relances**.

## FAQ

**Un client particulier doit-il avoir un ICE ?**
Non. Choisissez le type « Particulier » et laissez l'ICE vide. Pour un professionnel, l'ICE (15 chiffres) est attendu sur les factures.

**Pourquoi le solde d'un client est négatif ?**
Il a versé plus qu'il ne doit : par exemple une avance de 2 000,00 MAD alors qu'aucune facture n'est ouverte → solde −2 000,00 MAD. L'avance pourra être imputée sur ses prochaines factures.

**Une facture en brouillon compte-t-elle dans le solde ?**
Non. Seules les factures émises (avec leur numéro légal FA-…) comptent.

**Un même laboratoire est à la fois client et fournisseur. Comment faire ?**
Créez deux fiches : une dans **Clients**, une dans **Fournisseurs**. Leurs soldes sont suivis séparément.

**Comment appliquer un tarif revendeur à tous les revendeurs d'un coup ?**
**Tiers** → **Clients** → **Listes de prix par type**, associez « Revendeur » à la liste voulue, **Enregistrer**. Les fiches qui ont leur propre liste gardent la leur.

**Le plafond de crédit bloque-t-il les ventes ?**
Oui. Une commande dont la confirmation ferait dépasser le plafond est refusée (fenêtre « Plafond de crédit dépassé »), sauf dérogation par un utilisateur ayant « Déroger au plafond de crédit ». Le contrôle s'applique aussi aux bons de livraison et aux factures, pas aux ventes comptoir. Un plafond de 0 = aucun contrôle. Exemple chiffré : [../faq/ventes.md](../faq/ventes.md), question 9.

**Que devient l'historique si je supprime un client ?**
Les devis, factures et paiements existants restent intacts et gardent le nom du client ; seule la fiche disparaît des listes. Préférez « Inactif » si vous pourriez retravailler avec lui.
