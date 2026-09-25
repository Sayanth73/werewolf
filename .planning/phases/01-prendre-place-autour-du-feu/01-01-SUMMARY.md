---
phase: 01-prendre-place-autour-du-feu
plan: "01"
subsystem: unity-runtime
tags: [unity-6000.3, urp, input-system, test-framework, macos, windows]
requires: []
provides:
  - Projet Unity 6000.3.17f1 avec URP et packages verrouillés
  - Scène Campfire à caméra assise et regard souris
  - Tests Play Mode RED/GREEN et outils de build reproductibles
  - Player Mac arm64 exécuté et paquet Windows x64 construit
affects: [01-02, 01-03, 01-06]
tech-stack:
  added: [Unity 6000.3.17f1, URP 17.3.0, Input System 1.20.0, Test Framework 1.6.0, UGUI 2.0.0]
  patterns: [scène générée par éditeur, pivot de caméra indépendant du siège, artifacts hors Assets]
key-files:
  created: [Unity/Assets/Scenes/Campfire.unity, Unity/Assets/Scripts/Camera/SeatedView.cs, Unity/Assets/Scripts/Runtime/PlayerEvidence.cs, Unity/Assets/Editor/Phase01Build.cs, tools/unity/run_tests.py, tools/unity/build.py, tools/unity/smoke_player.py]
  modified: [.gitignore, Unity/Packages/manifest.json, Unity/Packages/packages-lock.json, Unity/ProjectSettings/ProjectSettings.asset]
key-decisions:
  - "Le projet vide de Unity a été configuré en Universal Render Pipeline par l'éditeur, avec versions officielles verrouillées."
  - "La géométrie du foyer et du sol est strictement provisoire jusqu'aux plans artistiques 01-02 et 01-04."
  - "PLAT-01 attend le lancement réel du Player sur le PC Windows au plan 01-06."
patterns-established:
  - "Les outils Python créent des répertoires de run uniques et verrouillent l'accès batch au projet Unity."
  - "BuildReport, hashes de fichiers et rapport runtime doivent accompagner les Players."
requirements-completed: [PLAT-02, SCENE-01]
requirements-in-progress: [PLAT-01]
duration: 15min
completed: 2026-09-25
---

# Phase 01 Plan 01 : premier Player assis

**Une scène URP s'ouvre dans un Player Mac arm64 autonome, avec caméra assise à regard souris ; le même projet produit un paquet Windows x64 Mono vérifié.**

## Performance

- Début : 2026-09-25T15:21:08Z
- Fin : 2026-09-25T15:36:00Z
- Tâches : 3/3
- Fichiers créés ou modifiés : 79

## Accomplissements et preuves

- Projet généré par Unity 6000.3.17f1. `Packages/packages-lock.json` résout URP 17.3.0, Test Framework 1.6.0, UGUI 2.0.0 et Input System officiel 1.20.0.
- RED Play Mode : 1 test exécuté, 1 échec métier attendu sur l'absence de Campfire (`artifacts/tests/20260925T152249Z-254a3797/results.xml`). Après création de la scène, second RED : composant de regard absent (`artifacts/tests/20260925T152636Z-9060d695/results.xml`). GREEN : 1/1 réussi, contrôle de yaw au-delà de 360°, pitch borné et position de caméra fixe (`artifacts/tests/20260925T152838Z-cb966501/results.xml`).
- `python3 tools/unity/build.py --target all` a produit deux BuildReports `Succeeded`, chacun avec zéro erreur, sous `artifacts/builds/20260925T153443Z-4ada7dc3/`. L'archive Mac arm64 Mono a SHA-256 `e182206ac728d6846f16a8616b8b0c0d0a9934069b0b3b66a4405b2c85580381` ; l'archive Windows x64 Mono a SHA-256 `23f1055673970be600e777b264be70b5f8047b341a7590ed8682cb9a201e38b5`. `build.py --verify-artifacts` a vérifié rapports, structure et hashes. `file` confirme Mach-O arm64 et PE32+ x86-64.
- Le Player Mac du build final a été lancé directement, sans Unity Editor, avec rendu actif. `runtime.json` constate `OSXPlayer`, `Arm64`, scène `Campfire` et caméra `SeatedCamera` active : `/Users/sayanth/Library/Application Support/Werewolf/WerewolfPhase01/Phase01Evidence/20260925T153546Z-0a5a075a/runtime.json`. La capture inspectée `/Users/sayanth/Library/Application Support/Werewolf/WerewolfPhase01/Phase01Evidence/20260925T153546Z-0a5a075a/frame.png` montre sol, repère de foyer et ciel correctement rendus, sans image rose ou noire. Le log Player est `artifacts/smoke/20260925T153543Z-8a88456c/player.log`.

## Commits

1. `3cb72ec` — test(01-01): establish Unity project and failing Campfire smoke test
2. `3955f00` — feat(01-01): create seated Campfire scene and mouse look
3. `0cc3a44` — feat(01-01): build and smoke Mac and Windows desktop players
4. `4bc03ae` — fix(01-01): reject crashed or abnormal RED test runs

## Décisions et écarts

Le modèle Universal 3D n'était pas disponible dans les templates CLI locaux. Unity a créé le projet, puis un script éditeur a généré les assets URP, les paramètres, la scène et les deux Build Profiles ; aucun YAML de scène ou de settings n'a été inventé. La résolution des packages est restée sur le registre officiel Unity.

**[Rule 1 - Bug]** Le premier validateur attendait `Contents/Data` dans l'app Mac. Le build réel place les données dans `Contents/Resources/Data` ; le validateur a été corrigé avant le passage complet de `--target all`, avec contrôle du BuildReport et de l'exécutable.

**[Rule 2 - Fonctionnement critique]** Le mode RED vérifie désormais le code de sortie de Unity (`2` observé), le XML, l'assertion métier et l'absence d'erreur de compilation, pour refuser un crash après écriture partielle du rapport.

## Limites et suites

- Le paquet Windows est construit et vérifié, mais aucun lancement sur Windows n'a encore eu lieu. **PLAT-01 n'est pas validé** ; la recette sur le PC Windows appartient au plan 01-06.
- Le lancement Mac et les tests prouvent la chaîne scène → entrée injectée → rendu → Player. Le geste physique souris/pavé tactile dans le Player reste à observer lors de la démonstration, après les plans 01-02 et 01-03.
- Aucune validation artistique du personnage, du décor ou du cercle n'est attribuée au créateur.

## Known Stubs

`Unity/Assets/Scenes/Campfire.unity` contient `WORK_GEOMETRY_*` : formes et matériaux de chantier délibérés pour éprouver le Player. Leur remplacement est prévu aux plans 01-02 et 01-04. Aucun personnage final ni village final n'est représenté par cette scène.

## Self-Check: PASSED

Scène, contrôleur, profils, deux BuildReports, capture Mac et quatre commits de tâche vérifiés sur disque le 25 septembre 2026.
