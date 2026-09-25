---
gsd_state_version: 1.0
milestone: v1.0
milestone_name: milestone
status: discussing
stopped_at: "Ambiance lumineuse terminée. Début du sujet Vue depuis le siège : visibilité du corps du joueur lorsqu’il regarde vers le bas à préciser."
last_updated: "2026-09-25T14:29:44.894Z"
last_activity: 2026-09-25 — Tombée de la nuit progressive confirmée, en quelques secondes ; soleil descendant, ciel qui s’assombrit, feu plus présent. Les choix d’ambiance lumineuse sont recueillis.
progress:
  percent: 0
---

# Project State

**Statut : exigences et feuille de route approuvées — phase 1 en discussion ; premier personnage articulé dans Blender, aucune implémentation Unity commencée.**

## Project Reference

See: .planning/PROJECT.md (updated 2026-09-25)

**Core value:** Permettre à un groupe d'amis de vivre une partie complète de Loup-Garou, conviviale et riche en déduction, avec des règles fiables et des actions secrètes préservées.
**Current focus:** Phase 1 : lumière cadrée ; discussion de la vue depuis le siège, puis de la composition du village.

## Current Position

Phase: 1 sur 6 (Prendre place autour du feu) — discussion ; aucune exécution
Plan: Aucun ; nombre de plans TBD
Status: discussing phase 1
Last activity: 2026-09-25 — Tombée de la nuit progressive confirmée, en quelques secondes ; soleil descendant, ciel qui s’assombrit, feu plus présent. Les choix d’ambiance lumineuse sont recueillis.

Progress: [░░░░░░░░░░] 0%

Unity est le moteur confirmé ; sa version, le service réseau et le service vocal restent à choisir. Aucun projet Unity n'est implémenté. Le périmètre, les 41 exigences et la feuille de route en six phases sont approuvés ; la phase 1 doit être discutée puis planifiée.

## Performance Metrics

**Velocity:**

- Total plans completed: 0
- Average duration: Non applicable — aucune exécution
- Total execution time: 0 hours

**By Phase:**

| Phase | Plans | Total | Avg/Plan |
|-------|-------|-------|----------|
| Phase 1 — discussion | 0 | - | - |

**Recent Trend:**

- Last 5 plans: Aucun
- Trend: Non applicable

## Accumulated Context

### Decisions

Les décisions de cadrage figurent dans PROJECT.md ; les règles étudiées et leurs limites dans docs/REFERENCE-LOUPGAROU.md.

- Unity, Windows/macOS, parties privées de 6 à 12 amis, caméra à la première personne assise autour du feu sont confirmés ; Steam reste la destination ultérieure.
- Villageois, Loup-Garou, Voyante, Sorcière et Petite Fille sont retenus pour le premier jalon, avec le Capitaine ; les compositions précises restent ouvertes.
- DA médiévale stylisée confirmée : personnages expressifs, feu chaleureux, village mystérieux. La première planche a reçu un retour positif explicite sur le personnage assis autour du feu. Un essai Blender des volumes et de la pose est produit ; les détails et assets définitifs restent à revoir.
- Le créateur veut des personnages, décors, objets et textures originaux créés dans Blender, avec sources conservées et itération sur ses retours. Voir docs/art/ASSET-WORKFLOW.md. Pas de modèles de pack ni de textures de banque dans le parcours retenu.
- Vocal des vivants ouvert jour/nuit par défaut, silence nocturne optionnel, morts à l'écoute des vivants avec vocal séparé, puis vocal commun en fin de partie ; secrets textuels.
- Référence du plugin préservée : pas de victoire à parité seule, pas de voix double du Capitaine, une potion maximum par tour de Sorcière, écoute pseudonyme de la Petite Fille sans noms ni votes réservés. Les anomalies ne sont pas automatiquement reproduites.
- GSD interactif, granularity standard, un plan à la fois, vérifications actives, pas de recherche ni d'avancement automatiques ; Astra high pour planification, Sol medium pour exécution et vérifications courantes.

### Pending Todos

Les essais procéduraux v01 et v02 ont été rejetés. Le GLB fourni sert désormais de base dans `art/blender/personnage-rig-v02/`, ouvert et sauvegardé dans Blender via MCP. Le mouvement tête/cou et la cinématique des membres ont été contrôlés. Les yeux ne sont pas séparés et les fortes flexions révèlent encore des étirements des vêtements ; ce rig reste un prototype.

Le brief `docs/art/VILLAGE-BRIEF.md` conserve la demande de village médiéval assez grand et de bancs adaptés aux 6–12 participants. Proposition : place centrale, feu, banc individuel réutilisable et façades modulaires, puis scène jouable. Le décor reste à créer ; les rayons des places et les bâtiments proposés ne sont pas encore un concept validé. Les apparences spécifiques peuvent venir plus tard ; le Chasseur reste hors du premier jalon. Préciser maintenant l'ambiance, le point de vue assis et les essais de la phase 1.

### Blockers/Concerns

- Au début de phase 1 : poursuivre la déclinaison de la DA à partir du concept et de l'essai Blender, notamment nuit, silhouettes et niveau de détail. Préciser aussi version Unity, compatibilité macOS, distribution de test et droits des ressources.
- Avant phases 2–3 : réseau/hébergement, invitations et prérequis, politique de déconnexion et départ de l'hôte, compositions Villageois/Loups et anomalies du cycle/vote. La phase 3 proposée refuse les rôles encore indisponibles.
- Avant phase 4 : compositions parmi les cinq types de rôles, multiplicité des pouvoirs, potions concurrentes, révocation des accès, présentation de la nuit et point de vue des morts.
- Avant phase 5 : service et contrôles vocaux, comportement sans micro, écoute simultanée et interaction avec le silence nocturne. Avant phase 6 : participants et machines disponibles pour la recette mixte à 6 et 12.

La liste complète des choix ouverts figure dans REQUIREMENTS.md. Ces décisions seront traitées avant les plans concernés ; elles ne constituent pas une architecture déjà approuvée.

## Deferred Items

Aucun jalon antérieur clôturé. Les autres rôles, les ressources artistiques définitives et la publication commerciale Steam sont hors de ce premier jalon, conformément aux exigences v2.

## Session Continuity

Last session: 2026-09-25
Stopped at: Ambiance lumineuse terminée. Début du sujet Vue depuis le siège : visibilité du corps du joueur lorsqu’il regarde vers le bas à préciser.
Resume file: .planning/phases/01-prendre-place-autour-du-feu/01-DISCUSS-CHECKPOINT.json
Next action: Préciser la présence du corps en vue à la première personne, puis les autres choix utiles de la vue assise et du village.
