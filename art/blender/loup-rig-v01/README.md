# Loup fourni — première préparation à l’animation

Source utilisateur : `/Users/sayanth/Desktop/werewolf/loup.glb`, conservée sans modification. Cette version n’est pas une création intégralement modélisée par l’agent. Fichier de travail : `loup-rig-v01.blend`, textures embarquées.

## Livraison

- Copie ramenée de 1 493 564 à 100 000 triangles ; hauteur de travail 2,10 m. Décimation avec conservation des UV, pas retopologie de production.
- Squelette FK de 37 os : racine, bassin, colonne, poitrine, cou, tête, mâchoire, bras, mains, quatre commandes de griffes par main, jambes digitigrades, pieds, oreilles et queue en quatre segments.
- Intérieur sombre et langue séparés ; correction de leurs volumes après inspection de profil. Dents d’origine conservées. La forme neutre reste un rictus ouvert : ce n’est pas une bouche complètement fermable ni un système de visèmes complet.
- `Wolf_Body > Shape Keys > MouthOpen` : ouverture complémentaire limitée à huit degrés. Langue et intérieur suivent par pilotes. Ne pas cumuler cette commande et une rotation de mâchoire pour la même ouverture.
- Animation de revue 1–120, 24 i/s : petits mouvements du haut du corps, tête, bras, oreilles et queue, ouverture de bouche. Aucun cycle de marche ajouté.
- `apercu-animation.mp4` : 48 rendus, 12 i/s, quatre secondes, corps puis bouche. Présentation accélérée de l’essai, sans son ; ce n’est pas une synchronisation micro dans Unity.

## Vérification et limites

Rendus repos et mouvement inspectés. 49 964 sommets, zéro sommet sans poids, erreur maximale de normalisation 4,47e-8 ; cinq poses évaluées sans coordonnées invalides. Voir `rig-report.json`. Ces contrôles ne valident pas toutes les amplitudes ni un rig de production. Les griffes ont une commande par doigt, sans phalanges indépendantes ; les yeux restent intégrés au maillage et les pieds n’ont pas de commandes IK. Les détails dentaires et la fermeture complète restent à reprendre si nécessaires après avis visuel.

Le premier lancement de Blender en arrière-plan a échoué au démarrage. Les rendus livrés ont ensuite été produits avec succès dans Blender ouvert via MCP.

## Référence de fonctionnement

`docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/03-roles-loups-et-solitaires.md`, §2 **Loup-Garou**, « Informations » : apparence de loup et reconnaissance entre membres durant la nuit. À préserver lors de l’intégration. Cette livraison ne touche aucun code Unity, masque de visibilité, vote ou canal privé. Aucun remplacement de l’avatar dans le jeu n’est revendiqué.

## Reproduction

Dans une scène Blender isolée nommée `Loup_Inspection`, importer `loup.glb` (objet `node_0`), puis exécuter les scripts de `tools/blender/` dans l’ordre : `build_wolf_rig_v01.py`, `finish_wolf_rig_v01.py`, `refine_wolf_mouth_v01.py`, `finalize_wolf_rig_v01.py`. `render_wolf_review_v01.py` produit les quatre images.

Référence technique consultée : [Blender — Armature Deform Parent](https://docs.staging.blender.org/manual/en/latest/animation/armatures/skinning/parenting.html). Les poids de cette étude sont calculés par régions anatomiques et distances, puis corrigés pour la mâchoire ; aucune réussite d’un auto-rig automatique n’est prétendue.

Avis esthétique du créateur encore ouvert. Pas d’intégration Unity dans cette passe.
