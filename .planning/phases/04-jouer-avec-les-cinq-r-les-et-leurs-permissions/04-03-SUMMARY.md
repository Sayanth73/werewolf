---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
plan: "03"
subsystem: game, multiplayer, ui
tags: [sorciere, potions, tls, scene, input-system, unity]
requires:
  - phase: 04-02
    provides: ordonnanceur nocturne et résultats privés
  - phase: 03-07
    provides: visée/clic et interface commune
provides:
  - potions personnelles, une action par nuit et aube atomique
  - fenêtre Vie/Mort puis premier clic sur avatar admissible, sans confirmation
  - preuves du parcours naturel sur deux Players Mac
affects: [04-04, 04-05, 04-06, 04-07]
tech-stack:
  added: []
  patterns: [autorité unique, projection avant codec, sélection locale sans consommation]
key-files:
  created: [Unity/Assets/Tests/EditMode/GameWitchTests.cs, Unity/Assets/Tests/EditMode/GameWitchEdgeTests.cs, Unity/Assets/Tests/PlayMode/GameWitchNetworkTests.cs]
  modified: [Unity/Assets/Scripts/Game/GameRules.cs, Unity/Assets/Scripts/Game/GameProjection.cs, Unity/Assets/Scripts/Multiplayer/GameWire.cs, Unity/Assets/Scripts/Multiplayer/LobbySession.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, Unity/Assets/Scripts/Multiplayer/SceneVoteInteraction.cs, Unity/Assets/Scripts/Multiplayer/GameEvidence.cs, tools/unity/game_probe.py]
requirements-completed: [ROLE-04]
requirements-contributed: [SCENE-02, SECRET-02, LOBBY-05]
duration: 60min
completed: 2026-09-26
metrics:
  tasks: 3
  editmode_witch_passed: 17
  playmode_witch_passed: 2
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 4 Plan 03 : Sorcière par clic direct

La Sorcière ouvre le choix Vie/Mort, arme une potion sans rien consommer, puis utilise son pouvoir au premier clic admissible dans la scène. Échap revient au choix sans coût ; aucune confirmation supplémentaire.

## Référence et comportement vérifié

| Étape | Référence | Comportement et preuve |
|---|---|---|
| Autorité | `docs/REFERENCE-LOUPGAROU.md`, chapitre02 §Sorcière, chapitre01 §§2/3 | Tour30 s après les loups et une transition3 s, vie sur la vraie victime, mort sur un vivant soi compris, au plus une potion par nuit et une de chaque type par partie. 17 cas métier couvrent refus, deadline avant Tick, doublons, nuits suivantes, ressources épuisées, succession, reset et Draw. |
| Interaction | Chapitre04 §5 et `DECISION-SORCIERE-ACTION-DIRECTE.md` | Choix local puis clic immédiat, sans liste de cibles ni confirmation. Deux Players prouvent touche maintenue sans envoi, Échap gratuit, second choix puis un seul clic accepté. Le parcours Vie par visée est la demande Unity du créateur ; le plugin utilise directement sa victime prévue. |
| Secrets et aube | Chapitre04 §§2/4 et chapitre01 §3 | Victime reçue seulement par la propriétaire vivante autorisée ; aucune WitchView chez un tiers. WolfResult déjà connu des loups reste stable avant l’aube. Les morts par poison et loups ont la même cause publique Night, puis la victoire est calculée après toutes les morts. Tests DTO/octets en mémoire, TLS et Players. |
| Présentation | Skill `apple-design` lu et appliqué, `04-UI-SPEC` | Retour immédiat, navigation et chrono fixes, visée avec pouvoir/cible/Échap, texte100/150%, défilement et navigation clavier en960×540. Rendus réellement inspectés ; aucune approbation esthétique implicite. |

Le poison sur cible déjà condamnée est refusé sans coût : correction de l’anomalie du plugin explicitement définie dans `04-CONTEXT`, pas une règle attribuée au code Java. Le protocole est porté à9, sans changer le format d’invitation WW2. Villageois, Loups, Voyante et Sorcière sont admis ; Petite Fille reste pour04-04.

## Tâches et commits

