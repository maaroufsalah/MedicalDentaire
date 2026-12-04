> Remplacé par docs/recette/PLAN_DE_TEST_A_Z.md

# Parcours écran — modules 01 à 04 (libellés FR exacts)

Chemins de menu, boutons et champs tels qu'affichés en français, suivis par les scripts `frontend/e2e/demo/01…04`.
Source des libellés : `frontend/messages/fr.json`. Données : `SCENARIO.md` §1–§4.

## Connexion (début de chaque module)
- Page **Connexion** : champs **Adresse e-mail**, **Mot de passe** → bouton **Se connecter**.
- Changer de compte : bouton rond **Compte** (en haut) → **Se déconnecter**.

## 01 · Administrateur (`admin@md-guide.test`)
**Société**
- Menu **Paramètres › Société**.
- Carte **Identité légale** : **Raison sociale**, **ICE**, **Identifiant fiscal (IF)**, **Registre de commerce (RC)**, **Patente**, **CNSS**.
- Carte **Coordonnées et banque** : **Adresse**, **Ville**.
- Carte **Logo** : bouton **Ajouter un logo** → choisir le fichier PNG → message « Logo enregistré » (le logo est enregistré tout de suite, sans le bouton Enregistrer).
- Bouton **Enregistrer** → message « Enregistré ».

**TVA et numérotation**
- Menu **Paramètres › TVA et conditions** (titre « TVA, conditions et numérotation »).
- Onglet **TVA** : la ligne « TVA 20 % » porte le badge **Par défaut**.
- Onglet **Numérotation** : préfixes proposés conservés ; colonne **Prochain numéro** (séquences créées au premier document).

**Droit de timbre**
- Menu **Paramètres › Comptabilité et conformité**, onglet **Conformité**, carte **Droit de timbre**.
- Activer **Appliquer le droit de timbre** ; **Taux (%)** = 0,25 ; **Arrondi** = **Au centime** ; activer **Ajouté au montant payé par le client**.
- Bouton **Enregistrer**.

**Rôle Livreur**
- Menu **Paramètres › Utilisateurs et rôles**, onglet **Rôles** → bouton **Nouveau rôle**.
- **Nom** = Livreur ; bloc **Livraisons** : cocher **Livrer (ma tournée)** uniquement → **Enregistrer**.
- La colonne **Permissions** affiche 1.

**Utilisateurs**
- Onglet **Utilisateurs** → bouton **Nouvel utilisateur** (une fois par compte).
- **E-mail**, **Nom**, **Mot de passe**, **Langue** (Français par défaut), **Rôles** : cocher le rôle → **Enregistrer**.
- Comptes : magasin@ (Magasinier), stock@ (Responsable stock), achats@ (Acheteur), ventes@ (Commercial), caisse@ (Caissier), compta@ (Comptable), livreur@ (Livreur).
- Contrôle : connecté en livreur@, le menu ne montre que **Livraisons › Ma tournée**.

## 02 · Produits (admin)
**Préalable : catégories et unités** (absentes après remise à zéro)
- Menu **Catalogue › Catégories** (titre « Catégories et unités »), onglet **Catégories** → **Ajouter** → **Nom** → **Enregistrer** : Consommables, Anesthésie, Diagnostic.
- Onglet **Unités** → **Ajouter** → **Code**, **Nom** → **Enregistrer** : BTE Boîte, PCE Pièce.

**Fiche produit** (une par produit)
- Menu **Catalogue › Produits** → bouton **Nouveau produit**.
- Carte **Informations générales** : **Nom**, **Catégorie** (liste avec recherche), **Unité**, **TVA** (TVA 20 % ou TVA 7 %).
- Carte **Traçabilité** : **Suivi par lot**, **Date de péremption (DLC)**, **Numéros de série** (gants et articaïne : lot + DLC ; thermomètre : numéros de série seulement).
- Carte **Variantes et codes-barres** : **SKU**, **Prix de vente HT** ; champ **Ajouter un code…** : saisir ou scanner l'EAN-13 puis Entrée.
- Bouton **Enregistrer** (en haut) → la fiche s'ouvre avec son code-barres.

**Étiquettes**
- Menu **Catalogue › Étiquettes** → liste **Ajouter un produit…** (une fois par produit).
- **Format** : Planche A4 (24 étiquettes 70×37 mm) → bouton **Générer le PDF** (le PDF s'ouvre dans un nouvel onglet).
- Raccourci depuis une fiche produit enregistrée : bouton **Étiquettes** à côté des codes-barres.

## 03 · Prix (admin)
- Menu **Catalogue › Listes de prix** → bouton **Nouvelle liste** → **Code**, **Nom** → **Enregistrer** (Cabinets / CAB, Cliniques / CLI).
- Choisir la liste à gauche → bouton **Ajouter un prix** → **Produit**, **Prix HT**, **À partir de** (palier de quantité) → **Enregistrer**.
- Colonnes : **Produit**, **À partir de**, **Prix de base**, **Prix HT**, **Remise**.
- Type de client → liste : menu **Tiers › Clients** → bouton **Listes de prix par type** → **Cabinet dentaire** = Cabinets, **Clinique** = Cliniques → **Enregistrer**.
- Note : le type « Cabinet » du scénario s'appelle **Cabinet dentaire** à l'écran.

## 04 · Tiers (admin)
**Fournisseur**
- Menu **Tiers › Fournisseurs** → bouton **Nouveau fournisseur**.
- Carte **Identification** : **Nom**, **ICE**, **Ville** ; carte **Conditions commerciales** : **Condition de paiement** = 60 jours → **Enregistrer**.

**Clients** (un par client)
- Menu **Tiers › Clients** → bouton **Nouveau client**.
- **Nom**, **Type** (Cabinet dentaire / Clinique) ; **Condition de paiement** (30 jours / 60 jours) ; **Liste de prix** laissée vide (la liste du type s'applique) ; **Plafond de crédit** (5 000 / 20 000) → **Enregistrer**.
- Contrôle : la liste **Clients** montre le **Type** et un **Solde** de 0,00.
