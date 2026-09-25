---
phase: 01-prendre-place-autour-du-feu
plan: "02"
subsystem: character-art-import
tags: [blender-5.2, fbx, unity-6000.3, urp, generic-rig, macos]
requires:
  - phase: 01-01
    provides: Campfire, projet URP, Player Mac et outils de build/test
provides:
  - Villageois actuel assis, animé et importé en rig Generic dans Campfire
  - Banc nominal et foyer originaux réutilisables, sources Blender locales modifiables
  - Preuve de retouche Blender vers FBX puis Player Mac, avec variantes préservées
affects: [01-03, 01-04, 01-06]
tech-stack:
  added: [Blender 5.2.2 LTS]
  patterns: [export FBX natif avec autoexec désactivé, import Unity idempotent sans recréer Campfire, provenance par SHA-256]
key-files:
  created: [tools/blender/export_phase01.py, Unity/Assets/Editor/Phase01ArtImport.cs, Unity/Assets/Prefabs/SeatedVillager.prefab, Unity/Assets/Prefabs/Bench.prefab, Unity/Assets/Prefabs/Fire.prefab, Unity/Assets/Tests/PlayMode/CharacterImportTests.cs, art/blender/phase01/provenance.json]
  modified: [Unity/Assets/Scenes/Campfire.unity]
key-decisions:
  - "Le proxy pondéré de 39 980 sommets / 80 000 triangles garde l'apparence du personnage fourni ; le maillage dense reste masqué dans la source Blender et n'est pas exporté."
  - "La géométrie nominale du banc est livrée ; la latte relevée sert uniquement à prouver le réimport et reste dans une source/FBX distincts."
  - "La revue artistique intermédiaire est documentée, et l'avis du créateur reste attendu à la démo après 01-03 conformément à sa demande d'autonomie."
requirements-completed: []
requirements-in-progress: [ART-01, ART-02]
duration: 33min
completed: 2026-09-25
---

# Phase 01 Plan 02 : villageois assis et aller-retour Blender–Unity

**Le personnage fourni et articulé est maintenant assis sur un banc original dans le Player Mac, avec cinq clips Generic et un aller-retour de latte visible après réimport.**

## Performance

