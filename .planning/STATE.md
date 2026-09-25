---
gsd_state_version: 1.0
milestone: v1.0
milestone_name: milestone
status: executing
stopped_at: Plans 01-01 et 01-02 vérifiés ; plan 01-03 en cours vers la démo Mac autorisée.
last_updated: "2026-09-25T16:14:16.554Z"
last_activity: 2026-09-25
progress:
  total_phases: 6
  completed_phases: 0
  total_plans: 6
  completed_plans: 2
  percent: 0
---

# Project State

**Statut : exécution autorisée des plans 01-01 à 01-03 jusqu’à une démo Mac observable ; 01-01 et 01-02 terminés, 01-03 en cours.**

## Project Reference

See: .planning/PROJECT.md (updated 2026-09-25)

**Core value:** Permettre à un groupe d'amis de vivre une partie complète de Loup-Garou, conviviale et riche en déduction, avec des règles fiables et des actions secrètes préservées.
**Current focus:** Phase 01 — Prendre place autour du feu

## Current Position

Phase: 01 (Prendre place autour du feu) — EXECUTING
Plan: 3 of 6
Status: Executing plan 01-03
Last activity: 2026-09-25

Progress: [░░░░░░░░░░] 0%

Unity 6000.3.17f1 avec URP est retenu. Le créateur a confirmé un PC Windows de test ; les premiers Players viseront Windows x64 et macOS Apple silicon. Les services réseau/vocal restent à choisir aux phases correspondantes. Le projet Unity et le Player Mac existent depuis 01-01 ; le build Windows est produit mais n’a pas été exécuté sur Windows. Les six exigences et les 17 décisions de phase 1 sont couvertes par les plans contrôlés.

## Performance Metrics

**Velocity:**

- Total plans completed: 2
- Average duration: 24 min
- Total execution time: 0.8 hours (plans terminés)

**By Phase:**

| Phase | Plans | Total | Avg/Plan |
|-------|-------|-------|----------|
| Phase 1 — exécution en cours | 2/6 | 48 min | 24 min |

**Recent Trend:**

- Last completed plans: 01-01 — 15 min ; 01-02 — 33 min
- Trend: Première tranche exécutée

## Accumulated Context

### Decisions

- 2026-09-25 : demande d’autonomie ; point d’arrêt proposé = démo Mac après 01-03. Revue intermédiaire de l’assise préparée sans interrompre cette tranche, avis créateur à recueillir sur la démo. Exécution séquentielle Codex dans ce checkout ; `workflow.use_worktrees=false` car le workflow GSD ne prend pas en charge l’isolation automatique des agents Codex. Sources artistiques préexistantes conservées.

Les décisions de cadrage figurent dans PROJECT.md ; les règles étudiées et leurs limites dans docs/REFERENCE-LOUPGAROU.md. Les décisions détaillées de phase 1 sont conservées dans `.planning/phases/01-prendre-place-autour-du-feu/01-CONTEXT.md` : reprendre ce document sans refaire les questions déjà traitées.

- Unity, Windows/macOS, parties privées de 6 à 12 amis, caméra à la première personne assise autour du feu sont confirmés ; Steam reste la destination ultérieure.
- Villageois, Loup-Garou, Voyante, Sorcière et Petite Fille sont retenus pour le premier jalon, avec le Capitaine ; les compositions précises restent ouvertes.
- DA médiévale stylisée confirmée : personnages expressifs, feu chaleureux, village mystérieux. La première planche a reçu un retour positif explicite sur le personnage assis autour du feu. Un essai Blender des volumes et de la pose est produit ; les détails et assets définitifs restent à revoir.
- Le créateur veut des personnages, décors, objets et textures originaux créés dans Blender, avec sources conservées et itération sur ses retours. Voir docs/art/ASSET-WORKFLOW.md. Pas de modèles de pack ni de textures de banque dans le parcours retenu.
- Vocal des vivants ouvert jour/nuit par défaut, silence nocturne optionnel, morts à l'écoute des vivants avec vocal séparé, puis vocal commun en fin de partie ; secrets textuels.
- Référence du plugin préservée : pas de victoire à parité seule, pas de voix double du Capitaine, une potion maximum par tour de Sorcière, écoute pseudonyme de la Petite Fille sans noms ni votes réservés. Les anomalies ne sont pas automatiquement reproduites.
- GSD interactif, granularity standard, un plan à la fois, vérifications actives, pas de recherche ni d'avancement automatiques ; Astra high pour planification, Sol medium pour exécution et vérifications courantes.

