---
phase: 1
slug: prendre-place-autour-du-feu
status: approved
nyquist_compliant: true
wave_0_complete: false
created: 2026-09-25
---

# Phase 1 — Stratégie de validation

Contrat de tests à exécuter pendant la réalisation. **Aucun test Unity ni build exécuté à ce stade.** Les commandes, fichiers et identifiants sont définis dans les six plans et dans SKELETON.md ; aucun contrôle futur n’est marqué réussi par anticipation.

## Test Infrastructure

Unity Test Framework 1.6.0 intégré à l’éditeur 6000.3.17f1, à confirmer dans le projet créé. Tests Edit Mode pour les fonctions de disposition et d’angles, Play Mode pour l’assemblage réel de la scène, Blender pour les exports et pondérations. Pas de suite web ni base de données.

Commande type : `"/Applications/Unity/Hub/Editor/6000.3.17f1/Unity.app/Contents/MacOS/Unity" -batchmode -projectPath "$PWD/Unity" -runTests -testPlatform EditMode -testResults "$PWD/artifacts/tests/editmode.xml" -logFile "$PWD/artifacts/tests/editmode.log"`. Répéter avec `PlayMode` et ses propres résultats. Le plan crée un lanceur qui prépare les répertoires, empêche l’utilisation concurrente du même projet, supprime les anciens résultats et vérifie XML, nombre de tests non nul et absence d’échec. Un simple code de sortie ou un ancien XML ne suffit pas. Ne pas ajouter `-quit` qui pourrait interrompre le Test Runner prématurément.

Durée non mesurée ; objectif de boucle ciblée courte, sans engagement de latence inventé avant le premier import. Tests automatisés ciblés après un changement pertinent, suite complète à l’intégration finale ; pas de répétition sans modification ni doute nouveau. Les builds et mesures graphiques exigent leur propre validation avec rendu actif.

## Per-Task Verification Map

Les 16 tâches sont couvertes ci-dessous. Tous les tests et outils cités sont **à créer pendant l’exécution** ; statut commun : **pending**. Les rapports ne seront verts qu’après exécution réelle. Les références T-NN identifient les limites de confiance détaillées dans chaque plan, sans ajouter de système réseau.

| Task ID | Plan / wave | Exigences | Commande / preuve | Infrastructure | Statut |
|---|---|---|---|---|---|
| 01-01-T1 | 01 / 1 | PLAT-01/02, SCENE-01 | `python3 tools/unity/run_tests.py --platform PlayMode --filter CampfireSmokeTests --expect-failure` | Créée ici ; RED par assertion exécutée, pas compilation cassée | pending |
| 01-01-T2 | 01 / 1 | SCENE-01 | `python3 tools/unity/run_tests.py --platform PlayMode --filter CampfireSmokeTests` | T1 puis scène/entrée réelles | pending |
| 01-01-T3 | 01 / 1 | PLAT-01/02 | `python3 tools/unity/build.py --target all` puis `smoke_player.py` selon SKELETON | Outils/profils créés ici ; lancement Mac actif | pending |
| 01-02-T1 | 02 / 2 | ART-01/02 | Export `--asset character`, contrôle `--verify-report artifacts/art/character-export.json` ; comparaison assise Blender/Unity | `export_phase01.py` créé ici ; source intacte et vrai rendu | pending |
| 01-02-T2 | 02 / 2 | ART-01/02 | `python3 tools/unity/run_tests.py --platform PlayMode --filter CharacterImportTests` ; rapports cercle et roundtrip | Test créé ici, export T1 étendu | pending |
| 01-02-T3 | 02 / 2 | ART-01/02 | **Revue humaine** de l’assise et des captures T1/T2 avant plan 03 | Source et Player concrets préparés ; pas de preuve automatique du goût artistique | pending |
| 01-03-T1 | 03 / 3 | SCENE-01 | `python3 tools/unity/run_tests.py --platform PlayMode --filter SeatedViewTests` ; vidéo 360°/corps | Test créé ici ; Player/corps importé 01/02 | pending |
| 01-03-T2 | 03 / 3 | SCENE-03 | `python3 tools/unity/run_tests.py --platform EditMode --filter SeatLayoutTests` puis PlayMode `SeatRingTests` | Tests créés ici ; N=6…12 et refus 5/13 | pending |
| 01-03-T3 | 03 / 3 | SCENE-01/03 | `python3 tools/unity/run_tests.py --platform PlayMode --filter PreviewControlsTests` ; essai Player | Test créé ici ; configuration T2 | pending |
| 01-04-T1 | 04 / 4 | ART-01/02 | Export sol et contrôle `ground-export.json` ; vues 6/12 | Exporteur 02 étendu | pending |
| 01-04-T2 | 04 / 4 | ART-01/02 | Export bâtiments/rapport ; `python3 tools/unity/run_tests.py --platform PlayMode --filter SeatRingTests` | Exporteur 02 et tests 03 | pending |
| 01-05-T1 | 05 / 5 | SCENE-01, ART-02 | `python3 tools/unity/run_tests.py --platform EditMode --filter LightingTransitionTests` puis PlayMode `LightingPreviewTests` | Tests créés ici, modèle + raccord de scène | pending |
| 01-05-T2 | 05 / 5 | SCENE-01, ART-02 | PlayMode `LightingPreviewTests`, build Mac ; vidéos aube/coucher | Tests T1 étendus ; outils 01 | pending |
| 01-06-T1 | 06 / 6 | Les six exigences | Suites EditMode/PlayMode sans filtre ; build all ; `python3 tools/unity/build.py --verify-artifacts artifacts/release/phase01` | Tous les outils 01…05 ; vrai lancement Mac | pending |
| 01-06-T2 | 06 / 6 | SCENE-01/03, ART-01/02 | Contrôle paquet + **revue humaine** du Player, captures et source modifiée | Preuves T1, jugement non automatisable | pending |
| 01-06-T3 | 06 / 6 | PLAT-01/02 | Contrôle identité paquet + **vrai essai PC Windows** et captures/log | PC confirmé, archive T1 ; hash ≠ preuve de lancement | pending |

