# Assise v02 — 28 septembre 2026

## Retour du créateur

La v01 reste jugée mal assise et peu propre. Ses tests de stabilité et ses animations ne valaient pas validation de la pose. Cette passe reprend le rapport corps/siège.

## Référence et comportement préservé

`docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §5 : emplacement fixe, rotation possible, interactions sur les joueurs. Le choix d'être assis et le mobilier sont des adaptations Unity. Aucun changement de règles, de cible, de caméra de jeu ou de visibilité privée.

## Modifications

- Banc existant ramené à68% de sa largeur et89% de sa hauteur : largeur environ82cm, assise environ50cm au lieu de56cm. Géométrie originale et matières conservées ; sources antérieures intactes.
- Bassin7cm plus en arrière et7cm plus bas que v01. Buste légèrement incliné vers le dossier, plutôt que tenu droit au bord.
- Les chevilles restent fixées à leurs appuis ; les mains suivent les cuisses. La respiration et les petits mouvements de36s sont conservés.
- Source : `art/blender/seated-life-v02/character-seated-life.blend`, personnage et siège réunis dans `character-and-seat-review.blend`. Script reproductible `tools/blender/build_seated_life_v2.py`.
- Ajout d'une vue de contrôle strictement de profil, uniquement via argument QA ; aucune modification de la caméra normale.

## Revue

Rendus Blender de profil et trois-quarts inspectés avant intégration : bassin au-dessus du plateau, cuisses soutenues sur leur partie arrière, buste plus proche du dossier. L'approbation artistique reste à recueillir ; ne pas présenter ces contrôles comme une validation du créateur.

## Livraison

Deux tests PlayMode SeatedLife réussis (`20260928T113251Z-a0768ef9`). Build Mac de démonstration `20260928T113322Z-e09fcce2`, captures réelles de profil et trois-quarts dans `artifacts/art/seated-life-v02/`. ZIP `artifacts/release/seated-demo-mac-v02/Demo-assise-corrigee-Mac.zip`. Démarrage direct hors ligne. Le manifeste source complet inclut les fichiers non suivis. La vue de profil Unity a été inspectée pour vérifier la relation du corps au siège ; la caméra de test n’est pas la caméra du joueur.
