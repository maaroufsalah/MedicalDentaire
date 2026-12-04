---
module: parametres
titre: Paramètres — société, TVA, conditions de paiement, numérotation, utilisateurs et rôles, langue et thème, journal d'activité, recherche globale
rôles: [administrateur, comptable]
mots-clés: [identité visuelle, logo principal, logo vertical, logo fond sombre, symbole, logo monochrome, favicon, icône d'application, afficher le mot de passe, comptabilité et conformité, droit de timbre, délai par défaut, 60 jours, loi 69-21, balance âgée, tranches, régime de TVA, débits, encaissements, comptes comptables, CGNC, clôture de période, rouvrir une période, paramètres, société, raison sociale, ICE, IF, identifiant fiscal, RC, registre de commerce, patente, CNSS, RIB, banque, mentions légales, préfixe code-barres interne, TVA, taux par défaut, conditions de paiement, échéance, fin de mois, numérotation, séquence, préfixe, utilisateur, rôle, permission, mot de passe, langue, thème, sombre, clair, journal d'activité, recherche globale, Ctrl+K, avoir fournisseur, AVF, responsable stock, valider un ajustement, préparer des avoirs, émettre et imputer des avoirs, déroger au plafond de crédit, e-mail, SMTP, serveur d'envoi, activer l'envoi d'e-mails, e-mail de test, modèles d'e-mail, niveaux de relance, envoyer des documents par e-mail, relancer les clients]
langue: fr
mis_à_jour: 2026-12-04
---

# Paramètres

## 1. À quoi il sert

Le menu **Paramètres** regroupe ce qui se règle une fois pour toute l'entreprise :
- **Société** : l'identité légale et les coordonnées imprimées sur les documents ;
- **TVA et conditions** : les taux de TVA, les conditions de paiement et la numérotation des documents ;
- **Utilisateurs et rôles** : qui se connecte et ce que chacun a le droit de faire ;
- **Journal d'activité** : qui a fait quoi, quand ;
- **Comptabilité et conformité** : droit de timbre, délais de paiement (loi 69-21), régime de TVA, comptes comptables et clôture de période (détail dans [comptabilite.md](comptabilite.md)) ;
- **E-mail** : le serveur d'envoi des e-mails (désactivé par défaut), les modèles de messages FR/AR et les niveaux de relance (détail dans [emails-relances.md](emails-relances.md)).

