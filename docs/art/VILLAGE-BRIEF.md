> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Village médiéval — préparation du décor

27 septembre 2026. Brief actualisé après les photos et retours du créateur.
Le décor est intégré dans Unity ; les itérations sont présentées dans `../DEMO-VILLAGE.md`.

Les choix détaillés approuvés figurent dans le [contexte de phase 1](../../.planning/phases/01-prendre-place-autour-du-feu/01-CONTEXT.md), prêt pour la planification.

Première proposition d'ambiance : [`concepts/03-village-et-place-v1.png`](concepts/03-village-et-place-v1.png), générée depuis la planche artistique approuvée. Voir le [prompt et ses limites](concepts/03-village-et-place-prompt.md). Les bancs du concept ne constituent pas le plan de placement ; le schéma interactif illustre le nombre exact.

## Demande du créateur

- Continuer avec le personnage existant comme base.
- Créer un village médiéval stylisé assez grand, cohérent avec ce personnage.
- Adapter le nombre de bancs aux participants.
- Conserver **6 à 12 joueurs** pour le début ; 24 était uniquement un exemple.
- Réaliser plus tard les apparences et accessoires spécifiques aux rôles.

## Direction retenue

**Nouveau retour sur le sol v7 :** le créateur juge la direction plus proche,
mais le sol reste trop parfait et pas humain. Il demande plusieurs itérations
et une génération aléatoire avec beaucoup d'éléments différents. Le générateur
doit faire varier réellement la pose, les tailles, les silhouettes, les joints,
les cassures et les zones d'usure, sans longues rangées continues ni biseau
identique sur chaque pierre. Conserver chaque variante avec sa graine pour
pouvoir la reproduire et la comparer en captures réelles depuis les bancs.
Cette demande ne vaut pas approbation du sol v7.

**Retour prioritaire suivant — « ajoute de l'humain » :** la densité est appréciée,
mais les rangées trop droites et le pavage neuf sont refusés. Donner à chaque
parcelle un angle de façade et une profondeur propres, avec des retraits subtils
et des limites mitoyennes conservées. Éviter le désordre aléatoire : les maisons
doivent sembler construites successivement. Le sol porte des zones affaissées,
des pierres ébréchées, des fissures et des reprises de pavage. Ces marques doivent
être visibles depuis les bancs, y compris au centre, sans perturber les contacts
des personnages ni ajouter de cible interactive. Les photos restent des références
d'organisation, pas de réalisme.

**Précision prioritaire du 27 septembre :** maisons très serrées et mitoyennes,
formant des îlots autour d'une place intime. Deux ou trois ruelles étroites y
débouchent ; l'implantation actuelle en utilise trois. Les photos fournies sont
une référence de densité et de superposition des volumes uniquement. Conserver
le rendu cartoon, les commerces distincts et les traces d'activité interrompue
sans PNJ. Éviter les pavillons isolés et la répétition d'une maison autour du feu.
Voir `VILLAGE-ITERATION-2026-09-27.md` et `references/`.

Le cercle de feu se trouve au cœur du village, sur une place intime encadrée
par les maisons. Une auberge et des ruelles laissant apercevoir la suite du village
donnent de la profondeur depuis les places assises. Les façades sont à colombages,
avec poutres apparentes, enduit clair et soubassements en pierre. Le sol est fait de
pavés anciens irréguliers, avec un peu d'herbe entre les pierres et sur les bords.

Ces choix de composition sont approuvés. Le clocher et la lisière de forêt restent
des pistes du premier concept, sans obligation de les réaliser ; les dimensions
et l'implantation précise relèvent des itérations artistiques, sans approbation implicite.

Construire les éléments originaux dans Blender sous forme de modules réutilisables
et modifiables. Détailler d'abord ce que les joueurs voient autour du feu, puis les
rues et façades plus lointaines. Le cadrage actuel reste un jeu assis ; un village
visuellement vaste ne promet pas d'exploration libre ni d'intérieurs visitables.

La lumière suit le cycle de la partie : nuit sombre, aube et jour, avec transitions
progressives de quelques secondes dans les deux sens. La nuit, le feu éclaire
doucement le cercle tandis que le village reste très sombre. Le joueur voit son
corps en baissant les yeux et dispose d'une caméra stable à 360°, sans repère
central pendant l'observation. Les effets des yeux fermés et les permissions de
vision des rôles seront précisés avec les phases de jeu concernées.

## Places autour du feu

