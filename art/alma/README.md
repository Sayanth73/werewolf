# Alma au Moulin des Lucioles

**[Intégration Unity V17](INTEGRATION-UNITY.md)** — La version réseau et sa procédure de vérification sont documentées séparément. Les images et essais ci-dessous conservent les étapes antérieures.

![Alma tient sa lanterne](rendus/Lanterne.jpg)

**Deux poses reconstruites et animées pour la revue artistique.** La scène complète de la première sculpture n’a pas pu être récupérée. Les [images de référence](references/) en conservent le souvenir. Les nouvelles formes du visage, la coiffure et les vêtements ont été reconstruits autour des [études des mains et des pieds](modeles/etudes/). Les images de la première version ne servent pas de textures.

| Pose | Rendu | Blender 4.3 | GLB animé | FBX pour essai |
| --- | --- | --- | --- | --- |
| Lanterne, respiration | [En pied](rendus/Debout.jpg) | [Debout.blend](modeles/Debout.blend) | [Idle](modeles/Debout.glb) | [Debout.fbx](modeles/Debout.fbx) |
| Conseil, désignation | [À table](rendus/Assise.jpg) | [Assise.blend](modeles/Assise.blend) | [Vote](modeles/Assise.glb) | [Assise.fbx](modeles/Assise.fbx) |

Les scènes Blender incluent le studio de rendu. La table et la chaise accompagnent le GLB assis et restent hors du FBX. La hauteur du sol est de 0 m debout et de 0,28 m dans le repère de la scène assise. Le plateau de table est à 1,025 m. Les deux poses ont des maillages de repos distincts. Aucune animation de transition debout-assise n’est incluse.

## Ce qu’on peut vérifier

- Ouvrir la scène et lancer la lecture de 1 à 72 à 24 images par seconde. Les deux poses ont 30 phalanges articulées, 52 os pour la pose assise et un os de plus pour la lanterne. Pendant le vote, l’index gauche monte de 16,5 cm et revient au point de départ.
- Comparer [le portrait](rendus/Portrait.jpg), [les yeux fermés](rendus/Clin.jpg) et [la mâchoire ouverte](rendus/Ouvert.jpg). Neuf commandes de déformation sont réparties sur les maillages du visage. Les clignements et les sourcils sont séparés à gauche et à droite. L’ouverture de la bouche laisse les narines fixes. Les clips utilisent des expressions légères. Aucune voix ni vidéo de dialogue n’est publiée.
- Consulter les [mesures](controles/mesures.txt) et le [contrôle du mouvement](controles/rig.txt). Pour les deux poses, la peau de chaque avant-bras et de sa main forme une surface fermée. Le test d’auto-intersection couvre les 72 images du bras gauche au vote et trois images pour la prise de lanterne. Le contrôle du contact avec la table se fait par rapport au plan du plateau.
- Les deux GLB ont passé [le validateur Khronos](controles/gltf.txt). Les six fichiers ont été [rouverts dans Blender](controles/relecture.txt). Le modèle debout compte 166 604 triangles et le modèle assis 147 424 hors mobilier. Les [rendus](rendus/) utilisent une sculpture plus dense et un éclairage de studio. Les [sources](atelier-entier/) permettent de les régénérer.

## Limites dans le jeu

Ces fichiers sont destinés à la revue. Unity et le multijoueur n’ont pas été testés ici. L’apparence des matériaux, la performance avec plusieurs personnages et le raccord du geste restent à vérifier dans le moteur. Le pilote actuel du jeu pointe avec le bras droit. Alma utilise sa main gauche. Le [banc Unity](atelier-entier/unity/LIRE.md) est isolé du projet.

La référence fonctionnelle est [REFERENCE-LOUPGAROU](../../docs/REFERENCE-LOUPGAROU.md), puis le [chapitre 01](../../docs/reference-plugin/01-cycle-votes-et-victoire.md) §4 et le [chapitre 04](../../docs/reference-plugin/04-visibilite-chats-et-interactions.md) §2, §4 et §5. Le geste illustre une désignation. Il ne choisit pas de cible, ne vote pas et ne lit aucune donnée de rôle. Les fichiers du jeu restent inchangés.
