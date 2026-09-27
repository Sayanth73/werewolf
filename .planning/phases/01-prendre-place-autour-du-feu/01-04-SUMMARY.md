---
phase: 01-prendre-place-autour-du-feu
plan: "04"
subsystem: village-scenery
status: delivered-locally-human-art-review-open
requirements-completed: [ART-01, ART-02]
completed: 2026-09-27
---

# 01-04 — Première mise en place du village

Place pavée originale et 18 bâtiments, auberge, deux ruelles profondes, arbres et tour intégrés au `Village.prefab` dans Campfire. Sources Blender modifiables conservées ; export FBX, palette et provenance versionnés. Personnage, rig, bancs, feu et mécanique du cercle conservés. Source des bâtiments rouverte dans Blender et empreintes contrôlées. Géométrie finale : sol 437 052 triangles, bâtiments/végétation 257 706 ; aucune revendication de budget performance final.

Référence obligatoire : `docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. Décor sans colliders de ciblage, positions assises et permissions privées inchangées. Apple Design lu personnellement pour la présentation, le cadrage et la hiérarchie ; résultat inspecté dans le vrai Player.

## Preuves

Voir `docs/DEMO-VILLAGE.md` pour les builds Mac/Windows, hashes, sources, captures et commandes. `artifacts/art/village-preview-v2/` contient les vues jour à 6 et 12 sur feu, opposé, ruelle, auberge et sol. Pavés sans pénétration du sol, personnages et caméra existants conservés. Le test `SeatRingTests` passe 1/1 sur cette scène (`080359Z-04181849`). Import Unity répété sans recréer les composants multijoueurs.

## Écarts et limites

Reprise anticipée expressément demandée le 27 septembre : voir la décision dédiée. Les matériaux de cette première version utilisent une palette originale et une géométrie détaillée, sans les textures basecolor initialement prévues. Les façades proviennent de variantes d'un module commun. Le décor est encore plus simple que le concept ; matières, végétation, variété et finition artistique restent à revoir avec le créateur. Pas d'approbation esthétique ni de clôture de la phase entière.
