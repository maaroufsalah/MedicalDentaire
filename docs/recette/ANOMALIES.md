# Anomalies — recette fonctionnelle complète (scénario fil rouge)

Référence : `docs/recette/SCENARIO.md`. Gravité : **Bloquant** (le scénario ne peut pas continuer) · **Majeur**
(résultat faux ou contournement pénible) · **Mineur** (présentation, libellé, confort).
Statut : Ouvert · Corrigé (commit) · Non corrigé (mineur, listé).

| ID | Module | Étape | Description | Gravité | Statut |
|---|---|---|---|---|---|
| REC-01 | Livraisons | 9 | Le droit de timbre n'est pas appliqué aux espèces encaissées par les livreurs (paramétrage identique à la caisse attendu) (test `Cash_collected_by_a_driver_carries_the_stamp_duty_like_a_counter_payment`) | Majeur | Corrigé (déployé) |
| REC-02 | Réception | 6 (R1) | Achats › Réceptions, R1 : après le lot GNT-2702, je scanne le 2ᵉ lot des gants (GNT-2709), produit bien commandé. Attendu : une 2ᵉ ligne rattachée à la commande (reste à recevoir 70). Obtenu : le message « Gants nitrile M (boîte de 100) n'était pas commandé (excédent). » et la nouvelle ligne affiche « Attendu 0 » (PurchasingTests.A_second_lot_of_an_ordered_product_shares_the_order_line_and_a_partial_delivery_is_not_missing ; e2e journeys « two lots on one order line… ») | Majeur | Corrigé (déployé) |
| REC-03 | Réception / Achats / Stock | 6 | Je valide la réception R1 puis j'ouvre la commande CF-1 (ou je valide FF-1 puis j'ouvre Stock › Niveaux de stock). Attendu : CF-1 « Partiellement reçue », reçu 60 / 18 / 3 (ou CUMP gants 42,00). Obtenu : l'écran affiche encore l'ancien état (« Confirmée », reçu 0 ; CUMP 40,00) jusqu'à ~30 s ou un rechargement de la page. Risque : réceptionner deux fois (e2e journeys « two lots on one order line, then the order and stock levels show the receipt without reloading ») | Majeur | Corrigé (déployé) |
| REC-04 | Réception | 6 (R1) | Je valide R1 (livraison partielle, reliquat attendu en R2) en n'indiquant « Manquant » que sur l'articaïne. Attendu : seuls les vrais manques par ligne de commande sont signalés. Obtenu : la ligne gants lot GNT-2702 passe en « Manquant » (30 reçus / 100 attendus, alors que 62 gants sont arrivés sur deux lots) et les thermomètres aussi (3 / 5) : l'écart est calculé par ligne de réception et non par ligne de commande, et une livraison partielle est toujours notée « Manquant » (PurchasingTests.A_second_lot_of_an_ordered_product_shares_the_order_line_and_a_partial_delivery_is_not_missing) | Majeur | Corrigé (déployé) |
| REC-05 | Achats (droits) | 6 (AF-1) | Connectée en comptable, Achats › Avoirs fournisseur › Nouvel avoir : je scanne l'articaïne. Attendu : la ligne s'ajoute. Obtenu : « Code inconnu : 6119876500027 », et la liste « Ou choisir un produit… » reste vide. Le rôle Comptable peut créer factures et avoirs fournisseur mais n'a pas la consultation du catalogue, et le message laisse croire que le produit n'existe pas (PurchasingTests.The_accountant_can_look_up_and_pick_products_for_supplier_credit_notes) | Majeur | Corrigé (déployé) |
| REC-06 | Achats | 6 (FF-1) | Je veux saisir la facture FF-1 qui couvre les réceptions R1 et R2. Attendu : pouvoir regrouper plusieurs réceptions dans une facture (depuis la liste des factures ou en ajoutant une réception au brouillon). Obtenu : « Facture fournisseur » sur une réception ne prend que cette réception ; une facture manuelle n'est pas rattachée aux réceptions (pas d'écart de prix ni de CUMP). Impossible de suivre le guide à la main (la démo enregistrée contourne par l'API) (PurchasingTests.One_supplier_invoice_covers_two_receipts_and_revalues_the_average_cost ; e2e journeys « one supplier invoice from several receipts of the same supplier ») | Bloquant | Corrigé (déployé) |
| REC-07 | Achats | 6 (FF-1) | FF-1 validée avec les gants à 42,00 au lieu de 40,00 (+200,00 réévalués dans le CUMP). Attendu : le lien « Écarts de prix » sur la facture. Obtenu : pas de lien, car il n'apparaît que si une partie de l'écart n'a pas pu aller dans le stock ; quand tout l'écart est absorbé par le CUMP, on ne peut pas retrouver la réévaluation depuis la facture | Mineur | Non corrigé (mineur, listé) |
| REC-08 | Tiers | 4 | Fiche client Cabinet Dr Benali, champ « Liste de prix » laissé vide. Attendu : « Liste par défaut » ou la liste du type (Cabinets). Obtenu : « — Aucun — », alors que la liste Cabinets s'applique bien. Le champ « Type » gagnerait aussi à s'appeler « Type de client » (libellé des listes par type) | Mineur | Non corrigé (mineur, listé) |
| REC-09 | Produits | 2 | Fiche produit : les libellés « Prix d'achat HT », « Prix de vente HT », stock mini / maxi ne sont pas reliés à leur champ (clic sur le libellé sans effet, lecteurs d'écran muets) ; le guide parle de « Prix de base HT » alors que l'écran dit « Prix de vente HT » | Mineur | Non corrigé (mineur, listé) |
| REC-10 | Livraisons (préparation) | 9 (CC-2) | Commande CC-2 Clinique Atlas (50 gants, réservés 9 sur GNT-2702, 30 sur GNT-2709, 11 sur GNT-2712), « Préparer la livraison ». Attendu : la proposition suit la DLC la plus proche, 9 GNT-2702 + 30 GNT-2709 + 11 GNT-2712. Obtenu : 30 GNT-2709 + 20 GNT-2712, le lot GNT-2702 (DLC 28/02/2027) est oublié : la proposition prend d'abord les lots qui ont la plus grosse réservation, puis la DLC. Le bon de livraison ne permet pas de changer le lot d'une ligne, et scanner GNT-2702 renomme toute une ligne de 30 en GNT-2702 (9 en stock) : impossible de livrer en FEFO à la main (la démo enregistrée corrige les lignes par l'API) (SalesTests.Delivery_proposal_follows_the_earliest_expiry_and_a_scanned_lot_splits_one_unit) | Majeur | Corrigé (déployé) |
| REC-11 | Paiements | 10 | Caisse et paiements › Paiements : j'enregistre le chèque de 3 000,00 sur FA-1, puis aussitôt « Nouvel encaissement » espèces 1 215,40. Attendu : FA-1 reste dû 119,00 et FA-2 1 096,40, imputation 119,00 + 1 096,40. Obtenu : FA-1 affiche encore 3 119,00 dû et les 1 215,40 sont imputés en entier sur FA-1, jusqu'à ~30 s ou un rechargement de la page (même cause que REC-03 : les factures ouvertes ne sont pas rafraîchies après un encaissement). Risque : mauvaise imputation (e2e journeys « two payments in a row: the second dialog shows the balances left by the first, without reloading ») | Majeur | Corrigé (déployé) |
| REC-12 | Tableau de bord | 12 | Tableau de bord, « Top produits » du mois. Attendu : le CA HT net des avoirs, cohérent avec le CA HT du mois (8 340,00) : gants 3 790,00. Obtenu : gants 3 900,00, l'avoir AV-1 (−110,00) n'est pas déduit ; la somme du top (8 450,00) ne correspond pas au CA HT affiché juste au-dessus (DashboardTests.Top_products_are_net_of_the_months_credit_notes) | Majeur | Corrigé (déployé) |
| REC-13 | Réception (impression) | 6 (R1) | Bon de réception imprimé : la colonne « Commandé » affiche 0 pour le 2ᵉ lot d'un même article (quantité attendue d'origine de la ligne, pas celle de la ligne de commande) | Mineur | Non corrigé (mineur, listé) |
| REC-14 | Ventes (bon de livraison) | 8–9 | Je prépare un BL au scan en prenant un lot non réservé par la commande, puis je valide. Attendu : le BL est validé. Obtenu (par intermittence) : « Stock insuffisant … lot GNT-2709 : disponible 21, demandé 30 » : la réservation libérée n'était pas celle du lot préparé (test `Delivery_proposal_follows_the_earliest_expiry_and_a_scanned_lot_splits_one_unit`) | Majeur | Corrigé (déployé) |
| REC-15 | Paramètres / Tiers | 1, 4 | Paramètres › Société (et fiche client / fournisseur) : je commence à saisir pendant que la fiche se charge (serveur lent juste après un déploiement). Attendu : ma saisie est conservée. Obtenu : elle est effacée à l'arrivée des données ; « Enregistrer » ne part pas (champs obligatoires vides) alors que le message « Logo enregistré » laisse croire que tout est enregistré (test `company profile: what is typed before the record arrives is kept`) | Majeur | Corrigé (déployé) |

