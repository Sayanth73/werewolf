---
phase: 01-prendre-place-autour-du-feu
plan: "03"
subsystem: seated-observation
tags: [unity-6000.3, urp, first-person, seating, macos, ugui]
requires:
  - phase: 01-02
    provides: personnage assis, banc et feu nominaux, prefabs et sources Blender conservées
provides:
  - Vue assise stable à 360° avec corps local dérivé persistant et regard externe borné
  - Cercle configurable de 6 à 12 bancs, places et avatars dans Campfire
  - Contrôles F1 et Pause, Player Mac et preuves visuelles 6/12
affects: [01-04, 01-05, 01-06]
tech-stack:
  added: []
  patterns: [mesh local dérivé en asset Unity, composition locale validée avant remplacement, capture QA bornée dans le Player]
key-files:
  created: [Unity/Assets/Art/Derived/LocalBody.asset, Unity/Assets/Prefabs/LocalBody.prefab, Unity/Assets/Scripts/Seating/SeatRing.cs, Unity/Assets/Scripts/Runtime/PreviewControls.cs]
  modified: [Unity/Assets/Scenes/Campfire.unity, Unity/Assets/Scripts/Camera/SeatedView.cs, Unity/Assets/Scripts/Runtime/PlayerEvidence.cs]
key-decisions:
  - "L'œil est à 1,48 m et 0,16 m en avant dans un pivot fixe ; les rotations yaw/pitch ne déplacent pas son centre optique."
  - "Le corps local réutilise le skin importé mais affiche un mesh persistant de membres et bas de torse ; l'avatar complet reste présent pour les vues externes."
  - "Les rayons de 2,6 à 3,4 m resserrent le cercle sans collision des places aux sept effectifs."
requirements-completed: [SCENE-01, SCENE-03]
duration: 83min
completed: 2026-09-25
---

# Phase 01 Plan 03 : observation assise et cercle local

**Le Player Mac ouvre un cercle de 6 à 12 avatars assis, avec vue fixe à 360°, mains, genoux et chaussures visibles vers le bas, et réglages F1/Pause.**

## Réalisation

- `SeatLayout` attribue les IDs 0…N−1 et oriente chaque place vers le feu. `SeatRing` construit le nouveau cercle avant de retirer l'ancien, refuse 5/13 sans mutation et conserve un seul banc, ancrage et avatar par place. Les rayons sont **2,6 m à 6** et **3,4 m à 12**, interpolés. Le banc instancié est le nominal `Bench.prefab`, pas `bench-after.fbx`.
- `SeatedView` garde le centre optique hors Animator, à **1,48 m** et **0,16 m** en avant, FOV **70°**, yaw libre et pitch **−60° à +58°** ; sensibilité souris **0,13**. À +58°, les mains, genoux et chaussures sont dans le même cadre. Le corps local suit le yaw sans tourner le banc ni l'avatar complet. Le mesh `LocalBody.asset` persistant conserve UV, poids, 65 bindposes et bounds ; **49 981 triangles** rendus depuis l'export de 80 000, avec source FBX et avatar Generic intacts. L'importer FBX est passé en lecture pour dériver l'asset, sans modifier le FBX.
- La tête et le cou de l'avatar externe reçoivent une pose bornée à **±75° yaw / ±30° pitch**, avec fondu continu vers neutre dans le quadrant arrière. F1 ouvre les effectifs 6…12 ; Échap ouvre Pause avec **Reprendre/Quitter**. Les menus libèrent le pointeur et empêchent sa recapture sur clic ; Tab déplace le focus, Entrée active le bouton sélectionné, avec contour clair de focus. Aucun overlay ou réticule permanent en observation. La perte de focus suspend le regard.
- Le sol de prévisualisation a été étendu à 16 m pour porter le cercle ; la lumière de jour de contrôle produit des ombres douces. Village, cycle jour/nuit et détails du feu restent aux plans suivants.

## Preuves et vérification

