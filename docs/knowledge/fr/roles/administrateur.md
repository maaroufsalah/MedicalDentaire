---
module: role-administrateur
titre: Guide de l'administrateur
rôles: [administrateur]
mots-clés: [comptabilité et conformité, rouvrir une période, clôture de période, droit de timbre, comptes comptables, administrateur, paramètres, société, utilisateurs, rôles, permissions, TVA, numérotation, audit, journal d'activité, historique, mise en route, déroger au plafond de crédit, plafond de crédit, valider avec dérogation, responsable stock, valider un ajustement, e-mail, SMTP, activer l'envoi d'e-mails, livraisons, transporteurs, livreur, frais de livraison, paramètres de livraison, e-mail de test, modèles d'e-mail, niveaux de relance]
langue: fr
mis_à_jour: 2026-12-04
---

# Guide de l'administrateur

## Mon rôle
L'administrateur met le logiciel en route et le garde en ordre : informations de la société, TVA, utilisateurs, rôles et contrôle du journal d'activité. Dans le logiciel, le rôle s'appelle **Administrator**.

## Ce que je peux faire
- Le rôle **Administrator** a **toutes les permissions**, y compris celles ajoutées plus tard. Tous les menus sont visibles.
- Ce rôle est protégé : il ne peut être ni modifié ni supprimé (message « Le rôle administrateur ne peut pas être modifié. »).
- Je suis le seul, par défaut, à pouvoir : modifier les paramètres, gérer les utilisateurs et les rôles, gérer les entrepôts, gérer les prix, importer des produits, faire une réception sans commande, gérer les caisses, **déroger au plafond de crédit** d'un client (« Déroger au plafond de crédit ») et **rouvrir une période comptable clôturée** (« Rouvrir une période clôturée »).
- Je partage avec d'autres rôles : la validation des inventaires et des ajustements (avec le **Responsable stock**), l'émission et l'imputation des avoirs clients (avec le **Comptable**), le journal d'activité et la valorisation du stock (avec le Comptable).

## Ma première journée
1. **Se connecter** : saisir l'**Adresse e-mail** et le **Mot de passe**, puis **Se connecter**.
2. **Renseigner la société** : Paramètres → Société. Compléter la **Raison sociale**, le **Nom commercial**, l'**ICE**, l'**Identifiant fiscal (IF)**, le **Registre de commerce (RC)**, la **Patente**, la **CNSS**, l'adresse, la **Banque** et le **RIB**. Ces mentions sont imprimées sur tous les documents. **Enregistrer**.
3. **Vérifier la TVA et les conditions** : Paramètres → TVA et conditions. Onglet **TVA** : les taux 20 % (par défaut), 14 %, 10 %, 7 % et 0 % sont prêts. Onglet **Conditions de paiement** : Comptant, 30 jours, 60 jours, 30 jours fin de mois. Onglet **Numérotation** : ajuster si besoin le **Préfixe** et le **Nombre de chiffres** de chaque type de document.
4. **Créer les entrepôts et emplacements** : Stock → Entrepôts → **Nouvel entrepôt**, puis ajouter les emplacements (stockage, réception, quarantaine, expédition).
5. **Renseigner les plafonds de crédit** des clients à risque : Tiers → Clients → ouvrir le client → **Plafond de crédit** (0 = aucun plafond).
6. **Créer les rôles** : Paramètres → Utilisateurs et rôles → onglet **Rôles** → **Ajouter**. Donner un nom (par exemple « Comptable ») et cocher les **Permissions**. Les rôles de démonstration **Magasinier**, **Responsable stock**, **Acheteur**, **Commercial**, **Caissier**, **Comptable** et **Livreur** peuvent servir de modèles. Le **Responsable stock** (utilisateur de démonstration stock@demo.ma) valide les inventaires et les ajustements préparés par l'équipe du magasin.
7. **Créer les utilisateurs** : onglet **Utilisateurs** → **Ajouter**. Saisir nom, **E-mail**, **Mot de passe** (8 caractères minimum, une majuscule, un chiffre), **Langue** et **Rôles**.
8. **Régler la conformité avec le comptable** : Paramètres → Comptabilité et conformité. Onglet **Conformité** (droit de timbre, délai par défaut de 60 jours, tranches de la balance âgée, **Régime de TVA**) et onglet **Comptes comptables**, puis **Enregistrer**. Ces valeurs sont **à valider par le comptable**.
9. **Créer une caisse** si l'entreprise vend au comptoir : Caisse et paiements → Sessions de caisse → **Nouvelle caisse**.
10. **Activer l'envoi d'e-mails** : Paramètres → E-mail → onglet **Serveur SMTP** : **Serveur SMTP** (ex. `smtp.exemple.ma`), **Port** 587, **Sécurité** STARTTLS, **Identifiant**, **Mot de passe**, **Adresse de l'expéditeur** → **Enregistrer** → **Envoyer un e-mail de test** → une fois reçu, cocher **Activer l'envoi d'e-mails** → **Enregistrer**. Relire les onglets **Modèles** (FR/AR) et **Niveaux de relance** (0 / 15 / 30 jours par défaut, à valider avec le comptable). L'envoi est désactivé à l'installation.