Créer un modèle de petit banc d'une place, puis instancier exactement N bancs et
N emplacements d'avatars au lancement, pour N participants entre 6 et 12.
Les bancs se répartissent autour du feu et sont orientés vers le centre.
Le rayon du cercle peut croître légèrement avec N pour préserver l'espacement.
Il n'y a pas de rangée fixe de 24 bancs dont la majorité resterait vide.

Dans Unity, la disposition retenue et l'association joueur/place devront être
identiques pour tous les clients. Chaque place garde un identifiant stable pendant
la partie : aucune recomposition du cercle après élimination ou déconnexion.
La présentation d'une place dont l'occupant est éliminé reste à préciser.
Les règles de reconnexion restent une décision réseau distincte.

Les rayons exacts seront réglés dans la scène à hauteur des yeux du personnage
assis, en contrôlant les visages, les directions de regard, le feu et les contacts
entre bancs. Le schéma interactif est une illustration spatiale, pas une échelle
de production validée ni une implémentation réseau.

## Personnages et rôles

Le même avatar neutre peut servir aux premiers essais avec des variantes visuelles
indépendantes du rôle secret. Le fonctionnement des cinq rôles retenus peut être
développé avant leurs animations et accessoires définitifs.

Le premier jalon comprend Villageois, Loup-Garou, Voyante, Sorcière et Petite Fille,
avec le Capitaine. **Le Chasseur n'en fait pas partie** : son fusil peut venir lors
de l'ajout du rôle. Une transformation visible de loup-garou sera montrée uniquement
aux observateurs autorisés, suivant les règles de visibilité ; elle ne devra pas
révéler un rôle caché aux autres joueurs.

## Parcours initial (historique)

1. Préparer le plan de phase 1 depuis le contexte approuvé ; définir une vue de la
   place avec le personnage pour régler le niveau de détail et l'échelle.
2. Construire dans Blender le feu, le banc réutilisable et quelques façades proches,
   puis contrôler les configurations à 6 et à 12 places.
3. Passer à la scène jouable Unity de la phase 1 : s'asseoir, regarder autour de soi,
   puis poursuivre vers salons, cycle de jeu et communications selon la feuille de
   route approuvée. Ajouter les autres quartiers et la finition progressivement.

Sources de cadrage : `.planning/PROJECT.md`,
`.planning/research/FIRST-MILESTONE-PROPOSAL.md`, `docs/REFERENCE-LOUPGAROU.md`.

## Référence et contrôles permanents

Précision du 27 septembre après v9 : le créateur demande des variations de niveau et de légères pentes, perceptibles mais discrètes, comme un vieux sol de rue. Le relief doit évoluer progressivement sur plusieurs pierres et conserver des appuis stables sous le feu et les bancs. La variation des formes seule ne répond pas à cette demande. Contrôler les vues assises jour/nuit et la continuité pierre/joint/terre.

Après v10, appliquer aussi l'ensemble de la recherche : trajets d'usure liés aux usages, joints partiellement enfouis, familles de pierres distinctes, petites réparations regroupées et contraste subordonné aux avatars. Une modification du relief seule ne satisfait pas cette demande. Voir la matrice conseil/application/contrôle de `VILLAGE-ITERATION-2026-09-27.md`.

`docs/REFERENCE-LOUPGAROU.md` puis chapitre04 §§1–2,5 : décor public, sièges et rotations conservés, aucune cible ou information de rôle ajoutée. référence visuelle validée s'applique aux repères visuels et à toutes les interfaces ; vérifier les rendus réels, les transitions et les textes 100/150 %. Voir `../DEMO-VILLAGE.md` pour la livraison actuelle et ses limites.

Retour v11 : le créateur ne perçoit pas la terre, l'herbe ni l'usure par passage ; le sol paraît toujours aligné et plat. Pour v12, remplacer la variation surtout contenue dans les joints par des portions de pavage manquantes laissant une terre brune visible, regrouper de vraies touffes aux endroits peu fréquentés, et créer de larges variations de niveau autour du cercle. Juger depuis les sièges. Les sources et les statistiques seules ne prouvent pas le résultat artistique.

Retour après v13 : le créateur demande un ciel en adéquation avec la DA et un arrière-plan crédible derrière les maisons. Direction de la passe v14 : ciel plus dessiné et calme, maisons prolongeant les ruelles au-delà des axes actuels, collines continues et bois en masses successives. Ne pas modifier les règles, la vue jouable, le sol ni les choix de lumière publique progressive.
