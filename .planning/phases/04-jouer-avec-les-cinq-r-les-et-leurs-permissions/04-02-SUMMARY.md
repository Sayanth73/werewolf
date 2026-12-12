---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
plan: "02"
subsystem: game, multiplayer, ui
tags: [voyante, tls, projection, input-system, unity]
requires:
  - phase: 03-07
    provides: visée centrale, propriétaire unique d'entrée, menus et scène contrôlés
  - phase: 04-01
    provides: composition autoritaire des rôles et distribution secrète
provides:
  - consultation Voyante privée et limitée à une fois par nuit
  - ordonnanceur nocturne Voyante → Loups → Sorcière et continuation de succession
  - parcours scène → TLS → résultat personnel et preuves Mac Player
affects: [04-03, 04-04, 04-06]
tech-stack:
  added: []
  patterns: [projection personnelle avant codec, permission d'état et validation temporelle à réception]
key-files:
  created: [Unity/Assets/Tests/EditMode/GameSeerTests.cs, Unity/Assets/Tests/PlayMode/GameSeerNetworkTests.cs]
  modified: [Unity/Assets/Scripts/Game/GameRules.cs, Unity/Assets/Scripts/Game/GameProjection.cs, Unity/Assets/Scripts/Multiplayer/GameWire.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, Unity/Assets/Scripts/Multiplayer/SceneVoteInteraction.cs]
key-decisions:
  - "CanConsult est projeté depuis l'état autoritaire ; Apply refuse à Now >= Deadline et Tick révoque la projection."
  - "Un résultat conserve son NightNumber et son propriétaire après la mort, sans historique public ; reset le purge."
  - "Une ouverture automatique du résultat neutralise le Submit seulement pour sa frame, y compris après réponse invitée asynchrone."
requirements-completed: [ROLE-03]
requirements-contributed: [SCENE-02, SECRET-02]
duration: 47min
completed: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 4 Plan 02 : consultation de la Voyante

**La Voyante vivante vise un autre personnage vivant, consulte son rôle porté une fois par nuit et retrouve seule son dernier résultat après fermeture du tour ou mort.**

## Référence et comportement livré

| Étape | Référence du plugin | Comportement conservé et preuve |
|---|---|---|
| Contrat et autorité | `docs/reference-plugin/02-roles-village-et-liens.md` § « Voyante » ; `01-cycle-votes-et-victoire.md` §§ 2/4 | Autre vivant, rôle porté plutôt que camp, 15 s, aucun choix automatique, même cible permise une nuit ultérieure. `GameSeerTests` vérifie action, échéance, doublon et nuit suivante. |
| Permissions et interaction | `04-visibilite-chats-et-interactions.md` §§ 1/4/5 | Réveil personnel, avatar visible pour la Voyante sans réveiller les dormeurs ; geste de visée/clic traduit dans la scène Unity, sans liste de personnes. `GameSeerNetworkTests` et les deux Players exercent le routeur, TLS et les vues distinctes. |
| Secret et présentation | `04-visibilite-chats-et-interactions.md` §§ 1/4 ; skill `apple-design` | Résultat réservé au propriétaire, titre et chrono lisibles dans les panneaux, fermeture/réouverture par contrôles clavier. DTO/octets tiers alternatifs restent identiques ; captures 100/150 % et 960×540 inspectées, secrets remplacés dans la présentation avant écriture. |

La conservation du **dernier** résultat avec `NightNumber`, la succession de Capitaine pendant le tour, les contrôles au clavier et la présentation Unity sont des adaptations de ce jeu documentées dans `04-CONTEXT` et le plan, pas des comportements prétendus exécutés dans le plugin Minecraft.

## Tâches et commits

1. **T1 — contrats et RED métier** : `bd41040` ajoute les contrats typés, codec et test d'autorité. XML RED `artifacts/tests/20260926T151142Z-b1149004/results.xml` : 1 test exécuté, échec d'assertion `CanConsult`, compilation réussie. `6aca9e1` livre l'autorité et le premier GREEN `artifacts/tests/20260926T151341Z-6cf40fac/results.xml` : 1/1.
2. **T2 — boucle jouable** : `32ff7da` branche `TryConsultRole` sur la même séquence de commande que le vote, la visée `SceneVoteInteraction`, la carte, le résultat personnel et le chrono des panneaux. `GameSeerNetworkTests` passe 1/1 dans `artifacts/tests/20260926T152511Z-582cc1c6/results.xml`. L'Editor y avance explicitement InputSystem et `LobbyMenu.Update` : c'est une caractérisation du routeur, pas une preuve de frames moteur naturelles.
3. **T3 — frontières et confidentialité** : `ecfc2ec` couvre cibles interdites, échéance exacte, doublon, nuit suivante, mort, succession, reset, codec malformé, writer TLS retenu/révoqué et octets tiers au calendrier public identique. EditMode `artifacts/tests/20260926T154122Z-25d930d0/results.xml` : **9/9**. PlayMode final `artifacts/tests/20260926T155506Z-ea56443d/results.xml` : **3/3**, dont les deux compléments socket/DTO. Les comparaisons de payload utilisent `SequenceEqual` et des assertions booléennes pour éviter un dump d'octets privés en cas d'échec. Régression ciblée `SceneVoteInteractionTests` : **3/3** dans `artifacts/tests/20260926T154739Z-5ee6b54a/results.xml`.

Le protocole réseau passe à la version 8 sans modifier l'en-tête `WW2`. Les cinq valeurs de rôle restent valides dans le codec, mais `SupportedRoles` n'admet à ce stade que Villageois, Loup-Garou et Voyante. Le curseur nocturne fixe prévoit Sorcière et la saute tant qu'elle est absente.

## Preuve Player et rendu

Build Mac Mono Unity 6000.3.17f1 : `artifacts/builds/20260926T154429Z-e328e51d/macos/WerewolfPhase01.app` ; manifeste dans le même répertoire, archive SHA-256 `a68b6a3756bc894465c0fdee92695af1bc7f1b4401db95a11179b528d4bdca95`.

| Rapport | Geste et résultat |
|---|---|
| `artifacts/game/20260926T154505Z-416cef0f/seer-host` | Hôte Voyante : Espace via InputSystem, 2 Players et 4 autres sessions TLS, résultat visible après la frame d'ouverture, puis Échap/réouverture clavier sans deuxième commande. |
| `artifacts/game/20260926T154520Z-1a1c0f02/seer-guest` | Invité Voyante : Entrée via InputSystem et réponse TLS asynchrone ; hôte dormeur sans résultat. |
| `artifacts/game/20260926T154713Z-3966c38f/seer-guest` | Même parcours invité à 960×540 avec texte 150 % ; chrono Discussion séparé du composeur et résultat lisible. |

Les deux parcours vérifient en mémoire le libellé exact cible/rôle avant expurgation, le résultat persistant lors du passage aux Loups et l'absence de résultat chez le dormeur. Les captures `seer-result-100.png`, `seer-result-150.png` et `seer-discussion-150.png` restent inspectables sans rôle privé écrit. Le mode QA masque le résultat **dans la présentation**, y compris après reconstruction du panneau ; les rapports ne contiennent que des prédicats. Deux fenêtres ne peuvent pas posséder simultanément le focus natif : le pilote rejoue explicitement l'état de focus avant d'injecter les touches, puis laisse les frames Unity normales consommer les événements. Cela prouve le routage InputSystem/jeu dans les Players, pas un geste humain sur deux fenêtres.

## Corrections issues de la revue

- **S-01, cache/échéance** : droit projeté depuis l'état ; refus strict à l'échéance avant Tick puis révocation après Tick, sans deuxième ordonnanceur.
- **S-02, même Submit** : `CanvasGroup` devient immédiatement non interactif lorsque le résultat automatique s'ouvre, depuis Vue ou un autre menu, puis est réactivé à la frame suivante.
- **S-03, codec** : WriteView et ReadView rejettent cible de résultat hors roster ou résultat de la nuit courante avec `CanConsult` encore ouvert.
- **S-04, Discussion** : une seule réserve de hauteur place chrono, composeur et viewport sans recouvrement ; rendu vérifié à 1280×720 et 960×540/150 %.
- **S-05, refus** : « Tour terminé », « Cible indisponible » et refus local neutre pour la Voyante ; les copies des votes restent inchangées.

Ces corrections relèvent de la règle GSD 1 (bugs et manques constatés pendant T3). Aucun package, transport secondaire, voix ou asset n'a été ajouté.

## Limites et suite

Les tests EditMode de succession utilisent une fixture interne explicite ; la comparaison de deux résultats privés alternatifs à calendrier public égal est également une fixture, pas deux parties TLS distinctes. Le test socket retient un `GazeIntent` de l'invité Voyante, révoque sa permission puis vérifie que le frame est abandonné et qu'un `Ping` autorisé passe ; il ne prétend pas couvrir toutes les permutations du transport. Les captures et tests locaux ne valent ni recette humaine, ni approbation esthétique, ni validation Windows/Internet. La revue indépendante est consignée séparément dans `04-SEER-REVIEW.md` par l'orchestrateur.

Le plan 04-03 peut utiliser le curseur et les gardes privés livrés ici, sous sa décision mise à jour : choix Vie/Mort puis premier clic admissible direct, sans confirmation. Aucun code Sorcière n'a été engagé dans 04-02.

## Self-Check: PASSED

Les fichiers de test `.cs/.meta`, le build, les XML et les rapports cités existent ; les commits `bd41040`, `6aca9e1`, `32ff7da` et `ecfc2ec` sont présents. Les 3 cas du XML PlayMode final sont `Passed` et les assertions de comparaison d'octets sont neutres.
