# Bouche v04 — correction des joues et des replis, 28 septembre 2026

Demande du créateur : corriger le candidat v03, en particulier la pose O. La passe reste une étude Blender avant remplacement Unity, conformément au parcours proposé et autorisé. Aucun changement de jeu ni clôture de phase.

## Référence et invariants

`docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5,8 : visibilité, informations privées, interactions et canaux vocaux inchangés. Cette animation faciale est une adaptation visuelle ; le plugin ne prescrit pas de topologie de bouche. Vérification correspondante : modifications limitées aux scripts Blender, sources d’art, rendus et documentation. Aucun export ou script Unity modifié par cette passe.

## Causes et corrections

1. La contraction latérale O déplaçait les joues vers le centre tout en conservant leur profondeur latérale. Le transport suit maintenant la surface du visage d’origine ; les coins ne tirent plus une tranchée vers le nez.
2. Le modèle d’origine comporte un sourire sculpté. Ce relief devenait une paire de fossettes résiduelles en O. Sa fondation latérale est reconstruite dans cette pose depuis les surfaces cutanées intactes au-dessus et en dessous, avec raccord progressif. La pose neutre reste identique.
3. La levée de la lèvre supérieure dépendait du numéro de boucle, malgré un espacement irrégulier. Le contrôle a relevé des faces retournées dans la projection frontale à pleine pose. La levée utilise désormais une atténuation spatiale selon la position réelle, ce qui préserve l’ordre des boucles aux cinq poids vérifiés.

Le premier essai v04 améliorait le grand pli, mais conservait des creux et des retournements ; il n’a pas été retenu comme résultat final. Le dernier candidat ajoute les deux corrections suivantes. Un contrôle technique réussi n’est pas une approbation esthétique.

## Fichiers

- Source personnage : `art/blender/face-retopology-v04/character-face-v04.blend`.
- Source génération : `tools/blender/build_face_retopology_v04.py`.
- Contrôle reproductible : `tools/blender/validate_face_retopology_v04.py`, à lancer dans Blender avec ce personnage chargé.
- Revue : `tools/blender/render_face_review_v04.py`.
- Images : `artifacts/art/face-retopology-v04/textured-front-*.png`, `clay-contact-sheet.png`.
- Film : `artifacts/art/face-retopology-v04/textured-mouth-poses.mp4`.
- Scène animée : `artifacts/art/face-retopology-v04/face-review-animation.blend`.

V03 et la source originale sont conservées. Le personnage reste dérivé du GLB fourni.

## Vérification

`geometry-review.json` compare la géométrie à v03 : écart maximal nul au repos ; écart nul sur le nez et le corps hors zone corrigée. Les quatre poses JawOpen/A/O/M ont été contrôlées à 0, 25, 50, 75 et 100 % : aucune face du raccord cutané retournée dans la projection frontale du candidat final. Ce test n’est pas une preuve générale d’absence d’intersections de tous les éléments internes.

Inspection des rendus texturés de face et d’argile de trois quarts : réduction du long pli horizontal, maintien de l’ouverture et du visage au repos. Les traces du sourire et la texture du GLB d’origine restent légèrement visibles ; le résultat reste stylisé, pas un visage photoréaliste. Film silencieux de revue : il vérifie le passage entre poses, pas la synchronisation à une voix humaine.

Rendu final terminé avec code de sortie 0. Fichier vidéo vérifié par ffprobe : H.264, 1280×720, 24 images/s, 288 images et 12 secondes. Images 61 (transition de face), 169 (ouverture de trois quarts) et 265 (O de trois quarts) inspectées : pas de repli cutané évident ; léger sillon du sourire encore perceptible. Le script de contrôle sauvegardé a également terminé avec code 0.

Les travaux ne constituent ni un rig facial complet ni un système de reconnaissance des phonèmes. Les étapes suivantes dépendent du retour artistique sur le candidat, avant intégration Unity.

## Intégration Unity autorisée après présentation

Le créateur trouve le résultat « pas mal » et autorise l’essai dans le jeu. Export `tools/blender/export_face_v04_unity.py` : conserve la source Blender, sauvegarde le FBX précédent dans `art/blender/face-retopology-v04/before-integration-character-standing.fbx`, exporte le rig et l’IdleStanding originaux. `JawOpen` devient `MouthOpen` uniquement dans le FBX pour utiliser le pilote vocal existant. A/O/M sont importés mais ne sont pas automatiquement pilotés par une reconnaissance phonétique.

L’importeur `StandingLifeImport` charge désormais le contrat v04, l’atlas facial dédié et les six matériaux (peau originale, patch facial, cavité, dents, langue, gencives). Le corps local conserve son filtrage pour éviter une tête ou des dents flottantes devant la caméra. Le routage audio, les rôles, votes et permissions n’ont pas changé.

Le contrôle Unity a révélé une langue cachée derrière la lèvre inférieure. Sa forme interne a été raccourcie et replacée derrière les dents, légèrement plus haut. Aucun changement des lèvres, de la peau au repos ou de la déformation O. Les films Blender précédents restent des preuves de la version présentée avant ce petit ajustement intérieur ; les preuves Player de cette intégration font référence au dernier export.

Contrôles : `artifacts/tests/face-v04-integration/results.xml` conserve la première recette groupée (11/12, échec de visibilité de langue). Après correction, `artifacts/tests/20260928T204756Z-c89e4846/results.xml` : trois contrôles buccaux réussis, dont atlas/expressions, géométrie intérieure ouverte/fermée et filtrage du corps local. Les neuf autres tests groupés avaient réussi : voix consommée et permissions, gestes, parole et six contrôles de posture/pas. Le test de fermeture distingue maintenant le patch de peau extérieur des matériaux intérieurs ; le préfixe « Mouth- » seul ne suffisait plus.

Provenance complète, y compris assets non suivis par Git : `artifacts/art/face-retopology-v04/unity-source-manifest.json`. Pas de validation de microphone humain, d’Internet ou de Windows dans cette passe.

### Résultat Player et paquet Mac

Le premier Player `20260928T204825Z-756aceb7` montrait des éclats triangulaires pendant l’ouverture, absents de Blender. Importer les normales des blendshapes depuis le FBX (`importBlendShapeNormals = Import`) supprime ces éclats sur les captures suivantes. Le candidat précédent est conservé dans `artifacts/art/face-retopology-v04/player/`, pas présenté comme version finale.

Version finale : `artifacts/builds/20260928T205140Z-823ce779/macos`, build réussi arm64 et signature contrôlée par `tools/unity/build.py`. ZIP : `artifacts/release/face-v04-mac/Loup-Garou-visage-v04-Mac.zip`.

Vidéo réelle du Player : `artifacts/art/face-retopology-v04/player-final/personnage-parole-gestes.mp4`, 24 secondes, 1280×720, 24 images/s, H.264/AAC. Captures repos/ouverture maximum/trois-quarts inspectées (images 0,125,480). Son de démonstration synthétique enregistré : ce film ne vaut pas essai avec microphone humain ou autre joueur distant. L’éclairage de la scène est plus sombre que celui du studio Blender ; aucune retouche de lumière de jeu dans cette passe.