## Écarts SCENARIO

| Étape | Ce que fait l'application | Correction proposée du SCENARIO |
|---|---|---|
| 6 (AF-1) | Une fois AF-1 imputé, FF-1 passe au statut « Partiellement payée » (reste dû 10 285,00) | Intégré au SCENARIO §6 |
| 12 (TVA) | TVA déductible du mois : 0,00 (HT 0,00). Le réglage « Déduction au paiement » (actif par défaut, règle marocaine) ne déduit la TVA d'une facture fournisseur qu'une fois payée, et FF-1 n'est pas payée à la fin du scénario (seul AF-1 est imputé). 1 335,00 n'est obtenu que sur la base des factures | Remplacer au §12 « TVA déductible 1 342 − 7 = 1 335,00 » par « 0,00 ce mois (FF-1 non payée, déduction au paiement) ; 1 335,00 si le réglage est désactivé ou une fois FF-1 réglée ». À trancher : garder le réglage par défaut ou faire payer FF-1 dans le scénario |

## Échecs restants de la dernière passe (2026-12-03, version 9d278f9) — non corrigés

Dernière passe automatique 01 → 12 après remise à zéro : **11 modules verts sur 12**. Les deux échecs restants viennent
des scripts de test, pas de l'application ; ils sont listés ici sans correction, à la demande.

