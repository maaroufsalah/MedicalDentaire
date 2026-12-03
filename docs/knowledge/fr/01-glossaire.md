---
module: glossaire
titre: Glossaire
rôles: [tous]
mots-clés: [glossaire, définitions, vocabulaire, termes, écart de prix d'achat, avoir fournisseur, encours, plafond de crédit, dérogation, crédit client, remboursement, responsable stock]
langue: fr
mis_à_jour: 2026-12-03
---

# Glossaire

Les termes sont classés par ordre alphabétique. Les mots en gras sont ceux affichés dans le logiciel.

**Acompte / Avance** — Somme payée par un client sans être rattachée à une facture, ou excédent d'un paiement après imputation. Elle apparaît comme **Avance** et reste au crédit du client jusqu'à la prochaine facture.

**Ajustement** — Correction manuelle du stock (casse, perte, stock initial…) avec un motif obligatoire. Une entrée s'appelle **Ajustement +**, une sortie **Ajustement −**. Il est préparé en brouillon puis validé par un utilisateur ayant « Valider un ajustement » (responsable stock). Menu : Stock → Ajustements.

**Alerte de stock** — Signal affiché dans Stock → Alertes : **Ruptures**, **Stocks bas** (sous le stock minimum) et **Péremptions à venir** à J-90, J-30 et J-0.

**Avoir** — Document qui annule tout ou partie d'une facture émise (retour, erreur de prix…). Il réduit le reste dû de la facture et peut remettre les articles en stock. Préparé en brouillon (par exemple par un commercial), il est émis par le comptable ou l'administrateur. Numéro préfixé AV.

**Avoir fournisseur** — Document d'un fournisseur qui diminue ce que vous lui devez. Type **Retour** (créé depuis un retour fournisseur) ou **Remise** (créé depuis une facture fournisseur, sans mouvement de stock). Il est imputé sur la facture d'origine, le surplus restant disponible pour ses autres factures. Numéro préfixé AVF. Menu : Achats → Avoirs fournisseur.

**Bon de livraison (BL)** — Document de préparation et de sortie de stock pour une commande client. On le prépare au scan puis on le valide : le stock sort de l'entrepôt.

**Bon de réception (BR)** — Document qui enregistre l'arrivée d'une marchandise fournisseur, avec lots, dates de péremption, numéros de série et écarts. Menu : Achats → Réceptions.

**Catégorie** — Classement des produits en arborescence (par exemple Consommables → Gants). Menu : Catalogue → Catégories.

**CNSS** — Numéro d'affiliation de l'entreprise à la Caisse nationale de sécurité sociale. Il figure parmi les mentions légales de la société.

**Code-barres interne** — Code EAN-13 généré automatiquement pour un produit qui n'a pas de code-barres fournisseur, afin de pouvoir le scanner.

**Commande client** — Engagement d'un client sur des produits et des prix. Sa confirmation réserve le stock (FEFO). Numéro préfixé CMD.

**Commande fournisseur** — Achat passé auprès d'un fournisseur, à confirmer avant de pouvoir le réceptionner. Numéro préfixé BC.

**Condition de paiement** — Délai accordé pour payer une facture : Comptant, 30 jours, 60 jours, 30 jours fin de mois… Elle détermine l'échéance de la facture.

**Crédit client** — Partie d'un avoir client émis qui n'est ni imputée sur une facture ni remboursée, affichée **Crédit disponible** sur l'avoir. Elle se réutilise avec **Affecter** ou se rend avec **Rembourser**. Exemple : avoir de 300,00 MAD sur une facture déjà payée → crédit disponible 300,00 MAD.

**CUMP** — Coût unitaire moyen pondéré. Valeur d'achat moyenne d'un article, recalculée à chaque réception, et corrigée quand une facture fournisseur ou une remise change le prix des unités encore en stock. Exemple : 10 unités à 100 DH + 20 reçues à 115 DH → CUMP = 110 DH.

**Dérogation** — Autorisation exceptionnelle de dépasser le plafond de crédit d'un client, donnée avec un motif obligatoire par un utilisateur ayant « Dérogation plafond » (bouton **Forcer avec dérogation**). Elle est inscrite au journal d'audit.

**Devis** — Proposition de prix envoyée à un client. Il peut être **Envoyé**, **Accepté**, **Refusé**, puis **Transformé en commande**. Numéro préfixé DV.

**DLC / DLUO / Péremption** — Date au-delà de laquelle un lot ne doit plus être vendu. Le logiciel l'affiche sous le nom **DLC**. Un lot périmé ne peut pas être vendu ni livré.

**Écart (réception)** — Différence entre ce qui était attendu et ce qui est reçu : **Manquant**, **Excédent**, **Endommagé** ou **Non conforme**, avec motif et photo possible.

**Écart de caisse** — Différence entre les espèces attendues et les espèces comptées à la clôture d'une session de caisse. Il est enregistré automatiquement.

**Écart de prix d'achat** — Différence entre le prix facturé (ou crédité) par le fournisseur et le coût de réception, pour la part des unités déjà vendues. La part des unités encore en stock corrige le CUMP. Exemple : 100 unités reçues à 10,00 MAD, 60 vendues, facturées à 11,00 MAD → écart de prix 60,00 MAD, revalorisation du stock 40,00 MAD. Menu : Achats → Écarts de prix d'achat.

**Écart d'inventaire** — Différence entre la quantité théorique et la quantité comptée lors d'un inventaire. La validation corrige le stock (**Inventaire +** ou **Inventaire −**).

**Emplacement** — Endroit précis dans un entrepôt (rayon, étagère, quai de réception, zone de quarantaine). Le stock est suivi par emplacement et par lot.

**Encaissement** — Paiement reçu d'un client, imputé sur une ou plusieurs factures. Numéro préfixé ENC.

**Encours** — Ce qu'un client doit ou va devoir : reste dû de ses factures émises + commandes confirmées non encore facturées − avances non imputées − crédit disponible. Il est comparé au plafond de crédit. Exemple : 12 000 + 3 000 − 1 000 − 500 = 13 500,00 MAD.

**Entrepôt** — Dépôt physique contenant des emplacements. Chaque document de stock indique son entrepôt.

**Facture** — Document de vente définitif. En brouillon, elle se modifie ; une fois **émise**, elle reçoit son numéro légal (FA-…) et ne se corrige plus que par un avoir.

**Facture fournisseur** — Facture reçue d'un fournisseur, créée à partir des réceptions, puis réglée. Numéro préfixé FF.

**FEFO** — « First Expired, First Out » : le lot qui périme le plus tôt sort en premier. Le logiciel l'applique aux réservations, livraisons et transferts.

**Fond de caisse** — Montant en espèces présent dans le tiroir à l'ouverture d'une session de caisse, compté par le caissier.

**GS1 / GTIN / AI** — GS1 est le standard des codes-barres de santé. Le GTIN identifie le produit ; les « AI » (identifiants d'application) ajoutent dans le même code le lot, la date de péremption ou le numéro de série. Un seul scan GS1 remplit donc produit, lot et DLC.

**HT / TTC** — Hors taxes / toutes taxes comprises. TTC = HT + TVA. Exemple : 100 DH HT avec TVA 20 % = 120 DH TTC.

**ICE** — Identifiant commun de l'entreprise (15 chiffres), obligatoire sur les factures au Maroc pour le vendeur et les clients professionnels.

**IF** — Identifiant fiscal attribué par l'administration fiscale. Il figure dans les mentions légales de la société et sur la fiche des tiers.

**Imputation** — Affectation d'un paiement à une facture précise. Par défaut, le logiciel impute sur les factures ouvertes les plus anciennes d'abord ; le reste devient une avance.

**Inventaire** — Comptage physique du stock au scan. **Inventaire total** : tout ce qui n'est pas compté est mis à zéro. **Inventaire tournant** : seuls les articles comptés sont corrigés.

**Journal d'audit** — Historique de qui a fait quoi et quand sur les actions sensibles. Menu : Paramètres → Journal d'audit.

**Liste de prix** — Grille de prix HT appliquée à un client ou à un type de client (clinique, revendeur…). Elle peut contenir des paliers de quantité.

**Lot** — Numéro de fabrication commun à un ensemble d'unités. Il permet de retrouver l'origine et les clients livrés en cas de problème.

**Mouvement de stock** — Toute entrée ou sortie de stock (réception, livraison, vente comptoir, transfert, ajustement, inventaire, retour). Le journal des mouvements est définitif.

**Mouvement de caisse** — Opération d'espèces hors vente pendant une session : **Dépense**, **Apport** ou **Retrait**.

**Numéro de série** — Identifiant unique d'une unité (par exemple un moteur d'implantologie). Un produit suivi par série exige un numéro par unité à chaque entrée et sortie.

**Palier de quantité** — Prix dégressif selon la quantité : la colonne **À partir de** indique la quantité minimale. Exemple : 50 DH l'unité, 45 DH à partir de 10.

**Patente** — Numéro de taxe professionnelle de l'entreprise, repris dans les mentions légales.

**Plafond de crédit** — Encours maximum autorisé pour un client, indiqué sur sa fiche (0 = **Aucun plafond**). Il est contrôlé à la confirmation d'une commande, à la validation d'un bon de livraison et à l'émission d'une facture ; au-delà, l'opération est refusée sauf dérogation. **Disponible** = Plafond − Encours.

**Quarantaine** — Type d'emplacement destiné à la marchandise en attente de contrôle ou non conforme, pour la séparer du stock de vente.

**RC** — Numéro d'inscription au Registre de commerce de l'entreprise.

**Rappel de lot** — Recherche d'un lot ou numéro de série pour voir fournisseur, réceptions, stock restant et clients livrés. Le lot peut y être bloqué. Menu : Stock → Rappel de lot.

**Règlement fournisseur** — Paiement envoyé à un fournisseur, imputé sur ses factures. Il s'affiche comme un **Décaissement** (préfixe DEC).

**Remboursement** — Argent rendu à un client à partir du crédit disponible de ses avoirs (bouton **Rembourser**), en espèces, par chèque ou par virement. En espèces, il sort de la session de caisse ouverte. Il apparaît au relevé du client.

**Reliquat** — Quantité commandée pas encore reçue ou livrée. Clôturer une commande annule l'attente du reliquat.

**Reste dû** — Montant TTC d'une facture encore à payer après encaissements et avoirs.

**Réservation** — Quantité bloquée pour une commande client confirmée. **Disponible = Physique − Réservé**. Annuler la commande libère la réservation.

**Responsable stock** — Rôle qui, en plus des tâches du magasinier, valide les inventaires et les ajustements de stock et voit la valorisation du stock.

**Retour fournisseur** — Renvoi de marchandise à un fournisseur depuis une réception validée ; le stock sort. Numéro préfixé RF.

**Session de caisse** — Période de travail d'une caisse, de l'ouverture (avec fond de caisse) à la clôture (avec comptage). Toutes les ventes comptoir y sont rattachées.

**SKU** — Référence interne unique d'un produit ou d'une variante.

**Stock physique / réservé / disponible** — Physique : ce qui est réellement en entrepôt. Réservé : ce qui est promis aux commandes confirmées. Disponible : ce qui peut encore être vendu.

**Tiers** — Terme générique pour les clients et les fournisseurs.

**Transfert** — Déplacement de stock d'un entrepôt à un autre, lots proposés en FEFO. Menu : Stock → Transferts.

**TVA** — Taxe sur la valeur ajoutée. Taux marocains disponibles : 20 % (par défaut), 14 %, 10 %, 7 % et 0 %. Menu : Paramètres → TVA & conditions.

**Variante** — Déclinaison d'un produit (taille, couleur…) avec son propre code-barres. Exemple : gants nitrile taille S, M, L.

**Vente comptoir** — Vente immédiate au comptoir : scan, encaissement, sortie de stock et facture en une seule étape. Menu : Caisse & paiements → Vente comptoir.