- Commits de tâche : `393b722` (caméra et corps local), `ee0d403` (cercle et scène), `3251fe2` (menus et QA), puis `8f43fa4` (delta de recapture) et `480e551` (cadrage du helper externe).
- Tests Unity verts, XML neufs et non vides : `artifacts/tests/20260925T210702Z-ed31d68f/results.xml` (**SeatedViewTests 3/3**), `artifacts/tests/20260925T205705Z-64bfb1cf/results.xml` (**SeatLayoutTests 2/2**), `artifacts/tests/20260925T205712Z-e9e8816d/results.xml` (**SeatRingTests 1/1**, sept effectifs, 6→12→6 et invalides), `artifacts/tests/20260925T210012Z-49cb20eb/results.xml` (**PreviewControlsTests 1/1**), `artifacts/tests/20260925T205730Z-cde089ee/results.xml` (**CharacterImportTests 1/1**), `artifacts/tests/20260925T205526Z-623e7597/results.xml` (**CampfireSmokeTests 1/1**). Le test caméra mesure l'œil réel à 90/180/270/360/±720° et aux pitches extrêmes ; le test regard mesure aussi les rotations réelles tête/cou après plusieurs frames Animator arrêté.
- Player livré : `artifacts/builds/20260925T210931Z-10f8e907/macos/WerewolfPhase01.app`, BuildReport **Succeeded, 0 erreur**, arm64 Mono, SHA-256 de l'archive `4ecd163dde335eff1362ef151f3c7b7af4538b2c7e6af55d1109a32fc7230ccb`. Le Player a été lancé réellement. Captures issues de ce paquet : `artifacts/captures/macos-6-jour-face-last.png`, `macos-6-jour-corps-bas-last.png`, `macos-12-jour-face-last.png`, `macos-12-jour-corps-bas-last.png`. Vue arrière basse du paquet précédent, sans changement de scène/caméra : `artifacts/captures/macos-6-jour-corps-arriere-final.png`.
- Séquences de vraies frames Player du paquet `20260925T210152Z-b4908a7f`, avant les seuls correctifs de recapture et du helper externe : `artifacts/captures/macos-6-sweep-final/camera-360.mp4`, `camera-vertical.mp4`, `camera-low-360.mp4` (37 yaw horizontaux, 17 pitches, 37 yaw vers le bas ; encodage local ffmpeg). Les angles 0/90/180/270 vers le bas gardent le corps cohérent ; au pitch maximal, la jonction du bas de torse reste au bord inférieur du cadre. Aucune traversée de dossier local n'est visible, car ce banc reste dans la scène mais n'est pas rendu par la caméra locale.
- Essai clavier CUA du Player : F1 ouvre les réglages avec contour de focus sur 6 ; six Tab puis Entrée passent l'effectif à 12 et changent visiblement le cercle ; Échap ferme les réglages sans déplacer la vue. Échap ouvre Pause avec seulement Reprendre/Quitter ; Entrée reprend et la vue reste identique. La commande Quitter, le glisser souris CUA, ainsi que souris/pavé tactile physiques ne sont pas validés.
- Sources inchangées, SHA-256 recalculés contre les manifestes : GLB fourni `2fa47ad0…`, rig source `9249853d…`, rig live `54412f1d…`, copie de travail `character-seated.blend` `509e9961…`, banc FBX nominal `65fa1ec8…`. Le prototype reste issu du GLB fourni et n'est pas un asset final approuvé.

## Écarts et limites

**[Rule 1 – bug]** La caméra initialement décalée sous le pivot yaw orbitait autour du siège ; l'offset a été placé sur le pivot fixe. Un test a d'abord échoué à 90° avec **0,396 m** de déplacement, puis est passé. **[Rule 1 – bug]** Le regard externe pouvait accumuler la rotation lorsque l'Animator ne réécrivait pas les os ; il repart désormais d'une base stable et le test maintient l'Animator arrêté. **[Rule 1 – bug]** Les premières vues basses montraient des coupes et cachaient les chaussures ; le mesh local, la pose locale des tibias et le pitch maximal ont été réglés sur les vrais rendus Player. **[Rule 1 – bug]** Le clic de recapture pouvait appliquer un delta souris ancien ; le premier delta du frame de recapture est ignoré. **[Rule 2 – fonctionnement critique]** Les arguments QA count/yaw/pitch sont bornés et les nombres non finis refusés avant mutation.

Le protocole TDD a eu un **RED comportemental** pour l'orbite de caméra ; les premières compilations manquantes ne valent pas RED, et les tâches 2/3 n'ont pas de commits RED séparés. Les tests verts et les images étayent l'état livré, mais il ne faut pas présenter ces tâches comme une séquence RED/GREEN stricte.

Les trois captures externes `macos-avatar-external-left-final.png`, `center-final.png` et `right-final.png` cadrent l'avatar mais ont été prises **avant que l'interpolation du regard atteigne sa pose**, si bien qu'elles ne démontrent pas visuellement la différence gauche/centre/droite. Le test PlayMode démontre seulement les angles d'os bornés et le retour continu à l'arrière. Les captures ne prouvent pas l'essai à la souris et au pavé tactile **physiques**. La recette Windows, l'avis artistique du créateur sur cette démo et les plans 01-04 à 01-06 restent en attente. La phase 1 n'est pas terminée.

## Self-Check: PASSED

Les cinq commits de code, les fichiers Unity et `.meta`, le Player, le BuildReport, les XML, les captures et les trois vidéos sont présents. Aucun fichier source d'origine n'a été écrasé ; aucun fichier d'autrui n'a été nettoyé.