- Début : 2026-09-25T15:40:00Z
- Fin : 2026-09-25T16:13:12Z
- Tâches autonomes : 2/2 ; checkpoint artistique T3 préparé pour la démo après 01-03.
- Commits de tâche : `aee704c` (intégration personnage/banc/feu) et `e4e6464` (variantes et test d'import).

## Résultat et preuves

- Source **inchangée** : GLB fourni et deux rigs d'origine contrôlés par `artifacts/art/original-source-integrity.json`. Le modèle reste identifié comme une base importée autorisée, sans revendication de modélisation intégrale. Source de travail : `art/blender/phase01/character-seated.blend` (124 MiB local, non ajouté au Git). Sources du banc : `campfire-seat-before.blend`, `campfire-seat-after.blend` et `campfire-seat.blend` nominal (locales et modifiables). Le manifeste versionné `art/blender/phase01/provenance.json` relie sources et exports par hashes.
- Rig : 65 os source, dont 53 déformants ; proxy de 39 980 sommets et 80 000 triangles, UV conservé, zéro sommet non pondéré, 4 influences maximum, erreur de normalisation maximale `1,53e-7`. FBX natif, axes `-Z/Y`, sans leaf bones, contraintes et mouvement cuits. Unity importe un Avatar Generic valide, un SkinnedMeshRenderer et les clips `Assise`, `Idle`, `Regard_Gauche`, `Regard_Centre`, `Regard_Droite`. Le test Play Mode échantillonne directement les regards avec Animator désactivé et constate leurs rotations distinctes.
- Contact mesuré dans Blender sur le maillage évalué : semelle basse à **−3,2 mm** du sol ; tête de bassin à **0,580 m**, soit **22,5 mm** au-dessus du plateau à **0,5575 m**. Les rendus de face/profil/trois quarts montrent l'assise et le soutien du bassin, avec avant-bras vers les cuisses. Pas de commande d'yeux indépendants inventée.
- Matériaux : base color, normale et métallique/rugosité extraits des textures du GLB ; conversion de canaux métallique/lissage pour URP. Bois original peint procéduralement dans Blender, autres matériaux pierre/braises/flammes créés pour la scène. `Phase01ArtImport` importe les modèles et reconstruit les prefabs sans appeler `Phase01Setup.CreateScene`, ce qui conserve la caméra et son entrée.
- Rapports `artifacts/art/character-export.json`, `circle-export.json`, `circle-export-before.json`, `circle-export-after.json` vérifiés par `export_phase01.py --verify-report`. `artifacts/art/roundtrip.json` relie les deux builds et captures Mac ; `roundtrip-before.png`/`roundtrip-after.png` montrent la latte droite relevée après export, avec différence d'image mesurée (YAVG 0,635 ; YMAX 48). La source nominale intacte est celle livrée à 01-03.
- Captures Blender : `artifacts/art/character-blender-front.png`, `character-seated-side.png`, `character-blender-three-quarter.png`. Captures du Player Mac : `artifacts/art/character-unity-front.png`, `character-unity-three-quarter.png`. Player final de 01-02 : `artifacts/builds/20260925T160749Z-f42996d1/macos/`, BuildReport `Succeeded`, SHA-256 de l'archive `ebb68d83c7f251f1092d5cc51a664be601f711d1f36e1c9144e09494c6946a7c`; smoke réel et capture de la vue normale passés. Le réexport ultérieur du même banc nominal n'a modifié que les hashes binaires, sans changement géométrique ; la scène Unity a été réimportée sur ce nominal.
- Unity Play Mode : `CharacterImportTests` **1/1 réussi** dans `artifacts/tests/20260925T160737Z-6a7d361e/results.xml` ; longueur des cinq clips, avatar, skin, bounds finis et mouvements gauche/droite contrôlés.

## Écarts et corrections

**[Rule 1 - Bug]** Le contrôleur de bassin du rig v02 a un repère local différent du monde. La première translation déplaçait les jambes vers l'avant et mettait les pieds sur le banc. La translation a été convertie dans le repère de l'os, puis le siège et les semelles ont été recalés ; face et profil Blender/Unity ont été régénérés.

**[Rule 1 - Bug]** Les nœuds de texture `Image Texture.001` et `.002` ont d'abord été pris respectivement pour normale et métal/rugosité. Les connexions réelles du matériau ont été lues puis les cartes ont été réexportées dans le bon rôle. Le rendu Unity rapproché a confirmé visage et costume lisibles.

**[Rule 2 - Fonctionnement critique]** Une lumière de contrôle neutre et un point de vue QA rapproché ont été ajoutés pour juger la pose dans le Player, sans changer la vue assise ordinaire. Un clip test était initialement réécrasé par l'Animator après `yield` ; le test échantillonne désormais les clips avec l'Animator désactivé.

**[Adaptation du checkpoint T3]** La demande ultérieure du créateur autorise explicitement l'autonomie jusqu'à la démo Mac après 01-03. La racine a examiné les captures et demandé les corrections de pose et de contact effectuées ici. Cela constitue une revue objective de l'agent, **pas** une approbation artistique du créateur. Son avis sur la base assise reste à recueillir au point d'arrêt après 01-03.

## Limites et suite

Le feu est une première géométrie originale ; animation lumineuse et village détaillé appartiennent aux plans suivants. Les yeux restent intégrés au maillage. Le banc a une silhouette encore simple ; sa variante relevée n'est pas instanciée dans la démo. Les sources `.blend` lourdes sont préservées localement sous `art/blender/phase01/` et inventoriées, mais volontairement non versionnées. ART-01/ART-02 restent en cours jusqu'aux autres assets du jalon et à la revue du créateur.

01-03 peut instancier le prefab nominal du banc et l'avatar dans le cercle, puis produire la démo Mac à 6–12 places.

## Self-Check: PASSED

Exports/prefabs/scène, quatre rapports vérifiables, sources Blender locales, tests XML, captures Player et deux commits présents sur disque. Aucun fichier d'origine écrasé ; aucun `.blend` lourd ajouté au Git.
