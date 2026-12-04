> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# 01 · Utilisateurs et paramètres

Durée estimée : 20 min

## 1. À quoi ça sert

On prépare l'entreprise avant de travailler : son identité légale (elle apparaît sur toutes les factures), la TVA,
le droit de timbre, puis l'équipe. Chaque personne a son compte et un **rôle**. Le rôle décide de ce qu'elle voit
et de ce qu'elle peut faire.

**Vocabulaire**

- **ICE, IF, RC, Patente, CNSS** : les identifiants légaux de l'entreprise. Ils sont imprimés sur les factures.
- **TVA par défaut** : le taux proposé pour un nouveau produit (ici 20 %).
- **Droit de timbre** : petite taxe sur les paiements **en espèces** des factures. Ici 0,25 %, arrondie au centime,
  payée par le client en plus. Exemple : facture de 400,00 payée en espèces → 400,00 × 0,25 % = 1,00 → le client donne 401,00.
  Pas de droit de timbre sur un chèque ou une carte.
- **Rôle** : un ensemble de droits. Exemple : le **Livreur** ne voit que sa tournée, rien d'autre.

## 2. Avec quel compte

`admin@md-guide.test` (Administrateur). Mot de passe : ligne « guide » du fichier `recette-accounts.txt` sur le serveur.

## 3. Étapes à refaire

| N° | Où (menu → écran) | Action (bouton / champ → valeur) | Résultat attendu | OK / KO / Remarque |
|---|---|---|---|---|
| 1 | Page **Connexion** | **Adresse e-mail** → `admin@md-guide.test` ; **Mot de passe** ; **Se connecter** | Le tableau de bord s'ouvre | |
| 2 | **Paramètres › Société** | Carte **Identité légale** : **Raison sociale** MD Distribution SARL ; **ICE** 002345678000012 ; **Identifiant fiscal (IF)** 45678912 ; **Registre de commerce (RC)** Casablanca 456789 ; **Patente** 34567812 ; **CNSS** 7654321 | Champs remplis | |
| 3 | idem | Carte **Coordonnées et banque** : **Adresse** 12 rue des Orangers ; **Ville** Casablanca | Champs remplis | |
| 4 | idem | Carte **Logo** : **Ajouter un logo** → choisir le fichier `logo-md.png` | Message « Logo enregistré » (pas besoin d'Enregistrer pour le logo) | |
| 5 | idem | Bouton **Enregistrer** | Message « Enregistré » | |
| 6 | **Paramètres › TVA et conditions** (titre « TVA, conditions et numérotation ») | Onglet **TVA** | La ligne « TVA 20 % » porte le badge **Par défaut** | |
| 7 | idem | Onglet **Numérotation** : ne rien changer | Les préfixes proposés sont gardés ; colonne **Prochain numéro** | |
| 8 | **Paramètres › Comptabilité et conformité**, onglet **Conformité**, carte **Droit de timbre** | Activer **Appliquer le droit de timbre** ; **Taux (%)** 0,25 ; **Arrondi** **Au centime** ; activer **Ajouté au montant payé par le client** ; **Enregistrer** | Réglage enregistré | |
| 9 | **Paramètres › Utilisateurs et rôles**, onglet **Rôles** | **Nouveau rôle** → **Nom** Livreur ; bloc **Livraisons** : cocher seulement **Livrer (ma tournée)** → **Enregistrer** | Rôle « Livreur » créé | |
| 10 | idem | Regarder la liste des rôles | Livreur : colonne **Permissions** = 1 | |
| 11 | Onglet **Utilisateurs** | **Nouvel utilisateur** → **E-mail** `magasin@md-guide.test` ; **Nom** Youssef Alaoui ; **Mot de passe** (celui du guide) ; **Langue** Français ; **Rôles** : cocher Magasinier → **Enregistrer** | Le compte apparaît avec son rôle | |
| 12 | idem | Même chose pour : `stock@` Nadia Berrada (Responsable stock) ; `achats@` Hamza Tazi (Acheteur) ; `ventes@` Salma Idrissi (Commercial) ; `caisse@` Omar Fassi (Caissier) ; `compta@` Leila Chraibi (Comptable) ; `livreur@` Rachid Amrani (Livreur) — tous `@md-guide.test` | 8 comptes `@md-guide.test` en tout (admin compris) | |
| 13 | **Compte › Se déconnecter**, puis connexion `livreur@md-guide.test` | Regarder le menu | Le menu ne montre que **Livraisons › Ma tournée** | |

## 4. Résultat attendu

- Société **MD Distribution SARL**, identifiants légaux et logo enregistrés.
- TVA par défaut **20 %**. Numérotation : préfixes proposés.
- Droit de timbre **activé, 0,25 %, au centime, ajouté au montant payé par le client**.
- Rôle **Livreur** avec **1** permission.
- **8 comptes** : admin + 7 comptes d'équipe. Le livreur ne voit que **Ma tournée**.

## 5. Ce qu'il faut montrer à Amine

1. Les mentions légales marocaines (ICE, IF, RC, Patente, CNSS) sont saisies une fois et reprises sur tous les documents.
2. Le droit de timbre est réglable (taux, arrondi, qui le paie) : il sera calculé tout seul sur chaque paiement en espèces.
3. Chaque employé ne voit que son travail : la démonstration avec le livreur (un seul menu) est parlante.
