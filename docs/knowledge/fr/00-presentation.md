---
module: presentation
titre: Présentation de Medical Dentaire
rôles: [tous]
mots-clés: [présentation, ERP, distribution médicale, dentaire, modules, circuit, traçabilité, CUMP, langues, thème, recherche, responsable stock, plafond de crédit, avoir fournisseur, écart de prix d'achat, livraisons, expédition, livreur, transporteur, contre-remboursement]
langue: fr
mis_à_jour: 2026-12-03
---

# Présentation de Medical Dentaire

## Qu'est-ce que Medical Dentaire ?
Medical Dentaire est un logiciel de gestion (ERP) conçu pour les distributeurs de produits médicaux et dentaires au Maroc. Il couvre tout le parcours d'un article : de la commande au fournisseur jusqu'à l'encaissement du client, en passant par le stock, la livraison et la facture.

Le logiciel est la référence unique de l'entreprise : prix, stock, clients et documents y sont tenus à jour. La boutique en ligne n'est qu'un canal de vente qui s'appuie sur ces données.

## Pour qui ?
- **Distributeurs B2B** qui vendent à des cabinets dentaires, médecins, cliniques, laboratoires et revendeurs (par exemple Dentalis Maroc qui livre la Clinique Atlas ou le Cabinet Dr Benali).
- **Points de vente avec comptoir** qui servent aussi des particuliers ou des clients de passage (vente comptoir).
- Chaque personne de l'équipe travaille avec un **rôle** : administrateur, magasinier, responsable stock, acheteur, commercial, caissier, comptable, livreur. Le menu n'affiche que ce que le rôle autorise.

## Les modules
Le menu latéral est organisé en sections :

| Section | Contenu |
|---|---|
| **Vue d'ensemble** | Tableau de bord (page d'accueil) |
| **Catalogue** | Produits, Catégories, Marques, Listes de prix, Étiquettes |
| **Tiers** | Clients, Fournisseurs |
| **Stock** | Niveaux de stock, Mouvements, Ajustements, Transferts, Inventaires, Alertes, Rappel de lot, Entrepôts |
| **Achats** | Commandes fournisseur, Réceptions, Factures fournisseur, Retours fournisseur, Avoirs fournisseur, Écarts de prix d'achat |
| **Ventes** | Devis, Commandes client, Bons de livraison, Factures, Avoirs, Relances |
| **Livraisons** | Expéditions, Tournées, Ma tournée (livreur), Remises des fonds, Transporteurs |
| **Caisse et paiements** | Vente comptoir, Sessions de caisse, Paiements |
| **Paramètres** | Société, TVA et conditions, Comptabilité et conformité, E-mail, Utilisateurs et rôles, Journal d'activité |

## Comment les modules s'enchaînent
Le circuit principal suit le trajet de la marchandise et de l'argent :

1. **Achat** : l'acheteur crée une commande fournisseur (par exemple chez Dentalis Maroc) et la confirme.
2. **Réception** : le magasinier réceptionne la marchandise au scan, avec lots, dates de péremption et numéros de série. À la validation, le stock augmente et le coût moyen (CUMP) est recalculé.
3. **Stock** : les quantités sont suivies par entrepôt, emplacement et lot (physique, réservé, disponible).
4. **Vente** : le commercial fait un devis pour la Clinique Atlas, le transforme en commande et la confirme. La confirmation réserve le stock, lots à péremption la plus proche en premier (FEFO).
5. **Livraison** : le magasinier prépare le bon de livraison au scan, puis le valide : le stock sort. Le bon est ensuite **expédié** : confié à un livreur de l'entreprise (écran **Ma tournée** sur téléphone, signature du client) ou à un transporteur. L'argent encaissé à la livraison (contre-remboursement) est rendu à l'entreprise lors de la **remise des fonds**.
6. **Facture** : la livraison est facturée, puis la facture est émise et reçoit son numéro légal.
7. **Encaissement** : le paiement du client (espèces, chèque, virement, carte…) est imputé sur la facture ; le reste dû tombe à zéro.

