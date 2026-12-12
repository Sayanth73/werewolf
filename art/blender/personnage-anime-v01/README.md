# Prototype de personnage allégé et animé

Date : 25 septembre 2026. Essai demandé par le créateur : « fais le reste pour voir ».

## Fichiers à ouvrir

- `personnage-assis-anime.blend` : scène modifiable, personnage articulé, banc et éclairage de démonstration. Lecture de la timeline, images 1 à 72 à 24 images/seconde.
- `personnage-assis-anime.glb` : personnage, textures, squelette et clip `Seated_Idle_3s`. Le banc et le studio ne font pas partie de cet export.
- `apercu-personnage-anime.mp4` : aperçu vidéo de trois secondes, respiration et petits mouvements de tête.
- `02-personnage-assis.png` : rendu principal ; `03-controle-profil-assis.png` et `04-controle-face-assis.png` : vues de contrôle.
- `personnage-allege-base.blend` : base debout allégée, sans squelette.

## Changements réalisés

Le GLB original est conservé. Une copie a été mise à une hauteur de 1,80 m, les sommets superposés ont été soudés, puis les triangles simplifiés. Le personnage passe de **1 499 894 à 80 000 triangles**, soit **94,67 % de réduction**. Les UV et les trois textures 4096 × 4096 ont été conservés.

Le squelette comporte 22 os. La pondération automatique a été limitée aux quatre influences les plus fortes par sommet, puis renormalisée. Les 39 980 sommets de la copie Blender sont pondérés. La pose assise abaisse le bassin, plie jambes et bras et conserve les pieds au sol. L’animation de repos combine une respiration légère et une petite rotation de tête ; il n’y a pas d’animation faciale ni de doigts individuels.

Le banc est une géométrie de présentation créée pour cet essai. Les vêtements et les textures du personnage proviennent du GLB fourni, pas d’une nouvelle modélisation originale dans Blender.

## Vérification effectuée

- Rendus du personnage debout, assis de face, de profil et de trois-quarts.
- Comparaison de 5 000 points de la source avec le maillage simplifié : écart au 95e percentile d’environ 0,221 mm, maximum échantillonné de 0,575 mm. Ce sondage n’est pas une borne mathématique sur toute la surface et ne mesure pas les erreurs de texture.
- Aucune absence de poids ; quatre influences au maximum par sommet.
- Réimport du GLB exporté dans Blender : 22 os, clip animé et trois textures empaquetées présents.
- Comparaison de la géométrie animée après réimport aux images 1, 19 et 55 : écart maximal échantillonné d’environ 0,001 mm.
- Mouvement mesuré pendant le clip ; pose des images 1 et 72 identique sur les points sondés.

Rapports détaillés : `mesh-report.json`, `rig-report.json`, `export-verification.json`.

## Limites de cet essai

La réduction par effondrement de triangles n’est pas une retopologie manuelle adaptée aux muscles et aux vêtements. Le bas de la chemise, la taille et les plis comprimés demandent encore un travail de déformation. Les mains restent solidaires de leurs os de main ; les yeux et la bouche n’ont pas de contrôles indépendants. Le maillage constitue donc une preuve de travail pour la pose assise, sans validation des autres mouvements ou des performances de 12 personnages dans Unity.

Les textures restent en 4K ; aucun nouveau transfert des détails du modèle dense vers des textures n’a été effectué. La réduction de poids du fichier est donc moins forte que celle du nombre de triangles. Aucun logiciel, service payant ou projet Unity n’a été ajouté pour cet essai.

## Sources et reproduction

Source : `../../../fe0de09cab0d9897136d2a88286e35b6.glb`. SHA-256 : `2fa47ad0dd0eeddfb35e7ed78ec8375ea8d6f138b649f678d716a9b17d296851`.

Scripts : `tools/blender/prepare_villager_mesh.py`, `tools/blender/rig_imported_villager.py`, `tools/blender/build_villager_animation_demo.py`. Blender utilisé : 5.2.2 LTS. La vidéo est assemblée à partir des rendus de la scène Blender avec FFmpeg ; ce n’est pas une vidéo générée depuis une image par IA.