Les modes Blender s’exécutent avec le binaire installé, `--background`, `--disable-autoexec` et `--python tools/blender/export_phase01.py --` ; commandes précises dans 01-02/04. Aucun outil mentionné ici n’existe encore : les plans en attribuent explicitement la création.

Obligations de comportement couvertes :

| Exigence / décision | Vérification automatisable | Vérification humaine complémentaire |
|---|---|---|
| SCENE-03 ; D-04 | Pour chaque N=6…12 : N places uniques, N bancs, orientation vers le feu ; valeurs hors intervalle refusées ; changer N ne laisse pas de doublons | Vues à 6 et 12 : personnages distinguables, cercle convivial, absence de collisions |
| SCENE-01 ; D-10 à D-13 | Rotation franchissant 360°, position fixe, caméra indépendante de l’animation, capture/libération souris | Mains/genoux/chaussures visibles, pas d’intérieur de tête/torse, stabilité sans réticule, souris et pavé tactile |
| D-06 à D-09 | Transitions locales bornées, interpolation continue, interruption propre, aucune dépendance à l’heure réelle | Jour/nuit, feu doux et village sombre, vidéos courtes aube/coucher |
| ART-01 ; D-03 | Fichiers source/export présents, rig et clips attendus, sommets pondérés, import sans dépendance Blender | Assise confortable, silhouette/costume conservés, pas de gilet déchiré ni membres traversants |
| ART-01/02 ; D-02/D-05/D-14 à D-17 | Manifeste traçant modèles/textures vers sources, réexport d’une modification visible | Place pavée, colombages, auberge et profondeur ; comparaison avec références approuvées |
| PLAT-01/02 ; D-01 | Profils/builds sans erreur, archives complètes, versions et sommes de contrôle enregistrées | Lancement réel macOS Apple silicon et PC Windows x64, éditeur fermé, sans dépendance Unity ; logs/captures |

Sécurité réseau, authentification et rôles : hors phase. Refuser les entrées locales invalides sans ajouter d’architecture réseau. Aucun état secret à simuler.

## Wave 0 Requirements

- [ ] Projet et assemblies Edit/Play Mode à créer au premier plan.
- [ ] Lanceur avec résultats XML frais et non vides, assertions de résultat et logs à créer au premier plan.
- [ ] Tests de disposition et caméra à introduire avec les fonctionnalités correspondantes (RED/GREEN si logique à entrées/sorties).
- [ ] Rapports d’export et de provenance à introduire avec les assets, sans tests artificiels de documentation.

## Manual-Only Verifications

Les critères visuels suivent `01-UI-SPEC.md` : captures cohérentes à 6/12, jour/nuit, vue basse et 360°, videos de transitions. La recette vérifie le prototype livré ; elle ne vaut ni asset artistique final ni publication Steam. Relever les temps CPU/GPU et triangles au lieu de promettre un FPS sans machine/budget convenu.

Pour Windows, le créateur a confirmé un PC disponible ; préparer d’abord une archive concrète et les instructions, puis demander son essai. Pour Mac, fermer l’éditeur et lancer l’app autonome. Conserver plateforme, architecture, version testée, résultat et limites. Si le test Windows n’a pas encore eu lieu, PLAT-01 et la phase restent non validés même si la compilation réussit.

## Validation Sign-Off

- [x] Toutes les tâches ont une vérification explicite ou une dépendance d’infrastructure définie.
- [x] Les références à créer sont couvertes dans les premiers plans concernés.
- [x] Aucun test permanent en watch mode ni réussite anticipée.
- [x] La recette distingue compilation, lancement réel et jugement artistique.
- [x] Plan de validation contrôlé indépendamment.

**Approval:** approved 2026-09-25 — contrôle indépendant des plans réussi, couverture et structure vérifiées. `nyquist_compliant: true` décrit la couverture du plan de validation ; `wave_0_complete: false` et tous les résultats `pending` rappellent que les tests ne sont pas encore créés ni exécutés.
