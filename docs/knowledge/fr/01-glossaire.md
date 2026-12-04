---
module: glossaire
titre: Glossaire
rôles: [tous]
mots-clés: [droit de timbre, balance âgée, régime des débits, régime des encaissements, relevé des déductions, clôture de période, CGNC, écriture comptable, pièce comptable, loi 69-21, échéance, glossaire, définitions, vocabulaire, termes, écart de prix d'achat, avoir fournisseur, encours, plafond de crédit, dérogation, crédit client, remboursement, responsable stock, expédition, bordereau d'expédition, feuille de route, contre-remboursement, remise des fonds, écart de remise, livreur, transporteur]
langue: fr
mis_à_jour: 2026-12-03
---

# Glossaire

Les termes sont classés par ordre alphabétique. Les mots en gras sont ceux affichés dans le logiciel.

## Termes retenus

Un seul terme par notion, partout (écrans, documents PDF, e-mails, exports et cette documentation). Montants : « 1 230,00 MAD » (espace pour les milliers, virgule pour les décimales, code MAD).

| Notion | Terme retenu | À ne pas employer |
|---|---|---|
| Document de sortie de marchandise vers un client | bon de livraison (BL) | bordereau de livraison |
| Document qui annule tout ou partie d'une facture | avoir (client / fournisseur) | facture d'avoir, note de crédit |
| Argent reçu / argent versé | encaissement / décaissement | recette, sortie d'argent |
| Paiement d'une facture | règlement | paiement de facture, versement |
| Rattacher un paiement ou un avoir à une facture | imputer, imputation | affecter, affectation, lettrer |
| Quantité commandée pas encore reçue ou livrée | reliquat | reste à livrer, backorder |
| Date limite de paiement | échéance | date d'expiration (réservée aux lots : DLC, péremption) |
| Ce que le client doit | encours | en-cours, exposition |
| Encours maximum autorisé | plafond de crédit | limite de crédit |
| Argent du contre-remboursement rendu par le livreur ou le transporteur | remise des fonds | versement, reversement |
| Transport de bons de livraison vers un client | expédition | envoi, shipment |
| Salarié qui livre / société externe | livreur / transporteur | chauffeur, coursier |
| Taxe sur les encaissements en espèces | droit de timbre | timbre fiscal |
| Liste DGI des factures fournisseur dont la TVA est déduite | relevé des déductions | état des déductions |
| Soldes ouverts par ancienneté | balance âgée | balance par antériorité |
| Verrouillage d'une période | clôture de période | fermeture, gel |
| Différence constatée | écart | delta, variance |
| Coût moyen du stock | CUMP (coût unitaire moyen pondéré) | PMP, coût moyen |
| Coût d'une vente (CUMP à la sortie) | prix de revient | coût de revient unitaire |
| Proposition de prix | devis | offre, cotation |
| Commande passée à un fournisseur | commande fournisseur (document imprimé : bon de commande) | ordre d'achat, PO |
| Entrée de marchandise d'un fournisseur | réception (bon de réception) | entrée en stock |
| Comptage physique du stock | inventaire | comptage, recensement |
| Correction manuelle du stock | ajustement | régularisation |
| Lieu de stockage | entrepôt | dépôt, magasin |
| Identifiants légaux | ICE, IF, RC, Patente, CNSS | — |
| TVA sur les ventes / sur les achats | TVA collectée / TVA déductible (comptes CGNC « TVA facturée » 4455 et « TVA récupérable » 3455) | TVA à payer, TVA payée |
| Montants | HT / TTC | hors TVA, TVA incluse |
| Référentiel comptable | Plan comptable marocain (CGNC) | plan comptable général |
| Lignes comptables | écriture, pièce, journal des ventes / des achats / de caisse / de banque / des opérations diverses, compte auxiliaire | — |

## Définitions

**Acompte / Avance** — Somme payée par un client sans être rattachée à une facture, ou excédent d'un paiement après imputation. Elle apparaît comme **Avance** et reste au crédit du client jusqu'à la prochaine facture.

**Ajustement** — Correction manuelle du stock (casse, perte, stock initial…) avec un motif obligatoire. Une entrée s'appelle **Ajustement +**, une sortie **Ajustement −**. Il est préparé en brouillon puis validé par un utilisateur ayant « Valider un ajustement » (responsable stock). Menu : Stock → Ajustements.