Les réglages des livraisons ne sont pas dans ce menu : les transporteurs (frais par défaut HT, commission contre-remboursement, modèle d'URL de suivi) et l'article « Frais de livraison » ajouté sur les factures se règlent dans **Livraisons › Transporteurs** (bouton **Paramètres de livraison** pour l'article), avec le droit « Gérer les expéditions et transporteurs ». Détail dans [livraisons.md](livraisons.md).

On y rattache aussi les réglages personnels disponibles partout (langue, thème) et la **recherche globale**.

## 2. Concepts clés

- **Mentions légales** : Raison sociale, ICE (15 chiffres), Identifiant fiscal (IF), Registre de commerce (RC), Patente, CNSS. Obligatoires au Maroc sur les factures.
- **Préfixe des codes-barres internes** : un nombre de 20 à 29 utilisé pour fabriquer les codes-barres des articles qui n'en ont pas.
- **Taux de TVA** : un code, un nom et un pourcentage. Un seul taux est **Par défaut** (proposé pour les nouveaux produits). Taux fournis : 20 % (par défaut), 14 %, 10 %, 7 %, 0 %.
- **Condition de paiement** : un nombre de **Jours** et l'option **Fin de mois** ; elle calcule l'échéance des factures. Conditions fournies : Comptant, 30 jours, 60 jours, 30 jours fin de mois.
- **Séquence (numérotation)** : un compteur par type de document et par année, au format `PRÉFIXE-ANNÉE-NUMÉRO` (ex. `FA-2026-00007`). Le compteur ne recule jamais.
- **Utilisateur** : une personne qui se connecte avec son e-mail. Il a une langue préférée et un ou plusieurs rôles.
- **Rôle** : un ensemble de **permissions** (ex. « Encaisser », « Valider une réception »). Le rôle **Administrator** a toutes les permissions et ne peut pas être modifié.
- **Journal d'activité** : la liste horodatée de toutes les actions (créations, modifications avec valeur avant → après, suppressions, validations, paiements, annulations, ouverture et clôture de caisse, changements de numérotation, de rôles et de permissions), en phrases lisibles. Il ne se modifie ni ne se supprime.

## 3. Procédures pas à pas

### 3.1 Renseigner la société
1. Menu **Paramètres › Société**.
2. Bloc **Identité légale** : **Raison sociale** (obligatoire), **Nom commercial**, **ICE**, **Identifiant fiscal (IF)**, **Registre de commerce (RC)**, **Patente**, **CNSS**, **Capital social (MAD)** (facultatif, imprimé « Capital : 100 000,00 MAD » dans le pied de page des documents).
3. Bloc **Coordonnées et banque** : **Adresse**, **Ville**, **Téléphone**, **E-mail**, **Site web**, **Banque**, **RIB**, **Préfixe des codes-barres internes (20 à 29)**.
4. Cliquez **Enregistrer**.
5. Bloc **Identité visuelle** : un emplacement par usage, chacun avec un aperçu, la taille recommandée et ce qui s'affiche s'il reste vide (badge **Repli**). Boutons **Ajouter**, **Remplacer**, **Supprimer** ; chaque logo est enregistré tout de suite (sans **Enregistrer**).

| Emplacement | Où il s'affiche | Si vide |
|---|---|---|
| **Logo principal (horizontal)** | En-tête du site vitrine, barre du haut de l'application, e-mails | Nom de la société en texte |
| **Logo vertical / carré** | Page de connexion, en-tête des documents PDF | Logo principal |
| **Logo pour fond sombre** | Mode sombre (site et application), pied de page du site | Logo principal |
| **Symbole / mini-logo** | Menu latéral replié, en-tête sur téléphone, filigrane léger des PDF | Première lettre du nom |
| **Logo monochrome** | Tickets de caisse 80 / 58 mm, impression noir et blanc | Logo principal (imprimé en gris par l'imprimante thermique) |
| **Favicon** | Onglet du navigateur | Symbole |
| **Icône d'application 180 px** et **512 px** | Raccourci sur l'écran d'accueil du téléphone | L'autre icône, sinon le symbole |

Formats acceptés : PNG, JPG ou WEBP (ICO seulement pour le favicon), 1 Mo maximum (256 Ko pour le favicon et l'icône 180 px). Le SVG est refusé pour des raisons de sécurité.

6. Carte **Palette de couleurs de l'ERP** : cliquez la palette de la société (**Vert médical** par défaut), cochez ou non **Laisser chaque utilisateur choisir sa palette**, puis **Enregistrer la palette**. Le site public garde la **Couleur principale**. Voir [Apparence](apparence.md).

Sans le droit « Modifier les paramètres », la page est en lecture seule.

### 3.1 bis Régler la comptabilité et la conformité
1. Menu **Paramètres → Comptabilité et conformité**.
2. Onglet **Conformité** : droit de timbre, **Délai par défaut (jours)**, **Tranches de la balance âgée (jours)**, amende indicative, **Régime de TVA**, **Déduction au mois du paiement** → **Enregistrer**.
3. Onglet **Comptes comptables** : comptes du plan CGNC utilisés par les exports (**Valeurs par défaut** pour revenir aux comptes proposés) → **Enregistrer**.
4. Onglet **Clôture de période** : **Clôturer** / **Rouvrir** (voir [comptabilite.md](comptabilite.md) §3.9 et §3.10).

Toutes les valeurs proposées (taux 0,25 %, 60 jours, tranches 30/60/90, taux de l'amende, comptes) sont **à valider par le comptable**.

### 3.1 ter Régler l'envoi des e-mails
1. Menu **Paramètres → E-mail**.
2. Onglet **Serveur SMTP** : **Serveur SMTP**, **Port**, **Sécurité**, **Identifiant**, **Mot de passe**, **Nom de l'expéditeur**, **Adresse de l'expéditeur**, **Adresse de réponse** → **Enregistrer**.
3. **Envoyer un e-mail de test** → votre adresse → **Envoyer le test**. Une fois le test reçu, cochez **Activer l'envoi d'e-mails** → **Enregistrer**.
4. Onglet **Modèles** : objet et message de chaque document et de chaque niveau de relance, en **Français** et en **Arabe** (**Rétablir le modèle par défaut** pour revenir au texte d'origine).
5. Onglet **Niveaux de relance** : **Jours après l'échéance, par niveau** (par défaut `0, 15, 30`) → **Enregistrer**.

L'envoi est **désactivé** à l'installation : aucun e-mail ne part tant que la case n'est pas cochée. Le mot de passe est enregistré chiffré et n'est jamais réaffiché. Les délais de relance sont **à valider par le comptable** et la direction. Détails : [emails-relances.md](emails-relances.md).

### 3.2 Gérer les taux de TVA
1. Menu **Paramètres › TVA et conditions** (page « TVA, conditions et numérotation »), onglet **TVA**.
2. Cliquez **Ajouter**, ou l'icône crayon sur un taux existant.
3. Dans la fenêtre **Taux de TVA** : **Code** (ex. `TVA7`), **Taux** (0 à 100), **Nom**, **Par défaut**, **Actif**.
4. Enregistrez. Cocher **Par défaut** retire automatiquement ce rôle à l'ancien taux.
5. Pour ne plus proposer un taux sans le supprimer, décochez **Actif**.

### 3.3 Gérer les conditions de paiement
1. Même page, onglet **Conditions de paiement**.
2. **Ajouter** : **Nom** (ex. « 45 jours »), **Jours** (0 à 365), **Fin de mois**.
3. Enregistrez. La condition s'affecte ensuite à chaque client sur sa fiche (voir [tiers.md](tiers.md)).

### 3.4 Personnaliser la numérotation
1. Même page, onglet **Numérotation**. Chaque ligne indique le **Document**, l'**Année** et le **Prochain numéro**.
2. Cliquez l'icône crayon. Modifiez le **Préfixe** (majuscules et chiffres, 10 caractères maximum) et le **Nombre de chiffres** (3 à 10).
3. Enregistrez. Une séquence n'apparaît qu'après le premier document de ce type dans l'année.

### 3.5 Créer un utilisateur
1. Menu **Paramètres › Utilisateurs et rôles**, onglet **Utilisateurs**.
2. Cliquez **Ajouter** (fenêtre **Nouvel utilisateur**).
3. Saisissez **E-mail**, **Nom**, **Mot de passe** (8 caractères minimum, une majuscule, un chiffre ; l'icône en forme d'œil au bout du champ affiche ou masque ce que vous tapez), **Langue**, et cochez un ou plusieurs **Rôles**.
4. Enregistrez. Communiquez le mot de passe à la personne de vive voix.

Pour modifier : icône crayon (l'e-mail ne se modifie pas ; décochez **Actif** pour bloquer l'accès sans supprimer l'historique). Pour un mot de passe oublié : icône clé **Réinitialiser le mot de passe**.

### 3.6 Créer ou modifier un rôle
1. Même page, onglet **Rôles**. La colonne **Permissions** indique le nombre de droits (ou **Toutes** pour l'administrateur) et **Utilisateurs** le nombre de personnes.
2. Cliquez **Ajouter** (fenêtre **Nouveau rôle**) ou l'icône crayon.
3. Saisissez le **Nom**, puis cochez les permissions, regroupées par module (Paramètres, Utilisateurs, Audit, Catalogue, Tiers, Stock, Achats, Ventes, Paiements, Caisse, Tableau de bord, Livraisons, Comptabilité, E-mail).
4. Enregistrez. Les utilisateurs concernés reçoivent leurs nouveaux droits ; le menu n'affiche que les écrans autorisés.

### 3.7 Consulter le journal d'activité
1. Menu **Paramètres › Journal d'activité**.
2. Filtrez par utilisateur, module, type d'action, document ou numéro et période (**Du** / **Au**).
3. Chaque action se lit comme une phrase (« Karim (Magasinier) a validé la réception BR-2026-00008 : … ») ; **Détails** déplie les valeurs avant → après et les lignes.
4. Détail complet, exemples et export Excel : [Journal d'activité](journal-activite.md).

### 3.8 Changer la langue et le thème
- **Langue** : icône de traduction dans la barre du haut → **Français**, **العربية** ou **English** (la langue active est en gras). En arabe, l'écran passe de droite à gauche.
- **Thème** : clair par défaut. Un clic sur l'icône lune passe en sombre, un clic sur l'icône soleil revient en clair. Le choix est mémorisé pour votre compte.
- **Sons du scan** : menu du compte (initiales en haut à droite) → « Sons du scan : activés » / « Sons du scan : coupés ». Un clic coupe ou rétablit les bips de lecture (réception, préparation, inventaire, caisse…). Le choix est mémorisé sur cet appareil (tablette, poste) ; la vibration d'erreur des téléphones reste active.

### 3.9 Utiliser la recherche globale
1. Cliquez la zone « Produit, SKU, code-barres, client, document… » en haut de l'écran, ou appuyez sur **Ctrl+K** (⌘+K sur Mac).
2. Tapez ou scannez : un code-barres ou un SKU exact sort en premier, puis les produits par nom, les clients et fournisseurs, les documents par numéro (ex. `FA-2026-00005`) et les **Écrans** du menu.
3. Seuls les résultats autorisés par vos droits s'affichent.

## 4. Règles métier et calculs

### 4.1 TVA sur une facture
La TVA se calcule ligne par ligne selon le taux du produit, puis s'additionne.

**Exemple.** Facture pour Clinique Atlas :

| Ligne | HT | Taux | TVA |
|---|---|---|---|
| 10 boîtes de gants nitrile × 45,00 | 450,00 MAD | 20 % | 90,00 MAD |
| 2 cartons de compresses stériles × 60,00 | 120,00 MAD | 7 % | 8,40 MAD |
| **Total** | **570,00 MAD** | | **98,40 MAD** |

Total TTC = 570,00 + 98,40 = **668,40 MAD**.

### 4.2 Échéance selon la condition de paiement
Échéance = date de facture + Jours ; avec **Fin de mois**, on va ensuite au dernier jour du mois obtenu.

**Exemple.** Facture du 12/11/2026 :
- **Comptant** (0 jour) → 12/11/2026 ;
- **30 jours** → 12/12/2026 ;
- **30 jours fin de mois** → 12/12/2026 → **31/12/2026**.

**Sans condition de paiement** sur la fiche du tiers, l'échéance = date de facture + **Délai par défaut** (60 jours, loi 69-21, à valider par le comptable) : facture du 12/11/2026 → **11/01/2027**. Toute facture émise a donc une échéance.

Une facture dont l'échéance est dépassée apparaît avec le filtre « En retard uniquement » dans **Ventes › Factures**.

### 4.3 Numérotation
Exemple : séquence des factures 2026, préfixe `FA`, prochain numéro 7, nombre de chiffres 5 → prochaine facture **FA-2026-00007**. Passer le nombre de chiffres à 6 donne `FA-2026-000007`. Chaque année repart à 1 avec une nouvelle séquence. Le numéro légal d'une facture est attribué à l'émission, jamais au brouillon.

Préfixes fournis : `FA` (facture), `FF` (facture fournisseur), `ENC` (encaissement), `DEC` (décaissement), `CS` (session de caisse), etc.

- Avoir fournisseur — `AVF` (ex. `AVF-2026-00001`).

### 4.4 Règles de contrôle
- ICE : exactement 15 chiffres. Préfixe des codes-barres internes : 20 à 29. E-mail au bon format.
- Un utilisateur ne peut pas se désactiver lui-même.
- Le rôle administrateur ne peut être ni modifié ni supprimé.
- Un rôle encore attribué à des utilisateurs ne peut pas être supprimé.
- Deux utilisateurs ne peuvent pas avoir le même e-mail.

## 5. Statuts et transitions

- **Utilisateur** : **Actif** ↔ **Inactif** (case **Actif**). Un utilisateur inactif ne peut plus se connecter ; son historique reste dans le journal.
- **Taux de TVA** : **Actif** ↔ **Inactif** ; un seul **Par défaut**.
- **Séquence** : le compteur avance à chaque document ; il ne recule jamais, même si vous supprimez un brouillon.

## 6. Permissions

| Permission (libellé à l'écran) | Ce qu'elle permet |
|---|---|
| Voir les paramètres | Voir **Société** et **TVA et conditions** |
| Modifier les paramètres | Modifier la société, les taux, les conditions, la numérotation |
| Voir les utilisateurs | Voir **Utilisateurs et rôles** |
| Gérer les utilisateurs | Créer, modifier, désactiver un utilisateur, réinitialiser son mot de passe |
| Gérer les rôles | Créer, modifier, supprimer un rôle |
| Voir le journal d'activité | Accéder au **Journal d'activité** |
| Rouvrir une période clôturée | **Rouvrir** une période dans **Comptabilité et conformité** (motif obligatoire, administrateur uniquement) |

Rôles de démonstration : seul l'**Administrateur** a ces permissions. Les rôles Magasinier, Responsable stock, Commercial, Acheteur et Caissier n'ont pas accès au menu Paramètres ; le Comptable peut le consulter sans le modifier.

Permissions ajoutées dans les autres modules (à cocher dans **Paramètres › Utilisateurs et rôles**, onglet **Rôles**) :

| Permission | Module | Ce qu'elle permet | Rôles de démonstration |
|---|---|---|---|
| Valider un ajustement | Stock | Valider un ajustement préparé en brouillon | Responsable stock, Administrateur |
| Préparer des avoirs | Ventes | Créer un avoir client en brouillon (**Créer un avoir**) | Commercial, Comptable, Administrateur |
| Émettre et imputer des avoirs | Ventes | **Émettre l'avoir**, **Imputer** le crédit client | Comptable, Administrateur |
| Déroger au plafond de crédit | Ventes | **Valider avec dérogation** quand le plafond de crédit est dépassé | Administrateur |
| Voir et exporter les états comptables | Comptabilité | Menu **Comptabilité** (journaux, TVA, balance âgée, retards, droit de timbre) | Comptable, Administrateur |
| Clôturer une période | Comptabilité | **Clôturer** dans l'onglet **Clôture de période** | Comptable, Administrateur |
| Envoyer des documents par e-mail | E-mail | **Envoyer par e-mail** sur devis, factures, avoirs, relevés et commandes fournisseur (avec le droit de voir le document) | Commercial, Acheteur, Comptable, Administrateur |
| Relancer les clients (factures échues) | Ventes | Menu **Ventes → Relances**, onglet **Relances** du client | Commercial, Comptable, Administrateur |
| Voir les livraisons | Livraisons | Menu **Livraisons** (expéditions, tournées, remises des fonds, transporteurs) et bloc **Livraisons** du tableau de bord | Commercial, Magasinier, Caissier, Comptable, Administrateur |
| Gérer les expéditions et transporteurs | Livraisons | Créer et faire avancer les expéditions, ordonner les tournées, gérer les transporteurs et les **Paramètres de livraison** | Commercial, Magasinier, Administrateur |
| Livrer (ma tournée) | Livraisons | Écran **Ma tournée** : démarrer, confirmer la livraison, signaler un échec sur ses propres expéditions | Livreur |
| Gérer les remises des fonds | Livraisons | Créer, enregistrer et annuler une remise des fonds ; **Valider la remise** demande aussi « Encaisser » | Caissier, Comptable, Administrateur |

Rôle de démonstration **Responsable stock** (utilisateur « Responsable stock Démo », stock@demo.ma) : Tableau de bord ; Catalogue (voir, imprimer les étiquettes) ; Voir les tiers ; Stock (voir, ajuster, valider un ajustement, transférer, compter, valider un inventaire, voir la valorisation, rappel de lot) ; Achats (voir, réceptionner, valider une réception) ; Ventes (voir, livrer). Le **Magasinier** a désormais aussi « Valider une réception ». Rôle de démonstration **Livreur** (utilisateur « Livreur Démo », livreur@demo.ma) : uniquement « Livrer (ma tournée) » ; il ne voit que le menu **Livraisons › Ma tournée** et ses propres expéditions. La langue, le thème et la recherche globale sont accessibles à tous.

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| Vérifiez les champs en rouge. | ICE qui n'a pas 15 chiffres, préfixe hors 20 à 29, e-mail invalide, raison sociale vide, préfixe de séquence avec minuscules. | Corrigez le champ signalé. |
| Ce format de fichier n'est pas accepté ici. | Fichier SVG, document Word, fichier renommé (l'application vérifie le vrai contenu, pas l'extension) ou ICO ailleurs que pour le favicon. | Exportez le logo en PNG (fond transparent) ou JPG. |
| Fichier trop lourd. | Image au-delà de la limite de l'emplacement. | Réduisez l'image (ex. 480 × 120 px pour le logo principal). |
| Cet e-mail est déjà utilisé. | Un autre utilisateur a cet e-mail. | Utilisez un autre e-mail ou réactivez l'ancien compte. |
| Mot de passe trop faible (8 caractères minimum, dont une majuscule et un chiffre). | Mot de passe non conforme. | Ex. `Atlas2026` (exemple fictif). |
| Trop de tentatives échouées. Réessayez dans 15 minutes. | 5 mots de passe erronés de suite sur le même compte, ou 5 échecs depuis le même poste (adresse IP), tous comptes confondus. | Patientez 15 minutes. Un administrateur peut aussi réinitialiser le mot de passe de l'utilisateur ; le blocage par poste se lève seul. |
| Vous ne pouvez pas désactiver votre propre compte. | Décocher **Actif** sur son propre compte. | Demandez à un autre administrateur. |
| Le rôle administrateur ne peut pas être modifié. | Modification ou suppression du rôle Administrator. | Créez un autre rôle avec les droits souhaités. |
| Retirez d'abord ce rôle de ses utilisateurs. | Suppression d'un rôle encore attribué. | Modifiez les utilisateurs concernés, puis supprimez le rôle. |
| Modifié entre-temps par quelqu'un d'autre. Rechargez la page. | Deux personnes modifient la même fiche. | Rechargez et refaites la modification. |
| Vous n'avez pas accès à cette page. | Permission manquante. | Demandez le droit à l'administrateur. |
| L'e-mail de test n'a pas pu être envoyé : … | Paramètres SMTP erronés ou port bloqué. | Vérifiez serveur, port, sécurité, identifiant et mot de passe avec votre hébergeur de messagerie. |
| Le mot de passe SMTP enregistré ne peut plus être déchiffré : saisissez-le à nouveau. | Clés de chiffrement perdues lors d'une réinstallation. | Retapez le **Mot de passe** dans **Paramètres → E-mail** et **Enregistrer**. |

## 8. Liens avec les autres modules

- [Catalogue](catalogue.md) : taux de TVA des produits, préfixe des codes-barres internes.
- [Tiers](tiers.md) : condition de paiement de chaque client.
- [Ventes](ventes.md) : TVA et échéance des factures, numérotation des devis, commandes, livraisons, factures, avoirs.
- [Achats et réception](achats-reception.md) : numérotation des commandes, réceptions et factures fournisseur.
- [Paiements et sessions de caisse](tresorerie-paiements.md) et [Vente comptoir](caisse-comptoir.md) : droits de caisse, nom de la société sur le ticket, audit des paiements et des clôtures.
- [Stock](stock.md) et [Tableau de bord](tableau-de-bord.md) : droits « Voir la valorisation du stock », « Voir le tableau de bord ».
- [Comptabilité et conformité](comptabilite.md) : droit de timbre, échéances 69-21, TVA, comptes, clôture.
- [E-mails et relances](emails-relances.md) : serveur d'envoi, modèles, niveaux de relance.
- [Livraisons](livraisons.md) : transporteurs, article « Frais de livraison », droits des livraisons et rôle Livreur.
- Rôles : [administrateur](../roles/administrateur.md), [comptable](../roles/comptable.md), [livreur](../roles/livreur.md).

## 9. FAQ

**J'ai changé de logo : les anciennes factures vont-elles changer ?**
Non. Un document validé (facture, avoir, BL, devis, commande, réception, ticket) est figé en PDF au moment de sa validation et toujours réimprimé à l'identique. Seuls les brouillons et les nouveaux documents prennent le nouveau logo.

**Pourquoi l'ICE n'apparaît-il pas sur notre site vitrine ?**
Par défaut, l'ICE, le RC et l'IF restent confidentiels sur le site public. Pour les afficher : **Paramètres › Site vitrine**, cochez **Afficher les mentions légales sur le site**. Les documents PDF, eux, les impriment toujours à partir de **Paramètres › Société** (un champ vide n'imprime rien).

**Comment donner au magasinier le droit de valider un inventaire ?**
**Paramètres › Utilisateurs et rôles**, onglet **Rôles**, modifiez son rôle et cochez « Valider un inventaire » dans le module Stock. Vous pouvez aussi lui attribuer en plus le rôle **Responsable stock**, qui valide inventaires et ajustements.

**Qui peut forcer une commande au-delà du plafond de crédit ?**
Seuls les utilisateurs ayant « Déroger au plafond de crédit » (l'Administrateur dans la démonstration). Réservez ce droit à la direction : chaque dérogation est inscrite au journal d'activité avec son motif.

**Comment activer l'envoi des factures par e-mail ?**
**Paramètres → E-mail** : renseignez le serveur SMTP fourni par votre hébergeur (ex. port 587, **STARTTLS**), l'**Adresse de l'expéditeur**, **Enregistrer**, faites **Envoyer un e-mail de test**, puis cochez **Activer l'envoi d'e-mails** et **Enregistrer**. Donnez ensuite le droit « Envoyer des documents par e-mail » aux rôles concernés.

**Pourquoi un collègue ne voit-il pas un menu ?**
Le menu n'affiche que les écrans autorisés par ses rôles. Ajoutez la permission « Voir… » correspondante.

**Puis-je remettre la numérotation des factures à zéro ?**
Non. Le compteur ne recule jamais, pour garantir une numérotation légale continue. Vous pouvez changer le préfixe et le nombre de chiffres.

**Un employé quitte l'entreprise.**
Décochez **Actif** sur son compte : il ne peut plus se connecter, et ses actions restent dans le journal d'activité.

**Comment savoir qui a annulé un paiement ?**
**Paramètres › Journal d'activité** : l'action d'annulation indique l'utilisateur, la date et le motif dans **Détails**.

**Quels sont les rôles de démonstration ?**
Administrateur, Magasinier, Responsable stock, Commercial, Acheteur, Caissier, Comptable et Livreur (noms affichés dans la langue de l'interface). Vous pouvez créer vos propres rôles.

**Où régler les frais de livraison facturés aux clients ?**
Pas dans **Paramètres** : dans **Livraisons › Transporteurs**. Chaque transporteur a ses **Frais par défaut HT** (ex. 40,00 MAD) ; le bouton **Paramètres de livraison** choisit l'article « Frais de livraison » ajouté sur la facture quand **Facturer les frais au client** est coché. Avec une TVA de 20 % sur cet article, le client paie 40,00 + 8,00 = **48,00 MAD TTC**. Taux de TVA de l'article à valider par le comptable.
