---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
plan: "04"
subsystem: game, multiplayer, ui
tags: [petite-fille, murmures, tls, permissions, unity]
requires:
  - phase: 04-03
    provides: quatre rôles jouables et parcours de pouvoirs directs
provides:
  - écoute anonyme autoritaire de la Petite Fille pendant le tour des loups
  - canal Murmures en lecture seule et révocation immédiate
  - cinq rôles réellement admis et preuves TLS à 6 et 12 participants
affects: [04-05, 04-06, 04-07]
tech-stack:
  added: []
  patterns: [DTO anonyme dédié, snapshots de droits au writer, flux privé borné]
key-files:
  created: [Unity/Assets/Tests/EditMode/GameMurmurTests.cs, Unity/Assets/Tests/PlayMode/GameMurmurNetworkTests.cs, Unity/Assets/Tests/PlayMode/GameMurmurRevocationNetworkTests.cs]
  modified: [Unity/Assets/Scripts/Game/GameChat.cs, Unity/Assets/Scripts/Game/GameRules.cs, Unity/Assets/Scripts/Multiplayer/GameChatWire.cs, Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs, Unity/Assets/Scripts/Multiplayer/LobbySession.cs, Unity/Assets/Scripts/Multiplayer/GameChatPanel.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, Unity/Assets/Scripts/Multiplayer/GameEvidence.cs, tools/unity/game_probe.py]
requirements-completed: [LOBBY-05, ROLE-05, TEXT-02]
requirements-contributed: [SCENE-02, SECRET-02]
duration: 30min
completed: 2026-09-26
metrics:
  tasks: 3
  editmode_murmurs_passed: 9
  playmode_murmurs_passed: 5
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 4 Plan 04 : les Murmures de la Petite Fille

La Petite Fille vivante lit les messages des loups sous pseudonymes pendant leur tour. Elle reste endormie, ne répond pas et ne reçoit ni leurs votes ni leurs cibles. Les cinq types de rôles sont maintenant acceptés par les compositions de production.

## Référence et comportement vérifié

| Étape | Référence | Comportement et preuve |
|---|---|---|
| Écoute | `docs/REFERENCE-LOUPGAROU.md`, chapitre 02 § Petite Fille et chapitre 04 §3 Petite Fille | Pas de tour individuel ; conversation anonymisée seule pendant Wolves. Tests d’autorité, vraies pages TLS et deux Players. |
| Vue | Chapitre 04 §§2/4 | Aucun réveil, partenaire loup, bulletin, cible, indicateur ou mouvement reçu du seul fait de l’écoute. Assertions de projection, absence de frame de vote et captures du dormeur. |
| Révocation | Chapitre 02 § Petite Fille, anomalie d’abonnement ; `04-CONTEXT` D-03 | Correction Unity déclarée : purge à fin de tour, mort, succession, résultat et reset ; aucun rattrapage de l’historique brut. Writers retenus avant transition et octets reçus inspectés en mémoire. |
| Présentation | `apple-design/SKILL.md`, `04-UI-SPEC` | Onglet Murmures, statut Lecture seule, état vide, aucun composeur ; focus clavier, texte 100/150 %, petite fenêtre et message durable de fermeture réellement inspectés. |

Le plugin utilise neuf noms liés à l’index de ses loups. L’adaptation Unity emploie une permutation CSPRNG distincte des sièges, avec jusqu’à 11 aliases stables par GameId, et corrige la borne source. Le texte libre peut volontairement nommer quelqu’un ; il n’est pas réécrit. Le flux dédié ne transporte que Alias, Text et Order, avec ses propres curseurs ; aucun AuthorId, pseudo réel ou identifiant de message source. Le protocole passe de 9 à 10, sans nouvelle trame ni transport.

## Tâches et commits

| Commit | Livraison |
|---|---|
| `e5aa8ff` | T1/T2/T3 : autorité anonyme, codec strict, droits et pages de session, admission des cinq rôles, tests métier et TLS. Le RED initial est conservé dans son XML ; contrats et implémentation sont commités ensemble après GREEN. |
| `a78b48c` | T2 : branche UI dédiée, carte pédagogique, lecture seule et explication de fermeture persistante. |
| `1e2b832` | T3 : scénario graphique invité, contrôles clavier et validateur strict des deux Players. |
| `a7bb088` | T3 : fichier de tests séparé pour mort, succession, reset et 12 TLS ; capture de fermeture à 150 %. |
| `f5df1d6` | Pilote QA : attendre le nouvel accès Commun avant de contrôler son écran, après la révocation immédiate du canal privé. |

