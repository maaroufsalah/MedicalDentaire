---
module: apparence
titre: Apparence — palettes de couleurs de l'application, mode clair et mode sombre
rôles: [administrateur, magasinier, responsable-stock, acheteur, commercial, caissier, comptable, livreur]
mots-clés: [apparence, palette, couleurs, thème, vert médical, bleu, orange, bleu nuit, turquoise, violet, ardoise, graphite, mode sombre, mode clair, barre latérale, palette de la société, personnaliser, lisibilité, contraste]
langue: fr
mis_à_jour: 2026-12-04
---

# Apparence

## 1. À quoi il sert
Chaque utilisateur peut choisir les couleurs de l'application (barre latérale, boutons, graphiques) parmi des palettes prêtes à l'emploi, sans rien changer à son travail. L'administrateur fixe la palette de la société et peut imposer cette palette à tout le monde.

- Le réglage est personnel : il suit l'utilisateur sur tous ses appareils.
- Le site public et la page de connexion ne changent pas : ils gardent la couleur de la marque réglée dans Paramètres → Société.
- Les couleurs qui ont un sens (vert « Reçue », orange « Écart », rouge « Annulée », bleu « Confirmée ») restent les mêmes dans toutes les palettes.

## 2. Concepts clés
- **Palette** : un jeu de couleurs complet, prévu à la fois en clair et en sombre. Huit palettes : **Vert médical** (palette d'origine), **Bleu**, **Orange**, **Bleu nuit**, **Turquoise**, **Violet**, **Ardoise**, **Graphite**.
- **Barre latérale sombre** : avec **Orange**, **Bleu nuit**, **Turquoise** et **Violet**, le menu de gauche est foncé même en mode clair ; l'application affiche alors le logo prévu pour fond sombre.
- **Palette de la société** : celle que voit tout utilisateur qui n'a rien choisi. Par défaut, **Vert médical**.
- **Mode clair / sombre** : réglé à part par le bouton lune / soleil ; chaque palette existe dans les deux modes.

## 3. Procédures pas à pas

### Choisir sa palette
1. En haut à droite, cliquez l'icône palette (à côté de la langue et du bouton lune / soleil). Sur téléphone : cliquez votre avatar, puis **Apparence**.
2. Le panneau **Apparence** s'ouvre. Passez la souris sur une palette : tout l'écran prend ses couleurs pour l'essayer.
3. Cliquez la palette voulue : elle est cochée et enregistrée tout de suite (pas de bouton **Enregistrer**).
4. Pour essayer le mode sombre, utilisez le bouton à côté de **Mode clair / sombre** dans le panneau.
5. Pour revenir aux couleurs choisies par la société : **Revenir à la palette de la société**.

Le même panneau est disponible dans l'écran de caisse (icône palette dans la barre du haut).

### Régler la palette de la société (administrateur)
1. Menu **Paramètres › Société**, carte **Palette de couleurs de l'ERP**.
2. Cliquez la palette voulue.
3. Activez ou désactivez **Laisser chaque utilisateur choisir sa palette**.
4. Cliquez **Enregistrer la palette**. Message : « Apparence enregistrée ».

## 4. Règles métier et exemples
- Palette affichée = choix de l'utilisateur **si** la société le permet, sinon palette de la société, sinon **Vert médical**.
- Exemple : la Clinique Atlas règle la palette de la société sur **Ardoise**. Karim (Magasinier) n'a rien choisi : il voit **Ardoise**. Salma (Commerciale) a choisi **Bleu** : elle voit **Bleu**.
- Si l'administrateur désactive **Laisser chaque utilisateur choisir sa palette** : Karim et Salma voient **Ardoise** dès le prochain affichage, l'icône palette et l'entrée **Apparence** disparaissent. Le choix de Salma (**Bleu**) est conservé : il revient si l'option est réactivée.
- Lisibilité : chaque palette est vérifiée automatiquement (contraste du texte au moins 4,5 fois supérieur au fond, règle d'accessibilité WCAG AA), en clair et en sombre.

## 5. Statuts et transitions
| Situation de l'utilisateur | Palette affichée |
|---|---|
| N'a rien choisi | Palette de la société |
| A choisi une palette, choix autorisé | Sa palette |
| A choisi une palette, choix désactivé par l'administrateur | Palette de la société |
| A cliqué **Revenir à la palette de la société** | Palette de la société |

## 6. Permissions
- Choisir sa propre palette : tout utilisateur connecté (sauf si la société l'interdit).
- Voir la carte **Palette de couleurs de l'ERP** : droit de consulter les paramètres.
- Modifier la palette de la société et l'option de choix : droit de gérer les paramètres (administrateur). Chaque modification est inscrite au **Journal d'activité** (ancienne et nouvelle palette).

## 7. Erreurs fréquentes
| Ce que vous voyez | Cause | Solution |
|---|---|---|
| L'icône palette n'apparaît pas | La société impose sa palette | Demandez à l'administrateur d'activer **Laisser chaque utilisateur choisir sa palette** |
| Sur téléphone, pas d'icône palette dans la barre du haut | Place réservée à la recherche | Avatar → **Apparence** |
| Le site public n'a pas changé de couleur | Normal : le site garde la couleur de la marque | Paramètres › Société → **Couleur principale** |
| Ma palette a changé toute seule | L'administrateur a imposé la palette de la société | Rien à faire, ou demander à réactiver le choix |

## 8. Liens avec les autres modules
- [Paramètres](parametres.md) : la carte **Palette de couleurs de l'ERP** est sur la page Société, avec les logos de l'**Identité visuelle**.
- [Site vitrine](site-vitrine.md) : couleur de la marque, indépendante des palettes.
- [Caisse comptoir](caisse-comptoir.md) : même panneau **Apparence** dans l'écran de caisse.
- [Journal d'activité](journal-activite.md) : trace des changements de palette de la société.

## 9. FAQ
**Changer de palette change-t-il quelque chose aux documents imprimés ?** Non. Les PDF (devis, factures, bons de livraison) gardent leur mise en page et le logo de la société.

**Mes collègues voient-ils ma palette ?** Non, le choix est personnel. Seule la palette de la société s'applique à tous ceux qui n'ont rien choisi.

**Quelle palette choisir pour un écran de caisse très éclairé ?** **Graphite** ou **Bleu nuit** en mode clair offrent les contrastes les plus forts.

**Le choix suit-il sur un autre ordinateur ?** Oui, il est enregistré sur votre profil et s'applique dès la connexion.