| ID | Script | Description | Gravité | Statut |
|---|---|---|---|---|
| TST-01 ✅ corrigé 2026-12-04 | `frontend/e2e/demo/scenario.ts` (module 12) | La donnée attendue du « Top produits » pour les gants est restée à 3 900,00 ; l'écran affiche 3 790,00, valeur correcte nette de l'avoir (REC-12). Remplacer 3900 par 3790 | Mineur (test) | Ouvert |
| TST-02 ✅ corrigé 2026-12-04 | `frontend/e2e/journeys.spec.ts` (test REC-15) | Expression régulière mal échappée (`\s` écrit `s`) : le test s'arrête sur « Invalid regular expression » avant de vérifier la saisie. La correction REC-15 est déployée mais pas encore prouvée par ce test | Mineur (test) | Ouvert |

## Tour fonctionnel du 2026-12-04 (TOUR-01)

Déroulé : modules 01 → 12 du scénario (`pnpm demo:check`, tenant « Démo Guide » remis à zéro) + module 13 `frontend/e2e/demo/13-tour.spec.ts`
(produit à variantes taille × couleur, réception complète, niveaux et mouvements avec utilisateur, date et document d'origine).

| ID | Module | Description | Gravité | Test qui la reproduit | Statut |
|---|---|---|---|---|---|
| TOUR-01 | Produits | La fiche produit n'avait aucun moyen de saisir les attributs d'une variante (taille, couleur…) et **effaçait** ceux enregistrés à chaque « Enregistrer » (`attributes` envoyé vide). Bloquant pour les secteurs vêtements / chaussures et pour la grille taille × couleur du POS. | Majeure | `13-tour.spec.ts` étape 1 | Corrigé : attributs éditables par variante + « Générer une grille » (1 ou 2 attributs, une variante par combinaison, SKU dérivés) |
| TOUR-02 | Produits | « Générer une grille » prenait le SKU de base tel qu'il était à l'ouverture de la fiche (vide → `ART-…`) au lieu du SKU saisi juste avant. | Mineure | `13-tour.spec.ts` étape 1 | Corrigé : SKU lu au moment de « Générer » |
| TOUR-03 | Paramètres › Société | Deux boutons « Ajouter un logo » sur la même page (carte Société et bloc « Identité visuelle et secteur ») pour le même logo : ambigu, et faisait échouer le module 01 du scénario (puis 05 → 12 en cascade, comptes non créés). | Mineure | `01-utilisateurs.spec.ts` | Listée (script adapté : premier bouton) |

Résultat final (2026-12-04, version 15fb547, tenant guide remis à zéro) : **13 modules sur 13 verts** (`pnpm demo:check`).
Fiabilisation des scripts au passage : fenêtre ouverte uniquement (un menu déroulant fermé restait compté), clic de menu répété
jusqu'au changement d'URL, réponse de validation de réception relue par un GET. Chiffres vérifiés par le scénario : prix par liste et
paliers, CUMP et écarts de prix, FEFO, TVA, droit de timbre, soldes, tableau de bord ; module 13 : 4 variantes × 10 reçues, chaque
mouvement porte l'utilisateur, la date et le numéro de la réception.

Contrôle AR (RTL) + sombre des nouveaux écrans (caisse plein écran, tickets, Paramètres › Caisse, Journal d'activité, mouvements, onglets Historique) : RTL, aucune clé non traduite, pas de défilement horizontal, mode sombre OK, aucune erreur console.

| ID | Module | Description | Gravité | Statut |
|---|---|---|---|---|
| TOUR-04 | Journal d'activité (AR) | Résumés de lignes avec virgule latine dans une phrase arabe (« 10 Boîte من Gants nitrile M (boîte de 100), الحصة … ») | Mineure | Listée |
| TOUR-05 | Référentiels (AR) | Libellés de données saisis en français affichés tels quels en arabe : unité « Boîte », condition de paiement « 30 jours » (pas de nom arabe sur ces référentiels) | Mineure | Listée (champ « Nom en arabe » sur unités / conditions à prévoir) |
| TOUR-06 | Démo | Les données de démonstration sont validées sans utilisateur connecté : leurs entrées de journal et mouvements affichent « Système » | Mineure | Listée |
| TOUR-07 | Caisse (plein écran) | Écran « Caisse fermée » sans titre de page (h1) : lecteurs d'écran sans repère, et le module 11 du scénario ne trouvait pas « Vente comptoir » (12 en cascade) | Mineure | Corrigé : titre « Vente comptoir » pour lecteurs d'écran |

Passe finale (2026-12-04, version 2ecb437 avec POS magasin et journal d'activité, tenant guide remis à zéro) : **13 modules sur 13 verts**.

## Campagne de tests du noyau (TEST-01)

Tests unitaires et de propriétés (CsCheck) sur les règles de calcul du noyau, plus tests d'intégration ciblés.
Gravité : **critique** (données fausses ou perte d'argent sans contournement) · **majeure** (résultat faux, contournement possible) · **mineure** (écart de centimes, confort).

| ID | Gravité | Description | Cause | Correction |
|---|---|---|---|---|
| CORE-01 | majeure | Avec une session de caisse ouverte, un décaissement en espèces (paiement fournisseur, remboursement client) de 150,00 passait alors que le tiroir ne contenait que 100,00 : le solde théorique de la caisse devenait négatif (test `CashTests.A_cash_payment_out_cannot_take_more_than_the_drawer_holds`) | Seuls la sortie de caisse manuelle et le remboursement d'un retour au comptoir vérifiaient le contenu du tiroir ; l'enregistrement d'un paiement sortant en espèces ajoutait le mouvement sans contrôle | `cf4e856` : contrôle `CashBalance.CanPayOut` sur tout paiement sortant en espèces rattaché à une session (`CASH_INSUFFICIENT`) |
| CORE-02 | mineure | Une ligne de facture rendue en plusieurs avoirs peut être créditée de quelques centimes de plus que facturé : 3 × 0,05 HT, TVA 10 % → facture TTC 0,17 ; trois avoirs de 1 → 3 × 0,06 = 0,18. L'excédent reste en crédit client remboursable (tests `CoreInvariantTests.Partial_credit_notes_never_credit_more_than_the_invoice_line_amount` et `Three_separate_returns_of_one_invoice_line_credit_exactly_the_invoiced_amount`, marqués `Skip`) | Chaque ligne d'avoir est arrondie au centime pour elle-même (HT puis TVA) ; rien ne plafonne le cumul des avoirs au montant de la ligne de facture | Corrigé (TEST-02, décision D141) : chaque ligne d'avoir est plafonnée au reste HT / TVA de sa ligne de facture et le dernier retour d'une ligne crédite exactement ce reste ; tests ré-activés + test d'intégration `SalesJourneyTests.Credit_notes_of_one_invoice_line_never_credit_more_than_invoiced` |
