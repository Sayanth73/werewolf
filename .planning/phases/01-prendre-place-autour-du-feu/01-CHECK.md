# Phase 1 — Contrôle des plans

25 septembre 2026. Revue indépendante `gsd-plan-checker` : **VERIFICATION PASSED**, aucun blocage matériel. Ce verdict porte sur les plans ; aucun code, build ni test Unity réalisé.

- Six plans séquentiels ; dépendances 01 → 02 → 03 → 04 → 05 → 06, sans cycle.
- Six exigences affectées : PLAT-01, PLAT-02, SCENE-01, SCENE-03, ART-01, ART-02 ; toutes présentes dans les frontmatters et les tâches.
- Décisions D-01 à D-17 : contrôle GSD passé, **17/17**, aucune décision manquante.
- Structures et frontmatters des six plans valides. Après les précisions ci-dessous : **16 tâches**, toutes avec action, lecture préalable, critères et vérification.
- Vue 360° indépendante du rig, corps local dérivé, sources Blender et provenance conservées, lumière locale et vrai lancement sur chaque OS explicitement prévus.
- Aucun système réseau, rôle, sommeil, vocal ou publication Steam ajouté à cette phase.

Deux précisions mineures signalées par le contrôleur ont été appliquées :

1. Plan 02 : `autonomous: false` et checkpoint explicite T3 après import/retouche, pour examiner l’assise avant le plan 03. La revue finale de scène reste au plan 06.
2. Plan 03 : chemin persistant `Unity/Assets/Art/Derived/LocalBody.asset` et outil `LocalBodyMeshBuilder.cs` précisés ; UV, poids, bindposes et source originale préservés. Les deux structures modifiées ont été revérifiées sans erreur ni avertissement.

## Lecture du rapport global GSD

Le `gap-analysis` générique recherche les 41 exigences dans le texte de cette seule phase et ne charge pas ici le contexte préfixé `01-CONTEXT.md`. Il signale les exigences des phases ultérieures comme absentes et compte à tort SCENE-04 comme couverte parce que l’ID figure dans les exclusions. Ce résultat brut ne change pas l’affectation approuvée de ROADMAP : **6/6 exigences de phase 1 couvertes**, 35 exigences réservées aux phases 2…6, SCENE-04 explicitement en phase 2. Le contrôle dédié `check.decision-coverage-plan` sur le vrai fichier de contexte fournit la couverture des 17 décisions.

## Limites à éprouver lors de la réalisation

Licence Unity, ajout du module Windows Mono, export Generic du personnage, qualité de l’assise et du corps en première personne, coût réel de 6/12 avatars et lancements Mac/Windows ne sont pas encore validés. Chaque point a sa tâche et sa preuve dans les plans. Le PC Windows est disponible selon la confirmation du créateur ; ses caractéristiques restent à relever pendant la recette.

## Nom du rapport

Le rapport est conservé sous `01-CHECK.md` : le scanner GSD compte tout fichier racine contenant « PLAN » comme plan exécutable. Ce nom maintient le compte réel de six plans sans modifier le contenu du contrôle.