**Alerte de stock** — Signal affiché dans Stock → Alertes : **Ruptures**, **Stocks bas** (sous le stock minimum) et **Péremptions à venir** à J-90, J-30 et J-0.

**Avoir** — Document qui annule tout ou partie d'une facture émise (retour, erreur de prix…). Il réduit le reste dû de la facture et peut remettre les articles en stock. Préparé en brouillon (par exemple par un commercial), il est émis par le comptable ou l'administrateur. Numéro préfixé AV.

**Avoir fournisseur** — Document d'un fournisseur qui diminue ce que vous lui devez. Type **Retour** (créé depuis un retour fournisseur) ou **Remise** (créé depuis une facture fournisseur, sans mouvement de stock). Il est imputé sur la facture d'origine, le surplus restant disponible pour ses autres factures. Numéro préfixé AVF. Menu : Achats → Avoirs fournisseur.

**Balance âgée** — Tableau des factures non soldées à une date, réparties selon l'ancienneté de leur échéance : **Non échu**, puis des tranches de jours de retard (par défaut 1–30, 31–60, 61–90, > 90 ; à valider par le comptable). Menu : Comptabilité → Balance âgée.

**Bon de livraison (BL)** — Document de préparation et de sortie de stock pour une commande client. On le prépare au scan puis on le valide : le stock sort de l'entrepôt.

**Bon de réception (BR)** — Document qui enregistre l'arrivée d'une marchandise fournisseur, avec lots, dates de péremption, numéros de série et écarts. Menu : Achats → Réceptions.

**Bordereau d'expédition** — Document PDF qui accompagne les colis d'une expédition : adresse **Livrer à**, contact, numéros de BL, date et créneau, livreur ou transporteur, n° de suivi, colis, poids, montant à encaisser, articles avec lots et numéros de série (sans prix), signatures livreur et client. Bouton **Bordereau** sur l'expédition, en FR, AR ou bilingue.

**Catégorie** — Classement des produits en arborescence (par exemple Consommables → Gants). Menu : Catalogue → Catégories.

**CGNC** — Code général de normalisation comptable : le plan comptable marocain (classes 1 à 7). Les comptes utilisés par les exports (3421 Clients, 4411 Fournisseurs, 7111 Ventes, 6111 Achats, 4455 / 34552 TVA, 5161 Caisse, 5141 Banque…) se règlent dans Paramètres → Comptabilité et conformité, onglet **Comptes comptables** (à valider par le comptable).

**Clôture de période** — Verrouillage comptable d'une période (« Clôturé jusqu'au … ») : plus aucune facture, avoir, paiement, mouvement de caisse ou remise des fonds daté dans cette période ne peut être créé, modifié, validé ou annulé. Seul l'administrateur peut **Rouvrir**, avec un motif. À ne pas confondre avec la clôture d'une session de caisse.

**CNSS** — Numéro d'affiliation de l'entreprise à la Caisse nationale de sécurité sociale. Il figure parmi les mentions légales de la société.

**Code-barres interne** — Code EAN-13 généré automatiquement pour un produit qui n'a pas de code-barres fournisseur, afin de pouvoir le scanner.

**Commande client** — Engagement d'un client sur des produits et des prix. Sa confirmation réserve le stock (FEFO). Numéro préfixé CMD.

**Commande fournisseur** — Achat passé auprès d'un fournisseur, à confirmer avant de pouvoir le réceptionner. Numéro préfixé BC.

**Condition de paiement** — Délai accordé pour payer une facture : Comptant, 30 jours, 60 jours, 30 jours fin de mois… Elle détermine l'échéance de la facture.