11. **Préparer les livraisons** (si l'entreprise livre ses clients) : Livraisons → Transporteurs → **Nouveau transporteur** (**Frais par défaut HT**, **Commission contre-remboursement** : **% du montant**, **Montant fixe**, **Minimum**) ; bouton **Paramètres de livraison** pour choisir l'article « Frais de livraison » ajouté aux factures ; créer chaque livreur comme utilisateur avec le rôle **Livreur** (il ne verra que **Ma tournée**).

12. **Préparer le site vitrine** : Paramètres → Société → carte **Identité visuelle et secteur** (**Secteur d'activité**, **Couleur principale**, **Icône d'onglet (favicon)**, logo) → **Enregistrer** ; puis Paramètres → **Site vitrine** : relire chaque onglet (textes **Français** et **Arabe**), remplacer les chiffres clés indicatifs par les vôtres, ajouter de vraies photos, contrôler avec **Aperçu**, puis **Enregistrer**. Voir [Site vitrine](../modules/site-vitrine.md).

13. **Choisir les couleurs de l'application** (facultatif) : Paramètres › Société → carte **Palette de couleurs de l'ERP** : palette de la société et option **Laisser chaque utilisateur choisir sa palette** → **Enregistrer la palette**. Chacun peut ensuite choisir sa palette avec l'icône palette ou avatar → **Apparence**. Voir [Apparence](../modules/apparence.md).

## Mes tâches quotidiennes
- Contrôler le **Journal d'activité** (Paramètres → Journal d'activité). Chaque ligne est une phrase : « Karim (Magasinier) a validé la réception BR-2026-00008 : 75 Boîte de Gants nitrile M, lot L123 », « Sara (Commercial) a modifié « Prix de vente » de Gants nitrile M : 60,00 MAD → 55,00 MAD ». Filtrer par **Tous les utilisateurs**, **Tous les modules**, **Tous les types d'action** (Création, Modification, Suppression, Validation / statut, Autre action), **Document ou numéro**, **Du** / **Au** ; cliquer la phrase pour ouvrir le document ; **Exporter Excel** pour garder une trace. À regarder en priorité : réceptions sans commande, annulations, modifications de prix, dérogations au plafond de crédit, changements de rôles et de permissions.
- Pour l'histoire d'un seul document ou d'une seule fiche : ouvrir la fiche puis **Afficher l'historique** en bas de page (onglet **Historique** pour un client). Voir [Journal d'activité](../modules/journal-activite.md).
- En l'absence du responsable stock : valider les **inventaires** (Stock → Inventaires → ouvrir l'inventaire → **Valider**) et les **ajustements** en attente (Stock → Ajustements → ouvrir l'ajustement → **Valider**).
- En l'absence du comptable : émettre les **avoirs** préparés par les commerciaux (Ventes → Avoirs → ouvrir l'avoir → **Émettre l'avoir**).
- **Dérogation au plafond de crédit** : quand la fenêtre « Plafond de crédit dépassé » s'affiche (commande, bon de livraison ou facture), vérifier **Encours**, **Montant de l'opération**, **Encours après opération** et **Plafond**, saisir le **Motif de la dérogation** puis **Valider avec dérogation**. Exemple : Cabinet Dr Benali, plafond 20 000,00 MAD, encours 13 500,00 MAD, commande de 8 000,00 MAD → 21 500,00 MAD ; motif « Règlement promis le 15 ». La commande affiche « Dérogation au plafond de crédit : … ».
- **Rouvrir une période** : Paramètres → Comptabilité et conformité → onglet **Clôture de période** → **Rouvrir**, choisir **Rouvrir à partir du** et saisir le **Motif** (obligatoire). Exemple : clôturé jusqu'au 30/11/2026, rouvrir à partir du 01/11/2026 → la clôture revient au 31/10/2026. La réouverture est tracée ; pensez à **Clôturer** de nouveau après correction.
- Surveiller les e-mails en **Échec** (bloc **E-mails envoyés** des documents, onglet **Relances** des clients) : le message du serveur s'affiche sous le statut.
- Surveiller le bloc **Livraisons** du tableau de bord : **En retard**, **En échec** et **Fonds à remettre** (argent encaissé par les livreurs et transporteurs, pas encore remis). Exemple : **Fonds à remettre** 1 710,00 MAD sur 2 expéditions → demander au caissier ou au comptable de faire la remise (Livraisons → Remises des fonds).
- Réinitialiser un mot de passe oublié : Utilisateurs et rôles → ligne de l'utilisateur → **Réinitialiser le mot de passe**.

## Pièges fréquents
- **Un utilisateur ne voit pas un menu** : son rôle n'a pas la permission correspondante. Le menu se limite à ce que le rôle autorise.
- **« Retirez d'abord ce rôle de ses utilisateurs. »** : un rôle encore attribué ne peut pas être supprimé.
- **« Vous ne pouvez pas désactiver votre propre compte. »** : passer par un autre administrateur.
- **Numérotation** : le compteur ne recule jamais. Ne pas modifier le préfixe en cours d'année sans raison.
- **Réouverture de période** : chaque réouverture change des chiffres déjà déclarés ; ne rouvrir qu'à la demande du comptable.
- **Mot de passe SMTP** : il n'est jamais réaffiché ; « Le mot de passe SMTP enregistré ne peut plus être déchiffré » après une réinstallation du serveur → le retaper dans Paramètres → E-mail.
- **Garder au moins deux administrateurs** pour ne jamais être bloqué.
- **Corriger une erreur dans le journal d'activité** : impossible, le journal ne se modifie ni ne se supprime (même pour un administrateur). On corrige le document lui-même ; la correction apparaît à son tour dans le journal.
- **« Choisissez l'article « Frais de livraison » dans les paramètres de livraison »** : à la facturation des frais d'une expédition, l'article n'est pas choisi → Livraisons → Transporteurs → **Paramètres de livraison**.
- **Un livreur voit des menus en trop** : ne lui donner que le rôle **Livreur** (droit « Livrer (ma tournée) »).
- **Déroger au plafond de crédit** : ne pas donner ce droit largement ; chaque dérogation est tracée avec son motif. Une commande confirmée avec dérogation n'est plus contrôlée à la livraison ni à la facturation.
- **Ajustement « En attente de validation par le responsable stock. »** : un ajustement préparé n'a aucun effet tant qu'il n'est pas validé ; vérifier qu'un responsable stock est bien désigné.

## Pour aller plus loin
- [Paramètres](../modules/parametres.md)
- [Journal d'activité](../modules/journal-activite.md)
- [Site vitrine](../modules/site-vitrine.md)
- [Comptabilité et conformité](../modules/comptabilite.md)
- [Stock](../modules/stock.md)
- [Ventes](../modules/ventes.md) (plafond de crédit, avoirs)
- [Guide du responsable stock](responsable-stock.md)
- [E-mails et relances](../modules/emails-relances.md)
- [Catalogue](../modules/catalogue.md)
- [Caisse et comptoir](../modules/caisse-comptoir.md)
- [Tableau de bord](../modules/tableau-de-bord.md)
- [Livraisons](../modules/livraisons.md)