## Vérifications

- RED métier : `artifacts/tests/20260926T172709Z-af95caca/results.xml`, un test exécuté, permission Murmurs attendue mais absente ; compilation réussie.
- Autorité et codec : `173935Z-615f2340`, **9/9**. Six audiences, 10/11 loups, aliases stables après purge/décès d’un loup, permutation indépendante du roster, nouvel ID, déduplication, débit 5/6, fenêtre 100/101, histoires interdites équivalentes, commandes forgées, bornes et UTF-8/NFC.
- Composition : `174000Z-8f29cfe2`, **10/10**. Presets avec cinq rôles disponibles, invalides et contrôle hôte conservés.
- TLS : `174123Z-866b0029`, **1/1**. Admission normale des cinq rôles, texte de loup reçu via TLS sous forme anonyme, bytes inspectés en mémoire, panneau dédié, absence de frame vers le non-membre et page retenue non transmise après fin du tour.
- Révocations supplémentaires : `174656Z-3c69f233`, **4/4**. Mort connectée à l’aube puis nuit suivante ; départ du Capitaine pendant Wolves et reprise sans replay ; résultat/retour salon/nouveau GameId ; douze connexions TLS et onze aliases distincts. La déconnexion est celle du Capitaine ; le retrait de la Petite Fille est éprouvé par sa mort, sans mutation de GameState.
- Régression du chat partagé : `174205Z-7fc1d455`, **10/10**. Self-test du validateur Python et `git diff --check` passent. Les XML ci-dessus ont été lus par root.

Les deux classes de tests réseau séparent le parcours principal et les courses de révocation pour garder chaque scénario lisible. Aucun nouveau package, service ou asset. Une erreur de compilation d’un test pendant la préparation n’est pas présentée comme un RED métier.

## Preuves Player et revue visuelle

Build final Mac arm64 : `artifacts/builds/20260926T175030Z-8cfaa62a/macos/WerewolfPhase01.app`, source `f5df1d6`, archive SHA-256 `536d70131149fa597b8e7bd6cba7d8a2759cdf2ba03df4809d71a2f6c5b996a6`.

Les deux scénarios `artifacts/game/20260926T175126Z-dff5ae60/murmurs-guest` et `murmurs-guest-960x540` passent. Chacun utilise deux Players Mac graphiques et quatre sessions TLS supplémentaires. Les Players parcourent le canal vide, la réception sous deux aliases, Tab/Maj+Tab/Espace/Échap, les vrais votes privés des loups puis la fermeture. Captures 100/150 %, dont fermeture à 150 % en 960×540, inspectées par root ; aucune saisie, identité réelle, silhouette distante, troncature ou chevauchement observé.

Un premier probe contrôlait l’écran immédiatement après la purge GameView, avant réception du ChatAccess Commun. L’assertion attend maintenant ce nouvel accès ; aucune temporisation n’est ajoutée au jeu. Les deux résolutions ont été rejouées sur le build final.

## Revue, limites et suite

Les constats M01–M04 de `04-MURMURS-REVIEW.md` sont corrigés : snapshot de droits du writer, borne/ordre inter-pages, purge avant notification UI et explication de fermeture. Aucun constat matériel ouvert dans ce plan.

LOBBY-05, ROLE-05 et TEXT-02 sont vérifiées localement. SCENE-02 et SECRET-02 restent transversales jusqu’aux plans 04-05/06. Aucun essai humain, Internet ou Windows supplémentaire n’est supposé ; la DA et le décor restent différés. La campagne complète aura lieu en 04-07.

## Self-Check: PASSED

Sources et `.meta` suivis, référence et adaptations identifiées, XML neufs lus, rapports Player concordants et rendu réellement inspecté. Suite autorisée : 04-05 présentation et visibilité, puis 04-06/07 et phase 05.
