---
phase: 01-prendre-place-autour-du-feu
plan: "05"
subsystem: public-lighting
status: delivered-locally-human-art-review-open
requirements-completed: [SCENE-01, ART-02]
completed: 2026-09-27
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# 01-05 — Lumière publique et aperçu local

Contrôleur `LightingPreview` branché au soleil, à l'appoint, au feu, au ciel original et au brouillard. Jour/nuit et transitions de cinq secondes, durées locales 2/5/10, interruption depuis l'état courant, refus des nombres invalides et durée nulle immédiate. MSAA 4×, ombres directionnelles douces et quatre cascades corrigent le premier rendu. Valeurs sérialisées dans le composant de scène plutôt qu'un ScriptableObject supplémentaire.

Adaptation Unity explicitée dans `DECISION-REPRISE-VILLAGE-2026-09-27.md` : les phases 3–5 existent désormais, le changement public `GameView.ScenePeriod` pilote donc le contrôleur. Aucun redémarrage sur mise à jour répétée. Réduction des animations respectée, y compris en cours de transition. Le voile historique n'est qu'un secours si le contrôleur est absent.

Référence : `docs/REFERENCE-LOUPGAROU.md` → chapitre 04 §§1–2,5. L'éclairage ne donne aucun droit de voir, cibler, entendre ou connaître un rôle. Les masques privés restent dans la projection et `LobbyScenePresenter`. Apple Design lu et appliqué à F1 via `UiStyle`, police OS, focus, clavier et agrandissement 100/150 % ; les vrais rendus de ces deux tailles ont été inspectés.

## Vérifications et preuves

4/4 EditMode, 8/8 présentation/périodes, puis 1/1 sièges et 2/2 lumière/aperçu sur la scène finale. Voir `docs/DEMO-VILLAGE.md` pour les chemins exacts et la distinction des révisions. Une tolérance de comparaison de couleur Unity a corrigé un test trop strict ; aucun échec fonctionnel n'est masqué. Revue indépendante : destruction du clone de ciel en édition corrigée et testée. Le protocole n'est pas présenté comme une séquence TDD RED/GREEN stricte.

Mac final `20260927T080137Z-3949ea12`, Windows `20260927T080238Z-c7115479`, même empreinte source `69c4e98e603c2c6e3dbd51d2b3b9fe75ed25cb6730104bd186086694b82ab04d`. 40 captures, quatre vidéos de transition et panneaux 100/150 % dans `artifacts/art/village-preview-v2/`. Ce sont de vrais rendus Player à avance lumineuse déterministe, pas une vidéo d'une partie réseau ni une synthèse d'image.

## Limites

Le décor et le feu conservent un rendu de prototype ; les polissages artistiques, le jugement du créateur, le test physique Windows et le budget de performance restent ouverts. Pas de nouvelle UI de rôle, paupière, permission, achat ni service public. 01-06 et 05-08 restent ouverts ; phase 6 non lancée.

## Itération après retour du créateur — 27 septembre

Le créateur a rejeté la répétition des maisons, le ciel vide et les arbres traversant les bâtiments. Nouvelle implantation de lieux distincts, traces de vie sans PNJ, ciel nuageux et enveloppes de plantation vérifiées. Voir `docs/art/VILLAGE-ITERATION-2026-09-27.md` et `docs/DEMO-VILLAGE.md` pour les sources, contrôles et paquets remplaçants. Référence plugin04 §§1–2,5 : cercle, ciblage et permissions conservés ; Apple Design §§3,14–17 : repères lisibles, transitions et UI système inchangées, captures réelles 100/150 %. Mac `20260927T083441Z-f05df062`, Windows `20260927T083551Z-ccf9f4b0` ; 48 captures et quatre transitions dans `artifacts/art/village-preview-v4/`. Avis esthétique et 01-06 restent ouverts.


## Ciel et arrière-fond — v14 à v16, 27 septembre

