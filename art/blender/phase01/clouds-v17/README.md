# Nuages originaux v17

Quatre volumes créés par `tools/blender/build_cloud_atlas.py`, source modifiable `cloud-groups.blend`. Le rendu `cloud-shape-preview.png` montre uniquement les formes sous un éclairage d’étude ; ce n’est pas la couleur finale du jeu.

Atlas Unity : `Assets/Art/Textures/Clouds/cloud-normals.png`,2048×2048, RGBA linéaire. RGB = normale monde Blender×0,5+0,5 ; A = couverture. Caméra orthographique vers +Y, Z vertical. UV origine bas-gauche : (0,0) Broken updraft ; (1,0) Low torn bank ; (0,1) Tall crown ; (1,1) Broad horizon. Le matériau Unity doit conserver sRGB désactivé et le format RGBA, sans conversion en normale tangentielle.

Le shader réoriente ces normales selon l'emplacement du nuage et utilise la direction publique du soleil. Les volumes ont été itérés après inspection : comblement des trous puis raccord des renflements avant. Aucune animation de déplacement ni ray tracing temps réel.

Référence plugin04 §§1–2,5 : décor public, sans effet sur visibilité privée, places ni clic. Apple Design §§14,16–17 : fond statique, lisibilité et inspection dans le vrai Player. Voir `docs/DEMO-VILLAGE.md` pour la livraison ; approbation artistique non présumée.
