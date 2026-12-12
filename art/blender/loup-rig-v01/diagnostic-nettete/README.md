# Diagnostic de netteté — 29 septembre 2026

Retour utilisateur : visage paraissant pixelisé. Comparaison avec caméra et éclairage identiques en 1200 × 1400, 64 échantillons Cycles, pose initiale.

Constats visuels : l’aperçu vidéo précédent était limité à 480 × 540. Le fichier source non allégé présente déjà des détails de texture flous/irréguliers autour des yeux, du nez et des lèvres. Les textures intégrées sont de 4096 × 4096 pour l’ensemble du personnage, avec interpolation linéaire. L’allègement uniforme de 1 493 564 à 100 000 triangles ajoute des facettes visibles au museau, aux sourcils et aux mèches. Il a été trop agressif pour ces gros plans.

Les deux PNG isolent le changement de géométrie, à l’exception de l’intérieur de bouche ajouté dans la copie articulée. Le diagnostic ne constitue pas une réparation du modèle. Suite recommandée : préserver davantage la géométrie du visage puis reprendre localement les textures du nez, des yeux et des lèvres ; produire les futures vidéos en résolution supérieure. Un simple agrandissement d’image ne restaure pas ces détails.

Référence : docs/REFERENCE-LOUPGAROU.md puis docs/reference-plugin/03-roles-loups-et-solitaires.md §2, Informations. Conserver la visibilité privée du loup ; aucun code ni paramètre Unity modifié. Fichier loup.glb et source du rig inchangés par cette comparaison.
