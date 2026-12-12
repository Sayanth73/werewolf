---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
plan: "07"
subsystem: ui
tags: [unity, input-system, tls, vote, apple-design, macos]
requires:
  - phase: 03-01..03-06
    provides: cycle de partie, règles de scrutin, projection locale et transport TLS
  - phase: 04-01
    provides: composition et distribution des rôles conservées
provides:
  - vote par visée centrale et clic sur les avatars avec changement et annulation
  - compteurs autoritaires et marqueur personnel au-dessus des têtes
  - menus, chat et HUD refondus pour 100 à 150 % et navigation clavier
  - preuves Mac à deux Players pour six et douze participants
affects: [04-02, 04-03, 04-04, 04-05, 04-06, 04-07, 05]
tech-stack:
  added: []
  patterns: [propriétaire unique de l'input dans LobbyMenu, rendu issu de LocalGameView, captures QA expurgées par élément]
key-files:
  created:
    - Unity/Assets/Scripts/Multiplayer/SceneVoteInteraction.cs
    - Unity/Assets/Scripts/Multiplayer/UiStyle.cs
    - docs/DEMO-VOTE-SCENE.md
  modified:
    - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
    - Unity/Assets/Scripts/Multiplayer/GamePresenter.cs
    - Unity/Assets/Scripts/Multiplayer/GameEvidence.cs
    - tools/unity/game_probe.py
key-decisions:
  - "Visée/clic dans la scène pour les scrutins visibles ; succession nocturne exceptionnelle dans le menu selon le plugin."
  - "Compteurs et permissions exclusivement depuis la projection locale, jamais depuis GameState."
  - "Deux Players QA injectent Input System sur les frames moteur ; le focus natif simultané n'est pas revendiqué."
patterns-established:
  - "Le menu arbitre clic, clavier, carte et chat ; SceneVoteInteraction résout une cible et projette les retours."
  - "La capture masque les champs privés réels de la carte tout en gardant son panneau inspectable."
requirements-completed: [VOTE-01, VOTE-02, VOTE-03, VOTE-04, ROLE-02, SECRET-01, SECRET-03]
duration: 2h35m
completed: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 03 Plan 07 : vote dans la scène et interface refondue

**Le vote par caméra sur les personnages remplace la fiche, avec des compteurs projetés au-dessus des têtes et une interface Mac navigable à 150 %.**

## Réalisation et vérification

- Le clic central, le clavier, le choix sur soi, le changement et l'annulation passent par un seul propriétaire d'entrée ; la carte, les menus, le chat, la perte de focus et les droits révoqués bloquent l'envoi. L'ACK et le snapshot n'ajoutent pas de choix optimiste.
- Les badges affichent `n/N · %` et le choix personnel après projection autoritaire. Les dormeurs n'observent pas le vote nocturne ; les spectateurs diurnes voient le scrutin sans voter. Le départage conserve les bulletins publics comme dénominateur, sans ajouter un bulletin du Capitaine. Référence : [cycle et votes §§ 2–4](../../../docs/reference-plugin/01-cycle-votes-et-victoire.md), [visibilité § 5](../../../docs/reference-plugin/04-visibilite-chats-et-interactions.md).
- L'extension autorisée du plan a refondu accueil, salon, carte, Discussion, réglages, résultat et HUD selon [UI-REFONTE-2026-09-26](../../UI-REFONTE-2026-09-26.md) et [apple-design](../../../../../.agents/skills/apple-design/SKILL.md). Le chat conserve champ et caret aux messages entrants et réconcilie son brouillon après ACK.
- [EditMode 69/69](../../../artifacts/tests/20260926T144450Z-80ac9e27/results.xml), [PlayMode 78/78](../../../artifacts/tests/20260926T145503Z-e1566d9d/results.xml), puis [LobbyMenu 10/10](../../../artifacts/tests/20260926T150420Z-05cf9586/results.xml) après la seule retouche finale de largeur de navigation. Le self-test du probe passe.
- Le [run de sept scénarios](../../../artifacts/game/20260926T145741Z-995f5fc5) sur build SHA-256 `cbb3bf5578c5418dc9d22c9d99279283d50eabaa9890ce6cf76275f30614a047` est vert. Vote à six : deux Players PID 58283/58293 et quatre sessions TLS QA ; vote à douze : PID 58313/58320 et dix sessions QA. Chaque Player clique par Input System sur une frame normale, déplace et annule son bulletin ; les labels convergent. Le [douze joueurs à 960×540/150 %](../../../artifacts/game/20260926T145910Z-d3a75b23/vote-scene-twelve/result.json) passe également.
- Le [Player Mac livré](../../../artifacts/builds/20260926T150445Z-81a5eab6/macos/WerewolfPhase01.app) a pour archive SHA-256 `52eba1412ab79283ab7116a1f9189f4bcb1c1bf0966d86178f84db168a63af07`. Le dernier delta source `577b1d9` ne touche que la largeur des boutons de navigation. Son [probe UI 960×540/150 %](../../../artifacts/game/20260926T150508Z-523d4632/ui/result.json) à deux Players passe ; la capture [Discussion en lecture seule](../../../artifacts/game/20260926T150508Z-523d4632/ui/host-captures/chat-lecture-seule-150.png) montre « Réglages » entier. Les preuves métier du build précédent restent identifiées par leur hash, sans prétendre à une campagne complète sur le dernier hash.

## Commits du plan

1. **T1 RED et migrations** : `3d35c84` (RED métier compilé), `c08c796`, `4964ee5` et correctif de fixture `6d75601`.
2. **T2 interaction et GREEN** : `6df2f52`, puis corrections `6d8224d` et `74ef2d7` après revue indépendante.
3. **T3 preuve Player et refonte autorisée** : `d3a291b` (self-test RED), `54b1300` (preuve), `364a686` (interface et tests), `a955e76` (pilote QA), `577b1d9` (navigation 150 %). Le commit `364a686` comprend deux documents du coordinateur racine déjà stagés simultanément ; aucun art utilisateur n'y figure.

La [notice de démo](../../../docs/DEMO-VOTE-SCENE.md) donne les commandes, builds, captures, rapports et limites. Les [revues UI](03-UI-REFONTE-REVIEW.md) et [code de vote](03-VOTE-SCENE-CODE-REVIEW.md) distinguent constats historiques et état final.

## Déviations et limites

- **[Rule 1 — Bug]** La vieille fixture GameEnd réutilisait un numéro de séquence après la distribution 04-01 ; `6d75601` la corrige sans changer les règles. Le test réseau ciblé est vert.
- **[Rule 1 — Bug]** Le chat pouvait perdre sa permission entre deux trames de projection et son champ persistait après ACK accepté ; `1748283` ajuste l'attente de fixture, `364a686` conserve le champ et synchronise le brouillon. Les tests ciblés et la suite PlayMode passent.
- **[Rule 1 — UI]** La revue des captures a montré badges sur les cheveux/une autre tête, panneaux débordants, compositeur chat inaccessible et navigation « Réglages » coupée. Les corrections `364a686` et `577b1d9` placent les badges hors des têtes, fixent la composition des panneaux et mesurent le libellé. Les captures 100/150 % et 960×540 sont inspectées.
- **[Rule 2 — Preuve]** Le masque historique de carte à coordonnées fixes cachait la mise en page et pouvait manquer une carte recentrée. `a955e76` masque temporairement les vrais champs privés UI, sans exposer leurs valeurs ; la vérification réseau des canaris reste séparée.
- **[Rule 3 — Régression]** Un groupe de loups personnalisé dépassant deux cassait l'ancien codec 04-01 ; le correctif indépendant `fab5622` a été intégré avant la campagne finale, sans modifier le vote 03-07.

Les deux Players QA simulent explicitement leur focus pour injecter l'entrée ; cela valide le cycle Input System → moteur → TLS → projection, pas une souris physique ni le focus natif simultané. Le placement des badges n'est inspecté que sur les tailles/orientations couvertes ; s'il n'existe aucune zone sûre, le code peut omettre un badge dans une géométrie non reproduite. Aucun essai humain Windows, microphone, Internet ni approbation esthétique du créateur n'est déclaré. Aucun service externe ou package n'a été ajouté.

## Self-Check: PASSED

Fichiers de code, notice, rapports XML, manifeste de build et commits cités vérifiés localement ; aucune suppression de fichier dans les commits du plan. Les documents globaux STATE/ROADMAP/REQUIREMENTS restent au coordinateur racine selon la répartition explicite.
