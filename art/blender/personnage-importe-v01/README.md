# Inspection du personnage GLB fourni

Date : 2026-09-25.

Source : `../../../fe0de09cab0d9897136d2a88286e35b6.glb`, fournie par le créateur. Le service de génération et ses paramètres ne sont pas déduits des métadonnées de ce fichier. L’original a été conservé ; sa géométrie et ses matériaux sont importés sans modification dans `personnage-importe.blend`.

## Résultat vérifié dans Blender

- Import réussi avec Blender 5.2.2 LTS.
- Un objet maillé, 867 355 sommets et 1 499 894 triangles.
- Une couche UV et un matériau.
- Trois textures intégrées de 4096 × 4096 : couleur, normales et texture combinée métal/rugosité. Elles sont empaquetées dans le fichier Blender.
- Aucun squelette, aucune animation et aucune clé de forme.
- Hauteur dans le repère mondial : environ 1,145 unité ; l’échelle du futur personnage de jeu reste à définir.
- Source : 78 962 580 octets, SHA-256 `2fa47ad0dd0eeddfb35e7ed78ec8375ea8d6f138b649f678d716a9b17d296851`.

## Aperçus du modèle réel

Les PNG sont rendus depuis la géométrie et les textures du GLB avec Cycles, une lumière de studio neutre et des caméras orthographiques. Ils ne sont pas de nouvelles illustrations générées par IA.

- `view-01-y-negative.png` : face.
- `view-02-y-positive.png` : dos.
- `view-03-three-quarter.png` : trois-quarts avant.
- `view-04-side.png` : profil.

La silhouette, les vêtements et les mèches reprennent les références. Les détails de surface apparaissent plus sobres dans ce rendu neutre. L’import n’implique aucune validation artistique du créateur.

## Travail restant avant un personnage animé de jeu

Créer une version de géométrie adaptée à l’animation et au rendu de plusieurs personnages, préserver les détails dans les textures, puis créer un squelette et régler les déformations. La bouche, les yeux et les mains devront faire l’objet d’une inspection rapprochée avant de choisir le travail nécessaire aux expressions. Aucun de ces travaux ni aucune intégration Unity n’a été entrepris ici.

Les compteurs et la provenance de l’import sont consignés dans `inspection.json`. La scène d’inspection peut être reproduite avec `tools/blender/inspect_imported_glb.py`.
