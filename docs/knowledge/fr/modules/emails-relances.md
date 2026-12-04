---
module: emails-relances
titre: E-mails et relances clients — envoyer un devis, une facture, un avoir, un relevé ou un bon de commande par e-mail ; relancer les factures échues
rôles: [administrateur, commercial, comptable, acheteur]
mots-clés: [e-mail, mail, envoyer par e-mail, SMTP, serveur d'envoi, STARTTLS, SSL, mot de passe SMTP, expéditeur, adresse de réponse, e-mail de test, modèle, modèle d'e-mail, variables, {client}, {numero}, {montant}, {echeance}, {societe}, pièce jointe, PDF, arabe, français, historique des e-mails, e-mails envoyés, en attente, envoyé, échec, relance, relances, relance client, niveau de relance, niveau suggéré, facture échue, retard, jours de retard, impayé, recouvrement, mise en demeure, loi 69-21, échéance, relevé de compte joint]
langue: fr
mis_à_jour: 2026-12-03
---

# E-mails et relances clients

## 1. À quoi il sert

Ce module envoie les documents par e-mail directement depuis l'application, avec le PDF en pièce jointe, et aide à relancer les clients dont les factures sont échues :
- **Envoyer par e-mail** un devis, une facture, un avoir, un relevé de compte client ou un bon de commande fournisseur ;
- garder l'**historique** des e-mails envoyés sur chaque document (date, destinataires, objet, statut, auteur) ;
- **Ventes → Relances** : voir les factures échues, le niveau de relance proposé, et envoyer une relance par client ;
- **Paramètres → E-mail** : le serveur d'envoi, les modèles de messages en français et en arabe, et les niveaux de relance.

Rien n'est envoyé automatiquement : chaque e-mail part parce qu'un utilisateur a cliqué **Envoyer**.

## 2. Concepts clés

