# Phase 1 — Repères du dépôt

Relevé du 25 septembre 2026. Aucun projet Unity ni patron C# existant : ne pas inventer de conventions déjà éprouvées. Les prochains fichiers Unity sont de nouvelles implémentations ; les analogues ci-dessous concernent le pipeline artistique.

| Travail à planifier | Analogue réel à lire | Réutilisation et limite |
|---|---|---|
| Préparer une copie assise du personnage | `art/blender/personnage-rig-v02/README.md`, `tools/blender/build_villager_rig_v2.py` | Rig actuel de 65 os, dont 53 déformants et 12 contrôles ; garder les noms et la provenance utiles. Ne pas reconstruire le personnage ni écraser les fichiers source et `-live.blend`. |
| Choisir le maillage de jeu | `tools/blender/prepare_villager_mesh.py`, rapports sous `art/blender/personnage-anime-v01/` | Proxy de l’ordre de 80 000 triangles, textures et UV conservés ; checksum source, inventaire et mesures avant/après. Ce proxy n’est pas une retopologie finale validée. |
| Contrôler les pondérations | `weight_check`, `trim_weights`, `refine_neck_weights` dans `tools/blender/build_villager_rig_v2.py` | Contrôles existants : aucun sommet non pondéré, maximum 4 influences, normalisation. Compléter par des vues de l’assise et des vêtements ; une mesure numérique ne prouve pas une belle déformation. |
| Préparer tête/cou et export animé | `gaze_driver` dans le même script, `tools/blender/check_villager_ik_v2.py`, `art/blender/personnage-rig-v02/ik-review/README.md` | Les drivers/IK Blender ne sont pas une API Unity. Cuire les transformations requises dans les clips exportés et vérifier leur import réel. Les limites du cou ne doivent jamais limiter la caméra à 360°. |
| Créer le décor | `docs/art/VILLAGE-BRIEF.md`, `docs/art/ASSET-WORKFLOW.md`, première planche approuvée | Nouveau travail Blender, sources et provenance conservées. Aucun modèle de pack ni texture de banque. Les études procédurales de personnage rejetées ne sont pas une référence de qualité. |
| Produire une preuve reproductible | Rapports JSON et rendus de contrôle des scripts Blender existants | Identifier source, export, paramètres et résultat observé ; distinguer test passé, mesure, proposition et contrôle encore à faire. |

L’exécuteur lira les fichiers existants avant toute adaptation. Plusieurs assets et scripts issus des travaux précédents sont encore non suivis par Git ; ne pas les supprimer, les écraser ni les ajouter globalement pour nettoyer l’état du dépôt. Définir un stockage des sources lourdes à partir de leur inventaire réel avant tout envoi distant ; ne pas ajouter les `.blend` dans `Unity/Assets/` pour les importer automatiquement.

Frontières proposées pour le nouveau projet : sources sous `art/blender/`, exports consommables par Unity sous le futur projet `Unity/`, résultats de builds et tests hors des sources, logique locale sans réseau ni rôles pendant cette phase. Le plan fixe les noms exacts et les dépendances.