### Pending Todos

Les essais procéduraux v01 et v02 ont été rejetés. Le GLB fourni sert désormais de base dans `art/blender/personnage-rig-v02/`, ouvert et sauvegardé dans Blender via MCP. Le mouvement tête/cou et la cinématique des membres ont été contrôlés. Les yeux ne sont pas séparés et les fortes flexions révèlent encore des étirements des vêtements ; ce rig reste un prototype.

Le brief `docs/art/VILLAGE-BRIEF.md` reprend les choix approuvés : place centrale intime, bancs adaptés aux 6–12 participants, pavés anciens, maisons à colombages, auberge et profondeur des ruelles. La lumière suit le cycle jour/nuit avec transitions progressives ; la vue assise stable à 360° montre le corps sans repère central. Le décor reste à créer ; les dimensions et implantations précises restent à concevoir. Les apparences spécifiques viendront plus tard ; le Chasseur reste hors du premier jalon.

### Blockers/Concerns

- Contrôle UI natif du Player tenté après 01-01 : le Mac est verrouillé ; ne pas tenter de contourner ce verrou. Les tests automatisés et la production d’assets continuent ; essai souris réel à présenter lorsque la démo sera prête et le Mac déverrouillé.

- Licence Unity, module Windows Mono, premier test PlayMode et builds Mac/Windows vérifiés au plan 01-01 ; Player Mac lancé avec capture réelle. Plan 01-02 : assise, cinq clips Generic, textures et roundtrip Blender/Unity vérifiés, originaux inchangés. Restent à éprouver : corps en vue à 360°, cercle à 6/12 et lancement sur un vrai PC Windows ; avis artistique du créateur toujours attendu. Le rendu des yeux fermés est différé.
- Avant phases 2–3 : réseau/hébergement, invitations et prérequis, politique de déconnexion et départ de l'hôte, compositions Villageois/Loups et anomalies du cycle/vote. La phase 3 proposée refuse les rôles encore indisponibles.
- Avant phase 4 : compositions parmi les cinq types de rôles, multiplicité des pouvoirs, potions concurrentes, révocation des accès, présentation de la nuit et point de vue des morts.
- Avant phase 5 : service et contrôles vocaux, comportement sans micro, écoute simultanée et interaction avec le silence nocturne. Avant phase 6 : participants et machines disponibles pour la recette mixte à 6 et 12.

La liste complète des choix ouverts figure dans REQUIREMENTS.md. Ces décisions seront traitées avant les plans concernés ; elles ne constituent pas une architecture déjà approuvée.

## Deferred Items

Aucun jalon antérieur clôturé. Les autres rôles, les ressources artistiques définitives et la publication commerciale Steam sont hors de ce premier jalon, conformément aux exigences v2.

## Session Continuity

Last session: 2026-09-25T15:13:37.588Z
Stopped at: Plans 01-01 et 01-02 vérifiés ; plan 01-03 en cours vers la démo Mac autorisée.
Resume file: .planning/phases/01-prendre-place-autour-du-feu/01-03-PLAN.md
Next action: Terminer 01-03 ; montrer la démo Mac et ses captures avant toute suite. Ne pas attribuer au créateur une validation artistique qu’il n’a pas encore donnée.