- **Serveur SMTP** : le serveur de messagerie de l'entreprise qui expédie les e-mails (fourni par l'hébergeur de la messagerie). Il se règle une fois dans **Paramètres → E-mail**.
- **Envoi désactivé** : à l'installation, l'envoi est **désactivé**. Tant qu'il l'est, les boutons **Envoyer par e-mail** sont grisés avec le message « L'envoi d'e-mails est désactivé… ».
- **File d'envoi** : quand vous cliquez **Envoyer**, l'e-mail est mis en file d'envoi et part en arrière-plan dans les secondes qui suivent. Vous pouvez continuer à travailler tout de suite.
- **Statut d'un e-mail** : **En attente** (dans la file), **Envoyé** (accepté par le serveur), **Échec** (abandonné après plusieurs tentatives).
- **Modèle** : objet et message proposés pour chaque type de document et chaque niveau de relance, en français et en arabe. Les **variables** entre accolades sont remplacées à l'envoi.
- **Facture échue** : facture émise, pas entièrement payée, dont la date d'échéance (loi 69-21) est passée.
- **Niveau de relance** : 1 = rappel courtois, 2 = deuxième relance, 3 = dernière relance avant mise en demeure (jusqu'à 5 niveaux si vous les créez).
- **Niveau suggéré** : le niveau que l'application propose pour une facture, calculé à partir des jours de retard et de la dernière relance envoyée.

## 3. Procédures pas à pas

### 3.1 Régler le serveur d'envoi (administrateur)
1. Menu **Paramètres → E-mail**, onglet **Serveur SMTP**.
2. Bloc **Serveur** : **Serveur SMTP** (ex. `smtp.exemple.ma`), **Port** (587 en général), **Sécurité** (**STARTTLS** pour le port 587, **SSL/TLS** pour le port 465), **Identifiant** et **Mot de passe** fournis par votre hébergeur de messagerie.
3. Bloc **Expéditeur** : **Nom de l'expéditeur** (ex. « Medical Dentaire Distribution »), **Adresse de l'expéditeur** (ex. `ventes@exemple.ma`), **Adresse de réponse** si les réponses doivent arriver ailleurs.
4. Cliquez **Enregistrer**.
5. Cliquez **Envoyer un e-mail de test**, tapez votre adresse, puis **Envoyer le test**. Le test fonctionne même si l'envoi est encore désactivé.
6. Quand le test est reçu, cochez **Activer l'envoi d'e-mails** et cliquez **Enregistrer**.

Le mot de passe est enregistré chiffré et n'est jamais réaffiché : le champ reste vide (« Un mot de passe est enregistré (chiffré). Laissez vide pour le conserver. »). Pour le supprimer : **Effacer le mot de passe enregistré** puis **Enregistrer**.

### 3.2 Adapter les modèles de messages
1. **Paramètres → E-mail**, onglet **Modèles**.
2. Choisissez le **Modèle** (Devis, Facture, Avoir, Relevé de compte, Bon de commande, Relance niveau 1, 2, 3…), puis **Français** ou **Arabe**.
3. Modifiez l'**Objet** et le **Message**. Gardez les variables utiles, par exemple `{client}`, `{numero}`, `{montant}`, `{echeance}`, `{societe}`.
4. **Enregistrer**. Le badge passe à « Modèle personnalisé ». **Rétablir le modèle par défaut** revient au texte d'origine.

### 3.3 Envoyer un document par e-mail
1. Ouvrez le document : **Ventes → Devis**, **Ventes → Factures** (facture émise), **Ventes → Avoirs** (avoir émis), **Achats → Commandes fournisseur**, ou **Tiers → Clients → (client) → Relevé**.
2. Cliquez **Envoyer par e-mail**.
3. Choisissez la **Langue** (**Français** ou **Arabe**) : l'objet, le message et le PDF joint suivent cette langue.
4. Vérifiez **À** (prérempli avec l'e-mail du tiers ; cliquez un contact proposé pour l'ajouter), ajoutez une **Copie (Cc)** si besoin, relisez **Objet** et **Message**.
5. Cliquez **Envoyer**. Le message « E-mail mis en file d'envoi. » s'affiche ; le bloc **E-mails envoyés** apparaît en bas du document avec le statut **En attente**, puis **Envoyé**.

Pour le relevé, la période choisie à l'écran (**Du** / **Au**) est celle du PDF joint.

### 3.4 Relancer les clients
1. Menu **Ventes → Relances** (écran « Relances clients »).
2. Filtrez si besoin : recherche (client, code, n° de facture), **Retard minimum (jours)**, **À relancer uniquement** (seulement les factures qui ont un niveau suggéré).
3. Cochez les factures à relancer (case en tête de colonne = toute la page). Le total sélectionné s'affiche.
4. Cliquez **Envoyer les relances**.
5. Dans la fenêtre : **Langue**, **Niveau** (**Niveau suggéré** ou un niveau imposé à tous), **Joindre le relevé de compte (PDF)**.
6. Un bloc par client : vérifiez **À**, **Copie (Cc)**, **Objet**, **Message** (la liste des factures et le total dû sont déjà dans le texte).
7. Cliquez **Envoyer (n)** : un e-mail par client. La colonne **Dernière relance** de chaque facture se met à jour.

### 3.5 Voir les relances d'un client
**Tiers → Clients**, ouvrez le client, onglet **Relances** : date, destinataires, objet (niveau), statut, auteur et factures concernées. Les relances apparaissent aussi dans le bloc **E-mails envoyés** de chaque facture.

### 3.6 Changer les niveaux de relance
**Paramètres → E-mail**, onglet **Niveaux de relance** : **Jours après l'échéance, par niveau** (par défaut `0, 15, 30`), de 1 à 5 niveaux → **Enregistrer**. Un nouveau niveau reçoit un modèle par défaut à adapter dans l'onglet **Modèles**. Ces délais sont **à valider par le comptable** et la direction (politique de recouvrement).

## 4. Règles métier et calculs

### 4.1 Quelles factures apparaissent dans les relances
Une facture est listée quand elle est **émise** ou **partiellement payée**, que son **reste dû** est supérieur à 0 et que sa **date d'échéance** est passée (strictement avant aujourd'hui). Jours de retard = aujourd'hui − date d'échéance.