Après retour du créateur, quatre façades prolongent les rues et trois couches de relief boisé remplacent les formes isolées au loin. Trois passes du ciel capturées ; finale v16 avec volumes unifiés et palette mesurée. Sources Blender originales conservées, audit des trois ruelles et du plan lointain passé. Paquets Mac/Windows `20260927T133354Z-cbb512d1`, source `aab0082a` commune ; captures `village-preview-v16`. Root a inspecté jour/nuit/aube et UI100/150. Référence plugin04 §§1–2,5 : ciel public indépendant des masques privés, places/clic conservés ; diff et transitions contrôlés. Apple Design §§14,16–17 appliqués à la retenue et à la vérification en contexte. Les nuages restent simples ; avis artistique et01-06/05-08 ouverts. Voir `docs/DEMO-VILLAGE.md` pour preuves, tests et limites.


## Nuages v17 — 27 septembre

Quatre formes originales Blender exportées en atlas normales/couverture, intégrées au ciel public. Après correction des trous puis des volumes trop détachés, vrais Players jour/nuit/aube et UI100/150 inspectés. Mac/Windows `20260927T140655Z-7acb4b8e`, source `a10de485`, atlas audité ; 4/4 EditMode puis 2/2 PlayMode lumière verts (détails des révisions dans `docs/DEMO-VILLAGE.md`). Référence plugin04 §§1–2,5 : permissions privées, sièges et ciblage conservés, vérification par diff et tests lumineux. Apple Design §§14,16–17 : retenue, hiérarchie, contrôle dans le Player. Formes statiques encore sculpturales ; avis artistique et essais humains ouverts. Aucun changement du village/sol ni migration HDRP/ray tracing. 01-06/05-08 restent ouverts.


## V18 — nuages mobiles et clarification Apple Design

Nuages animés par dérive continue, groupes de vitesses différentes ; captures jour/nuit à vitesse réelle dans `artifacts/art/village-preview-v18/` (12 secondes, 121 images chacune). Comparaison des extrémités : mouvement visible, toits et lune fixes. Référence plugin04 §§1–2,5 préservée par le périmètre shader/QA, sans modification des permissions ni du ciblage. Voir `docs/DEMO-VILLAGE.md` pour les builds et limites. Le créateur précise qu'Apple Design concerne uniquement les interfaces/écritures, jamais le game design ou la DA 3D ; `AGENTS.md` corrigé pour tous les agents. 01-06/05-08 et avis esthétique restent ouverts.


## Feu v19 — essai animé

Flammes originales en séquence Blender, quatre systèmes de particules, bûches moins brillantes et lumière doucement variable. Deux passes Player ; finale Mac/Windows `20260927T151417Z-1e917e97`, source `dafe607b`. Captures `artifacts/art/village-preview-v19-final/`, vidéos jour/nuit de 20 secondes (201 images à 10 Hz, horodatages réels), trois angles QA exploitables et vue assise contrôlés (la quatrième vue QA est masquée par un banc/avatar). Plus aucun ancien cône visible, quatre systèmes, aucun collider ; 2/2 tests lumière verts sur la première passe. Référence plugin04 §§1–2,5 : visibilité privée et clic préservés, effet public sans dépendance aux rôles. Apple Design ne concerne pas cet effet. Voir `docs/art/FIRE-V19.md`. Pierres et formes des bûches encore simples, base lumineuse forte ; avis esthétique ouvert, Windows non essayé physiquement,01-06/05-08 ouverts.


## Foyer v20 — référence jqarlsson

V19 rejeté, reprise du foyer complet après accord du créateur : cinq bûches originales Blender inclinées et espacées, pierres adoucies, charbon, fissures incandescentes, double déformation des flammes et lumière relevée/adoucie. Première passe trop fermée corrigée après capture. Builds Mac/Windows `20260927T153639Z-d3918804`, source `a5e1cac92391738bf1f66b83d8e4c2b19a2128da8f855e305e2eb37ed2900c9c`, captures `village-preview-v20-final`. Référence plugin04 §§1–2,5 : effet public sans collider, siège/permissions/ciblage conservés. Deux tests lumière passent sur la première passe (`20260927T153504Z-101af22d`), puis corrections visuelles uniquement. Apple Design hors périmètre 3D. Voir `docs/art/FIRE-V20.md`. Pas d'équivalence artistique à la référence ni d'approbation présumée ; les ombres ponctuelles animées de la référence restent absentes. Windows non exécuté physiquement,01-06/05-08 ouverts.
