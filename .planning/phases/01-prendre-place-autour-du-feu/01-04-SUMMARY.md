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

## Itération après retour du créateur — 27 septembre

Le créateur a rejeté la répétition des maisons, le ciel vide et les arbres traversant les bâtiments. Nouvelle implantation de lieux distincts, traces de vie sans PNJ, ciel nuageux et enveloppes de plantation vérifiées. Voir `docs/art/VILLAGE-ITERATION-2026-09-27.md` et `docs/DEMO-VILLAGE.md` pour les sources, contrôles et paquets remplaçants. Référence plugin04 §§1–2,5 : cercle, ciblage et permissions conservés ; Apple Design §§3,14–17 : repères lisibles, transitions et UI système inchangées, captures réelles 100/150 %. Mac `20260927T083441Z-f05df062`, Windows `20260927T083551Z-ccf9f4b0` ; 48 captures et quatre transitions dans `artifacts/art/village-preview-v4/`. Avis esthétique et 01-06 restent ouverts.

### Itération village dense — 27 septembre

Le créateur précise maisons mitoyennes, îlots compacts, deux ou trois passages vers la place, style cartoon ; ses deux photos sont des références d'organisation, sans copie du réalisme. Implantation v5 : trois ruelles, 41 raccords muraux mesurés, seconde rangée de toits et végétation hors passages. Mac085537Z-1e78d6e5 / Windows085801Z-89b03afa ; captures réelles v5 et vue d'ensemble QA, SeatRing1/1. Revue indépendante sans défaut bloquant visible sur les cinq vues inspectées. Référence plugin04 §§1–2,5 conservée, Apple Design appliqué aux repères et UI100/150 inspectée. Sources et limites dans docs/DEMO-VILLAGE.md. 01-06,05-08,phase6 et jugement esthétique restent ouverts.

### Itération « ajoute de l'humain » — 27 septembre

Parcelles mitoyennes irrégulières : façades en biais/retrait et profondeurs variables ; audit sur quadrilatères réels, 41 raccords et trois passages préservés. Sol vieilli : petits pavés facettés, fissures, reprises tournées et affaissements par zones. Première passe v6 rejetée car trop neuve, v7 inspectée dans le Player par root et relecteur. Sources originales modifiables et provenance actualisées ; Mac092427Z-2667756b / Windows092523Z-70e57665. SeatRing1/1 final, UI100/150 et nuit12 inspectées. Référence plugin04 §§1–2,5 conservée ; Apple Design appliqué à la lisibilité et aux styles d'interface existants. Voir docs/DEMO-VILLAGE.md pour les preuves et limites. Jugement esthétique du créateur, 01-06 et 05-08 toujours ouverts.