**Contre-remboursement** — Paiement encaissé par le livreur ou le transporteur au moment de la livraison (**Montant à encaisser** de l'expédition). C'est aussi le mode de paiement des encaissements créés pour les expéditions d'un transporteur. Un transporteur peut prélever une commission : maximum(minimum ; fixe + % × montant encaissé). Exemple : 1,5 % de 480,00 MAD = 7,20, minimum 10,00 → commission 10,00 MAD.

**Crédit client** — Partie d'un avoir client émis qui n'est ni imputée sur une facture ni remboursée, affichée **Crédit disponible** sur l'avoir. Elle se réutilise avec **Imputer** ou se rend avec **Rembourser**. Exemple : avoir de 300,00 MAD sur une facture déjà payée → crédit disponible 300,00 MAD.

**CUMP** — Coût unitaire moyen pondéré. Valeur d'achat moyenne d'un article, recalculée à chaque réception, et corrigée quand une facture fournisseur ou une remise change le prix des unités encore en stock. Exemple : 10 unités à 100 MAD + 20 reçues à 115 MAD → CUMP = 110 MAD.

**Dérogation** — Autorisation exceptionnelle de dépasser le plafond de crédit d'un client, donnée avec un motif obligatoire par un utilisateur ayant « Déroger au plafond de crédit » (bouton **Valider avec dérogation**). Elle est inscrite au journal d'activité.

**Devis** — Proposition de prix envoyée à un client. Il peut être **Envoyé**, **Accepté**, **Refusé**, puis **Transformé en commande**. Numéro préfixé DV.

**DLC / DLUO / Péremption** — Date au-delà de laquelle un lot ne doit plus être vendu. Le logiciel l'affiche sous le nom **DLC**. Un lot périmé ne peut pas être vendu ni livré.

**Droit de timbre** — Taxe due sur les paiements en espèces des factures (0,25 % par défaut, à valider par le comptable). Elle est calculée à l'encaissement en espèces, enregistrée à part, ajoutée au montant payé par le client (par défaut) et récapitulée chaque mois dans Comptabilité → Droit de timbre.

**Échéance** — Date limite de paiement d'une facture : date de la facture + condition de paiement du tiers, ou + délai par défaut (60 jours, loi 69-21, à valider par le comptable) sans condition.

**Écart (réception)** — Différence entre ce qui était attendu et ce qui est reçu : **Manquant**, **Excédent**, **Endommagé** ou **Non conforme**, avec motif et photo possible.

**Écart d'inventaire** — Différence entre la quantité théorique et la quantité comptée lors d'un inventaire. La validation corrige le stock (**Inventaire +** ou **Inventaire −**).

**Écart de caisse** — Différence entre les espèces attendues et les espèces comptées à la clôture d'une session de caisse. Il est enregistré automatiquement.

**Écart de prix d'achat** — Différence entre le prix facturé (ou crédité) par le fournisseur et le coût de réception, pour la part des unités déjà vendues. La part des unités encore en stock corrige le CUMP. Exemple : 100 unités reçues à 10,00 MAD, 60 vendues, facturées à 11,00 MAD → écart de prix 60,00 MAD, revalorisation du stock 40,00 MAD. Menu : Achats → Écarts de prix d'achat.

**Écart de remise** — Sur une remise des fonds : Remis + Frais transporteur − Attendu. Négatif = argent manquant ; un **Motif de l'écart** est alors obligatoire, et le manque reste dû sur la facture du client. Exemple : attendu 300,00, frais 45,00, remis 250,00 → écart − 5,00 MAD.

**Écriture / Pièce comptable** — Une écriture est une ligne comptable (compte, débit ou crédit) ; une pièce regroupe les écritures d'un même document (facture, paiement…) et est toujours équilibrée (total débit = total crédit). Menu : Comptabilité → Journaux comptables.

**Emplacement** — Endroit précis dans un entrepôt (rayon, étagère, quai de réception, zone de quarantaine). Le stock est suivi par emplacement et par lot.

**Encaissement** — Paiement reçu d'un client, imputé sur une ou plusieurs factures. Numéro préfixé ENC. Se saisit avec **Nouvel encaissement**.

**Encours** — Ce qu'un client doit ou va devoir : reste dû de ses factures émises + commandes confirmées non encore facturées − avances non imputées − crédit disponible. Il est comparé au plafond de crédit. Exemple : 12 000 + 3 000 − 1 000 − 500 = 13 500,00 MAD.

**Entrepôt** — Lieu de stockage physique contenant des emplacements. Chaque document de stock indique son entrepôt.

**Expédition** — Transport d'un ou plusieurs bons de livraison validés d'un même client, confié à un livreur interne ou à un transporteur, avec adresse, date prévue, créneau, colis et montant à encaisser. Statuts : À préparer, Prête, En cours, Livrée, Échec, Retournée, Annulée. Numéro préfixé EXP. Menu : Livraisons → Expéditions.

**Facture** — Document de vente définitif. En brouillon, elle se modifie ; une fois **émise**, elle reçoit son numéro légal (FA-…) et ne se corrige plus que par un avoir.

**Facture fournisseur** — Facture reçue d'un fournisseur, créée à partir des réceptions, puis réglée. Numéro préfixé FF.

**FEFO** — « First Expired, First Out » : le lot qui périme le plus tôt sort en premier. Le logiciel l'applique aux réservations, livraisons et transferts.

**Feuille de route** — Document PDF de la tournée d'un livreur pour une date : arrêts dans l'ordre, clients, adresses, colis, montants à encaisser, colonne de signature des clients et visa de retour à l'entrepôt. Menu : Livraisons → Tournées, ou **Imprimer ma feuille de route** dans Ma tournée.

**Fond de caisse** — Montant en espèces présent dans le tiroir à l'ouverture d'une session de caisse, compté par le caissier.

**GS1 / GTIN / AI** — GS1 est le standard des codes-barres de santé. Le GTIN identifie le produit ; les « AI » (identifiants d'application) ajoutent dans le même code le lot, la date de péremption ou le numéro de série. Un seul scan GS1 remplit donc produit, lot et DLC.

**HT / TTC** — Hors taxes / toutes taxes comprises. TTC = HT + TVA. Exemple : 100 MAD HT avec TVA 20 % = 120 MAD TTC.

**ICE** — Identifiant commun de l'entreprise (15 chiffres), obligatoire sur les factures au Maroc pour le vendeur et les clients professionnels.

**IF** — Identifiant fiscal attribué par l'administration fiscale. Il figure dans les mentions légales de la société et sur la fiche des tiers.

**Imputation** — Rattachement d'un paiement ou d'un avoir à une facture précise (bouton **Imputer**). Par défaut, le logiciel impute sur les factures ouvertes les plus anciennes d'abord ; le reste devient une avance.

**Inventaire** — Comptage physique du stock au scan. **Inventaire total** : tout ce qui n'est pas compté est mis à zéro. **Inventaire tournant** : seuls les articles comptés sont corrigés.

**Journal d'activité** — Historique de qui a fait quoi et quand sur les actions sensibles. Menu : Paramètres → Journal d'activité.

**Loi 69-21** — Loi marocaine sur les délais de paiement entre entreprises : délai de 60 jours par défaut, échéance obligatoire sur les factures et déclaration trimestrielle des retards de paiement, avec amende. Voir Comptabilité → Retards de paiement (à valider par le comptable).

**Liste de prix** — Grille de prix HT appliquée à un client ou à un type de client (clinique, revendeur…). Elle peut contenir des paliers de quantité.

**Livreur** — Rôle du salarié qui livre les clients avec l'écran **Ma tournée** (sur téléphone) : il appelle le client, confirme la livraison avec nom, signature ou photo, et déclare le montant encaissé en espèces ou par chèque. Il ne voit que ses propres expéditions.

**Lot** — Numéro de fabrication commun à un ensemble d'unités. Il permet de retrouver l'origine et les clients livrés en cas de problème.

**Mouvement de caisse** — Opération d'espèces hors vente pendant une session : **Dépense**, **Apport** ou **Retrait**.

**Mouvement de stock** — Toute entrée ou sortie de stock (réception, livraison, vente comptoir, transfert, ajustement, inventaire, retour). Le journal des mouvements est définitif.

**Numéro de série** — Identifiant unique d'une unité (par exemple un moteur d'implantologie). Un produit suivi par série exige un numéro par unité à chaque entrée et sortie.

**Palier de quantité** — Prix dégressif selon la quantité : la colonne **À partir de** indique la quantité minimale. Exemple : 50 MAD l'unité, 45 MAD à partir de 10.

**Patente** — Numéro de taxe professionnelle de l'entreprise, repris dans les mentions légales.

**Plafond de crédit** — Encours maximum autorisé pour un client, indiqué sur sa fiche (0 = **Aucun plafond**). Il est contrôlé à la confirmation d'une commande, à la validation d'un bon de livraison et à l'émission d'une facture ; au-delà, l'opération est refusée sauf dérogation. **Disponible** = Plafond − Encours.

**Quarantaine** — Type d'emplacement destiné à la marchandise en attente de contrôle ou non conforme, pour la séparer du stock de vente.

**Rappel de lot** — Recherche d'un lot ou numéro de série pour voir fournisseur, réceptions, stock restant et clients livrés. Le lot peut y être bloqué. Menu : Stock → Rappel de lot.

**RC** — Numéro d'inscription au Registre de commerce de l'entreprise.

**Règlement fournisseur** — Paiement envoyé à un fournisseur, imputé sur ses factures. Il s'affiche comme un **Décaissement** (préfixe DEC) et se saisit avec **Nouveau décaissement**.

**Relance (niveau de relance)** — E-mail envoyé à un client pour une ou plusieurs factures échues. Niveau 1 = rappel, 2 = deuxième relance, 3 = dernière relance avant mise en demeure ; le **Niveau suggéré** dépend des jours de retard et de la dernière relance (réglages 0 / 15 / 30 jours par défaut). Rien ne part automatiquement. Menu : Ventes → Relances.

**Reliquat** — Quantité commandée pas encore reçue ou livrée. Clôturer une commande annule l'attente du reliquat.

**Régime de TVA (débits / encaissements)** — Règle de la date à laquelle la TVA est due : au régime des **débits**, à la date de la facture ; au régime des **encaissements**, au moment du paiement, au prorata de la part payée. Réglage : Paramètres → Comptabilité et conformité (à valider par le comptable).

**Relevé des déductions** — Liste détaillée, au format de la DGI, des factures fournisseur dont la TVA est déduite sur la période (fournisseur, IF, ICE, montants HT, TVA, TTC, taux, mode et date de paiement). Bouton **Exporter le relevé des déductions** dans Comptabilité → TVA.

**Remboursement** — Argent rendu à un client à partir du crédit disponible de ses avoirs (bouton **Rembourser**), en espèces, par chèque ou par virement. En espèces, il sort de la session de caisse ouverte. Il apparaît au relevé du client.

**Remise des fonds** — Enregistrement de l'argent rendu à l'entreprise par un livreur ou un transporteur après des livraisons en contre-remboursement. Sa validation crée un encaissement par expédition. Numéro préfixé RDF. Menu : Livraisons → Remises des fonds.

**Réservation** — Quantité bloquée pour une commande client confirmée. **Disponible = Physique − Réservé**. Annuler la commande libère la réservation.

**Responsable stock** — Rôle qui, en plus des tâches du magasinier, valide les inventaires et les ajustements de stock et voit la valorisation du stock.

**Reste dû** — Montant TTC d'une facture encore à payer après encaissements et avoirs.

**Retour fournisseur** — Renvoi de marchandise à un fournisseur depuis une réception validée ; le stock sort. Numéro préfixé RF.

**Session de caisse** — Période de travail d'une caisse, de l'ouverture (avec fond de caisse) à la clôture (avec comptage). Toutes les ventes comptoir y sont rattachées.

**SKU** — Référence interne unique d'un produit ou d'une variante.

**Stock physique / réservé / disponible** — Physique : ce qui est réellement en entrepôt. Réservé : ce qui est promis aux commandes confirmées. Disponible : ce qui peut encore être vendu.

**Tiers** — Terme générique pour les clients et les fournisseurs.

**Transfert** — Déplacement de stock d'un entrepôt à un autre, lots proposés en FEFO. Menu : Stock → Transferts.

**Transporteur** — Société externe à qui l'on confie des expéditions (ex. Atlas Express, Rapide Colis), avec ses frais par défaut, sa commission de contre-remboursement et un modèle d'URL de suivi. Menu : Livraisons → Transporteurs.

**TVA** — Taxe sur la valeur ajoutée. Taux marocains disponibles : 20 % (par défaut), 14 %, 10 %, 7 % et 0 %. Menu : Paramètres → TVA et conditions.

**Variante** — Déclinaison d'un produit (taille, couleur…) avec son propre code-barres. Exemple : gants nitrile taille S, M, L.

**Vente comptoir** — Vente immédiate au comptoir : scan, encaissement, sortie de stock et facture en une seule étape. Menu : Caisse et paiements → Vente comptoir.
