# Yeux du loup — v03

Demande du créateur : remplacer les yeux flous du modèle original sans réduire la qualité du personnage. Livraison artistique à juger, sans approbation esthétique implicite.

`loup-yeux-v03.blend` conserve les 1 493 564 triangles du corps source et le squelette transféré en v02. Le fichier utilisateur `loup.glb` est inchangé. Cette version est lourde et n'est pas une optimisation pour Unity.

Deux surfaces oculaires convexes distinctes sont placées dans les orbites, sous les sourcils. Iris ambrés avec variation radiale, pupilles sombres et reflets modérés. Un masque de matériau local remplace les anciens détails brouillés du contour des yeux. Les textures du reste du personnage sont conservées ; l'essai de recoloration du nez de v02 a été retiré. La bouche articulée et la langue de travail sont conservées.

Les yeux suivent l'os Head. Aucun nouveau système de regard indépendant ni de clignement n'est revendiqué. Les surfaces oculaires ne constituent pas des globes complets : avant de leur ajouter une rotation indépendante, il faudra compléter les volumes et les paupières.

Rendus Blender inspectés : `face.png`, `trois-quarts.png`, `regard-tourne.png` (pose 30). `avant.png` reprend exactement le même cadrage et la même lumière que `trois-quarts.png`, avec le matériau d'origine et les nouveaux yeux masqués. 900 × 1050, Cycles, 32 échantillons. Ce sont des rendus 3D, pas des images retouchées ou générées pour masquer le résultat.

Scripts préparatoires : `tools/blender/repair_wolf_face_v02.py`, `wolf_eyes_v03.py`, `wolf_eye_socket_v03.py`. Le fichier Blender conserve les ajustements finaux de couleurs radiales et la source éditable des matériaux.

Référence de comportement : `docs/REFERENCE-LOUPGAROU.md` puis `docs/reference-plugin/03-roles-loups-et-solitaires.md`, §2, Informations. La reconnaissance des loups et leur apparence restent privées selon la phase. Aucun fichier Unity ni règle de visibilité n'a été modifié. Aucune intégration dans le jeu dans cette livraison.
