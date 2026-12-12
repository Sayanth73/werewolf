---
phase: 01-prendre-place-autour-du-feu
plan: "04"
subsystem: village-scenery
status: delivered-locally-human-art-review-open
requirements-completed: [ART-01, ART-02]
completed: 2026-09-27
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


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

### Sol aléatoire v9 — nouvelle itération demandée

V7 encore trop parfait selon le créateur. Deux passes générées et inspectées dans les Players v8/v9 : pose sans rangées, formes et tailles différentes, pièces scindées, joints, cassures et abrasion par zones. V9 graine2709202611, 6735 pièces de pierre, sources modifiables et versions antérieures conservées. Mac102210Z-4d3210cf / Windows102457Z-c12b389b, source67021f17 commune ; 48 captures finales v9, UI100/150, SeatRing1/1 final102537Z-06d6352f. Audit géométrique de cinq graines et répétition de la graine finale, sans inventer cinq revues visuelles. Revue indépendante sans défaut matériel visible sur quatre vues. Référence plugin04 §§1–2,5 : places fixes, visibilité privée et visée/clic préservées ; Apple Design §§14–17 : hiérarchie, silhouettes, styles système et texte100/150 contrôlés. Voir docs/DEMO-VILLAGE.md pour les limites. L'avis esthétique du créateur, 01-06 et 05-08 restent ouverts.

### Complément du 27 septembre — relief doux v10

À la demande du créateur après la recherche sur les sols, deux dépressions larges et une plus douce entre feu et pieds déforment le pavage. Amplitude totale8,03cm ; affaissement ajouté maximal5,40cm. Même graine/pierres ; joints rééchantillonnés pour suivre le relief. Sources v9 conservées. Blender rouvert et géométrie contrôlée ; captures réelles jour/nuit6/12 et UI100/150 inspectées ; Mac/Windows construits. Détails, essais ciblés et limites dans `docs/DEMO-VILLAGE.md`. Référence plugin04 §§1–2,5 : sièges, visibilité privée et ciblage conservés. Apple Design §§16–17 : retenue et contrôle dans le contexte du jeu. Avis esthétique ouvert, aucun changement de phase.

### V11 — autres conseils de sol appliqués

Le créateur demande aussi l'application des conseils au-delà du relief : trois parcours d'usure, familles anciennes/arrondies/réparation, terre dans les joints, mousse hors passages, palette et chanfreins plus retenus, nuances de matière originales à deux échelles. 6 816 pièces, 504 278 triangles de sol ; relief v10 conservé. Mac111918Z-500a4869 et Windows112148Z-dad2d2ac, source commune690f6046 ; SeatRing1/1, source Blender rouverte, 48 captures et UI100/150 inspectées. Revue indépendante sans défaut géométrique gênant sur trois vues ; relation usure/trajets encore discrète dans ces cadrages. Référence plugin04 §§1–2,5 : sièges, visibilité privée et ciblage conservés, vérifiés par périmètre du diff et test des places. Apple Design §§16–17 : hiérarchie et inspection en situation. Voir `docs/DEMO-VILLAGE.md` pour preuves et limites. Windows non exécuté physiquement, avis esthétique et01-06/05-08 ouverts.

### V13 — terre, herbe et relief perceptibles

Après retour du créateur sur v11, deux passes réelles v12/v13 : passages de terre dégarnis, touffes originales en volume, relief accentué hors des appuis et matière procédurale de terre. La première passe a été revue puis corrigée. V13 : 6 271 pierres, 62 touffes, source Blender rouverte, SeatRing1/1 (`131749Z-edddb85c`), captures6/12 et UI100/150 inspectées par root. Mac131622Z-c4b8ab99 / Windows131712Z-316b7881, source008848d0 commune. Référence plugin04 §§1–2,5 : places, visibilité et clic préservés ; diff et test du cercle contrôlés. Apple Design §§16–17 appliqués au contrôle en contexte et à la lisibilité. Terre et herbe visibles de jour ; centre du cercle encore plus plat, contours nocturnes marqués. Voir `docs/DEMO-VILLAGE.md`. Avis artistique,01-06/05-08 et essai Windows physique ouverts.


## Ciel et arrière-fond — v14 à v16, 27 septembre

Après retour du créateur, quatre façades prolongent les rues et trois couches de relief boisé remplacent les formes isolées au loin. Trois passes du ciel capturées ; finale v16 avec volumes unifiés et palette mesurée. Sources Blender originales conservées, audit des trois ruelles et du plan lointain passé. Paquets Mac/Windows `20260927T133354Z-cbb512d1`, source `aab0082a` commune ; captures `village-preview-v16`. Root a inspecté jour/nuit/aube et UI100/150. Référence plugin04 §§1–2,5 : ciel public indépendant des masques privés, places/clic conservés ; diff et transitions contrôlés. Apple Design §§14,16–17 appliqués à la retenue et à la vérification en contexte. Les nuages restent simples ; avis artistique et01-06/05-08 ouverts. Voir `docs/DEMO-VILLAGE.md` pour preuves, tests et limites.