Côté fournisseur, le même principe s'applique : réception → facture fournisseur → règlement fournisseur. Si la facture porte un autre prix que la réception, le coût moyen est corrigé pour les unités encore en stock et le reste est suivi comme écart de prix d'achat. Les retours et remises du fournisseur sont enregistrés en **avoirs fournisseur**.

Côté client, chaque client peut avoir un **plafond de crédit** : une commande qui le ferait dépasser est bloquée, sauf dérogation motivée.

### Le comptoir
Pour les ventes immédiates, la **Vente comptoir** regroupe tout en une étape : on scanne les articles, on encaisse, le stock sort et la facture est créée automatiquement. Elle fonctionne avec une **session de caisse** : ouverture avec un fond de caisse, ventes, mouvements d'espèces, puis clôture avec comptage et calcul de l'écart.

## Traçabilité lots, séries et péremption
Chaque produit peut être suivi :
- **par lot** (numéro de fabrication) ;
- **par date de péremption (DLC)** ;
- **par numéro de série** (une unité = un numéro, pour les équipements).

Les codes-barres GS1 des fabricants sont lus directement : un seul scan renseigne le produit, le lot et la date de péremption. Les sorties de stock proposent toujours le lot qui périme le plus tôt (FEFO). Les lots périmés ou bloqués ne peuvent pas être vendus. Le **Rappel de lot** retrouve en quelques secondes le fournisseur, le stock restant et les clients livrés pour un lot ou un numéro de série.

## Valorisation au CUMP
Le stock est valorisé au **coût unitaire moyen pondéré (CUMP)**, recalculé à chaque réception.

Exemple : 10 boîtes de gants en stock à 100 MAD. On reçoit 20 boîtes à 115 MAD.
Nouveau CUMP = (10 × 100 + 20 × 115) ÷ 30 = 3 300 ÷ 30 = **110 MAD**.

## Langues et thème
- L'interface est disponible en **français, arabe et anglais**. En arabe, l'écran passe de droite à gauche. Changement par l'icône de traduction (en haut, sur le site, la page de connexion, le logiciel et la caisse) : un petit menu propose **Français**, **العربية**, **English** ; la langue active est en gras.
- Le logiciel s'ouvre en **mode clair**. L'icône lune passe en **mode sombre** en un clic ; l'icône soleil revient en mode clair. Le choix est mémorisé sur l'appareil et, une fois connecté, sur votre compte.

## Recherche globale (Ctrl+K)
Depuis n'importe quel écran, **Ctrl+K** (⌘+K sur Mac) ouvre la **Recherche globale**. On peut y taper ou scanner : un nom de produit, un SKU, un code-barres, un client, un numéro de document (par exemple FA-2026-00012) ou le nom d'un écran.

## Documents et impression
Les documents (commandes, bons de livraison, factures, avoirs…) portent un numéro automatique par type et par année (BC pour commande fournisseur, BL pour bon de livraison, FA pour facture, AV pour avoir…). Ils peuvent être imprimés avec le bouton **Imprimer**. Les mentions légales de la société (ICE, IF, RC, Patente, CNSS) sont reprises sur les documents. Devis, factures, avoirs, relevés de compte et commandes fournisseur peuvent aussi partir par e-mail (**Envoyer par e-mail**, PDF joint en français ou en arabe) une fois l'envoi activé dans Paramètres → E-mail ; **Ventes → Relances** prépare les relances des factures échues (voir [modules/emails-relances.md](modules/emails-relances.md)).

## Sécurité et contrôle
- Chaque utilisateur se connecte avec son e-mail et son mot de passe.
- Les actions sensibles sont enregistrées dans le **Journal d'activité** (qui a fait quoi, quand).
- Une facture émise ne se modifie plus : on la corrige par un avoir.
- Les opérations sensibles sont validées par une deuxième personne : le responsable stock valide les ajustements et inventaires, le comptable émet les avoirs préparés par les commerciaux, seul un utilisateur habilité peut déroger au plafond de crédit.