### 4.2 Calcul du niveau suggéré (exemple daté)
Règle : les niveaux montent **un par un**. Le niveau suivant (dernier niveau envoyé + 1) est proposé quand :
1. la facture a au moins le nombre de jours de retard de ce niveau (niveau 1 à « 0 jour » = dès le lendemain de l'échéance) ;
2. et, si une relance a déjà été envoyée, l'écart entre les deux niveaux s'est écoulé depuis cette relance.

Sinon la colonne **Niveau suggéré** affiche « Niveau suivant le … » (ou « Dernier niveau atteint »). Une relance **En attente** compte comme envoyée ; une relance en **Échec** ne compte pas.

Exemple avec les niveaux 0 / 15 / 30 (aujourd'hui : 03/12/2026) :
- Facture FA-2026-00041 de la **Clinique Atlas**, du 01/10/2026, échéance 31/10/2026, reste dû 12 450,00 MAD : **33 jours de retard**, jamais relancée → **Niveau 1** suggéré (dû depuis le 01/11/2026).
- Le 03/12/2026, le commercial envoie le niveau 1. Niveau 2 : au plus tôt le 15/11/2026 par l'échéance (31/10 + 15 j), mais aussi 15 jours après la relance (15 − 0) → le **18/12/2026**. Le niveau 3 n'est pas proposé directement, même si la facture a plus de 30 jours de retard.
- Le 18/12/2026, niveau 2 envoyé. Niveau 3 : 31/10 + 30 j = 30/11/2026, et 18/12 + 15 j (30 − 15) = **02/01/2027**.

### 4.3 Une relance par client
Les factures cochées d'un même client sont regroupées dans **un seul e-mail**. Exemple pour la **Clinique Atlas** : FA-2026-00041 (12 450,00 MAD, niveau 1 suggéré) et FA-2026-00052 (échéance 20/11/2026, reste 3 520,00 MAD, 13 jours, niveau 1) donnent un e-mail de **niveau 1** (le plus haut niveau suggéré parmi ses factures) et **Total dû : 15 970,00 MAD** (somme des restes dus). Si aucune facture du groupe n'a de niveau suggéré, le niveau proposé est le dernier envoyé + 1.

Une facture payée entre l'ouverture de la fenêtre et le clic sur **Envoyer** est retirée automatiquement de la relance.

### 4.4 Variables des modèles
| Variable | Remplacée par |
|---|---|
| `{client}` (`{fournisseur}` pour un bon de commande) | nom du tiers |
| `{numero}` | numéro du document (relance : numéros des factures) |
| `{date}` | date du document (relevé : date de fin) |
| `{montant}` | montant TTC (relevé : solde ; relance : total dû), ex. « 1 234,50 MAD » |
| `{echeance}` | échéance de la facture, validité du devis, date prévue du bon de commande (relance : plus ancienne échéance) |
| `{reste}` | reste dû de la facture |
| `{societe}` | nom de votre société (Paramètres → Société) |
| `{niveau}`, `{factures}`, `{total}`, `{jours}` | relances : niveau, une ligne par facture, total dû, plus grand retard en jours |

### 4.5 Envoi et nouvelles tentatives
L'e-mail part en arrière-plan. Si le serveur ne répond pas, l'application réessaie après 1, 5, 15 puis 60 minutes ; après 5 tentatives, le statut passe à **Échec** avec le message du serveur. Si l'envoi a été désactivé entre-temps, l'e-mail passe directement en **Échec**.

## 5. Statuts et transitions

- **E-mail** : **En attente** → **Envoyé** ; **En attente** → (nouvelles tentatives) → **Échec**. Un e-mail en échec n'est pas renvoyé tout seul : refaites **Envoyer par e-mail**.
- **Envoi** (paramètre) : **désactivé** (par défaut) ↔ **activé**.
- Envoyer un devis par e-mail ne change pas son statut : cliquez **Marquer comme envoyé** si vous suivez les réponses.

## 6. Permissions

| Permission (libellé à l'écran) | Ce qu'elle permet | Rôles de démonstration |
|---|---|---|
| Envoyer des documents par e-mail | Bouton **Envoyer par e-mail**, en plus du droit de voir le document (Ventes, Achats, ou Tiers + Paiements pour le relevé) | Commercial, Acheteur, Comptable, Administrateur |
| Relancer les clients (factures échues) | Menu **Ventes → Relances**, onglet **Relances** du client ; l'envoi demande aussi « Envoyer des documents par e-mail » | Commercial, Comptable, Administrateur |
| Voir les paramètres / Modifier les paramètres | Voir / modifier **Paramètres → E-mail** et envoyer l'e-mail de test | Administrateur (le Comptable voit sans modifier) |

Chaque envoi (document ou relance) et chaque modification des paramètres e-mail sont inscrits au **Journal d'activité**.

## 7. Erreurs fréquentes

| Message | Cause | Solution |
|---|---|---|
| L'envoi d'e-mails est désactivé (Paramètres → E-mail). | Envoi non activé. | Un administrateur coche **Activer l'envoi d'e-mails** après un test réussi. |
| Serveur SMTP ou adresse de l'expéditeur manquant (Paramètres → E-mail). | Paramètres incomplets. | Renseignez **Serveur SMTP** et **Adresse de l'expéditeur**. |
| L'e-mail de test n'a pas pu être envoyé : … | Serveur, port, sécurité, identifiant ou mot de passe erronés, ou port bloqué. | Vérifiez avec votre hébergeur (port 587 + STARTTLS ou 465 + SSL/TLS) ; le message du serveur est affiché. |
| Le mot de passe SMTP enregistré ne peut plus être déchiffré : saisissez-le à nouveau. | Les clés de chiffrement du serveur ont été perdues (réinstallation). | Retapez le **Mot de passe** et **Enregistrer**. |
| Indiquez au moins un destinataire valide (20 au maximum). | Champ **À** vide ou adresse mal écrite. | Corrigez l'adresse (ex. `compta@clinique-atlas.ma`). |
| Émettez le document avant de l'envoyer. | Facture ou avoir encore en brouillon. | Cliquez **Émettre**, puis **Envoyer par e-mail**. |
| Aucune des factures sélectionnées n'est encore échue et impayée. | Factures payées ou avoirs entre-temps. | Rafraîchissez la liste des relances. |
| Statut **Échec** dans l'historique | Le serveur a refusé l'e-mail (adresse inexistante, quota…). | Lisez le message sous le statut, corrigez et renvoyez. |

## 8. Liens avec les autres modules

- [Ventes](ventes.md) : devis, factures, avoirs et leurs échéances ; menu **Relances**.
- [Achats et réception](achats-reception.md) : envoi du bon de commande au fournisseur.
- [Tiers](tiers.md) : e-mail et contacts du tiers (destinataires proposés), relevé de compte, onglet **Relances**.
- [Comptabilité et conformité](comptabilite.md) : délais de paiement loi 69-21 (échéances), balance âgée.
- [Paramètres](parametres.md) : **Paramètres → E-mail**, rôles et permissions.

## 9. FAQ

**Pourquoi le bouton « Envoyer par e-mail » est-il grisé ?**
L'envoi est désactivé dans **Paramètres → E-mail** (c'est le cas à l'installation). Un administrateur règle le serveur, fait un test, puis coche **Activer l'envoi d'e-mails**.

**Le client veut ses documents en arabe.**
Dans la fenêtre d'envoi, choisissez **Langue : Arabe** : le message et le PDF joint sont en arabe. La fiche client n'a pas encore de langue préférée, il faut la choisir à chaque envoi.

**Les relances partent-elles toutes seules ?**
Non. L'écran **Ventes → Relances** propose un niveau, mais rien ne part sans clic sur **Envoyer**. Un envoi programmé pourra être ajouté plus tard.

**Une facture de 40 jours de retard jamais relancée : pourquoi seulement le niveau 1 ?**
Les niveaux montent un par un pour laisser au client le temps de réagir : niveau 1 aujourd'hui, niveau 2 au moins 15 jours plus tard (avec les réglages 0/15/30). Vous pouvez imposer un niveau dans la fenêtre (**Niveau**) si la direction le décide.

**Où voir si un e-mail est bien parti ?**
En bas du document, bloc **E-mails envoyés** : **Envoyé** signifie que le serveur de messagerie l'a accepté. Pour les relances, aussi dans l'onglet **Relances** du client.

**Le client répond à l'e-mail : où arrive la réponse ?**
Dans la boîte de l'**Adresse de réponse** si elle est renseignée, sinon dans celle de l'**Adresse de l'expéditeur**. L'application ne lit pas les réponses.