| Commit | Livraison |
|---|---|
| `44a38b0` | T1 : contrats privés, codec et RED métier de sauvetage, compilation réussie. |
| `22a1ab1` | T2/T3 : autorité, projection, commande de session, cas limites et anonymat des causes de mort. |
| `7142c3c` | T2 : menu, sélection de potion, clic de scène, admission et deux essais de production TLS. |
| `309ee74` | T3 : scénarios graphiques hôte/invité et validation Python stricte. |
| `a5db0fc` | Correction du focus clavier à la réouverture, décelée par le Player. |
| `c25eabb` | Conservation du haut du menu lors d’un agrandissement du texte ; preuves100/150 et interaction150 dans la petite fenêtre. |
| `c7a5cec` | Deux intentions TLS concurrentes retenues avant un même Pump : seul le poison initial est accepté, la vie suivante n’est pas consommée. Tests uniquement, après le build final. |

## Vérifications

- RED métier T1 : `artifacts/tests/20260926T161654Z-7f5f99b2/results.xml`, 1 cas exécuté et assertion de sauvetage en échec attendu. Ce RED n’est pas une erreur de compilation ou un timeout.
- Sorcière EditMode : `artifacts/tests/20260926T163553Z-06b07562/results.xml`, **17/17**. Régression du codec Voyante : `163656Z-f901585e`, **9/9**.
- Sorcière PlayMode final : `artifacts/tests/20260926T171616Z-86869d49/results.xml`, **2/2**. Vie hôte via vrai callback de bouton sous touche maintenue, puis clic InputSystem ; invité avec deux intentions TLS dans le même Pump, première seule acceptée, deux décès nocturnes publiquement indistinguables. La partie Editor du bouton est une caractérisation ; les Players prouvent le Submit naturel.
- Composition après activation : `170412Z-b37b244d`, **10/10**. Menus après dernière correction : `171155Z-fa1d537e`, **10/10**. `game_probe.py --self-test` et `git diff --check` passent.
- Revue indépendante Astra de l’autorité : aucun constat matériel ouvert. Détails et corrections W01/W02/W03 dans `04-WITCH-REVIEW.md`.

## Preuves Player et rendu

Build Mac Mono arm64 : `artifacts/builds/20260926T171241Z-6870ca77/macos/WerewolfPhase01.app`, source `c25eabb`, archive SHA-256 `5bcc373108fd06ebab272765f942d0a8e3027bc79ac75e08b68e9cb6cc922984`.

| Rapport sur ce build | Parcours |
|---|---|
| `artifacts/game/20260926T171344Z-ac22485d/witch-host` | Vie : choix Espace maintenu/relâché, Échap, nouveau choix, visée basse sur soi, un clic, survie à l’aube ; autre Player endormi sans données Sorcière. |
| `artifacts/game/20260926T171315Z-5ea76281/witch-guest` | Mort invitée à960×540 : choix Entrée, même retour/maintien, cible visible différente de la victime, un clic et réponse TLS. Interaction clavier conservée à150%, deux morts publiques Night à l’aube. |
| `artifacts/game/20260926T171445Z-01a4d1b0/seer-guest` | Régression du parcours Voyante invité, résultat privé stable malgré le changement commun de garde/focus des menus. |

Chaque scénario emploie deux Players graphiques et quatre autres sessions TLS QA, avec horloge injectée monotone et distribution déterministe. Les captures choix/retour/visée100/150%, haut et bas des menus défilants, ont été inspectées. Le pilote expurge les cibles dans la présentation avant écriture ; les rapports ne publient que des prédicats. La restauration explicite du focus avant visée et les périphériques virtuels ne constituent pas un geste humain sur deux fenêtres.

## Écarts corrigés et limites

La revue a corrigé la distinction publique poison/attaque et l’accès d’une Sorcière morte à une nouvelle victime. Le Player a révélé la perte de navigation Tab après retour au choix ; l’inspection150% a révélé un saut au bas du menu lors de l’agrandissement. Tous sont corrigés, avec preuves associées. Les premiers essais Editor avaient une horloge de test trop courte et un Submit clavier manuel non représentatif ; ils ne sont pas présentés comme des RED métier. Le vrai parcours de clavier est éprouvé dans les Players.

Aucune suite globale répétée ici ; campagne complète prévue04-07. Pas de nouvel essai Windows, de réseau Internet ou de contrôle humain souris/microphone. Décor, lumière artistique finale et déformations du prototype restent différés. ROLE-04 est vérifiée localement ; les exigences transversales restent partielles jusqu’aux plans suivants.

## Self-Check: PASSED

Sources et `.meta` suivis, références du plugin et adaptations identifiées, XML frais lus, builds hachés et deux rapports Player concordants, rendus inspectés. Aucun constat matériel ouvert dans ce plan. Suite autorisée :04-04 Petite Fille, puis04-05…07 et phase05.
