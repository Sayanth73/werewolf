---
phase: 05-parler-ensemble-selon-son-tat-dans-la-partie
plan: "03"
subsystem: multiplayer-audio
tags: [unity, tls, voice, permissions, accessibility]
requires:
  - phase: 05-02
    provides: bounded authenticated voice transport and playback
provides:
  - Living, dead, silent-night and result voice routing based on public state
  - Host night-silence option carried in strict lobby snapshots
  - Voice generation revocation before public transitions and regrant after projection
affects: [05-04, 05-05, 05-08]
tech-stack:
  added: []
  patterns: [public permission projection, generation purge, host-authoritative lobby setting]
key-files:
  created:
    - Unity/Assets/Scripts/Game/VoicePermissions.cs
    - Unity/Assets/Tests/EditMode/VoicePermissionsTests.cs
    - Unity/Assets/Tests/PlayMode/VoiceUiTests.cs
  modified:
    - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
    - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
    - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
    - Unity/Assets/Tests/PlayMode/VoiceNetworkTests.cs
key-decisions:
  - Session voice epochs are independent of GameState.PermissionEpoch and advance only at public permission boundaries, admission, departure, or lobby option changes.
  - The night-silence choice defaults off for a new host lobby, survives return to that lobby, and is locked by authority while a game exists.
  - The lobby snapshot adds a strict trailing bool and the TLS protocol advances to version 12; the WW2 invitation format is unchanged.
requirements-addressed: [VOICE-01, VOICE-03, VOICE-04, VOICE-05, VOICE-06]
requirements-completed: []
duration: 21min
completed: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 05 Plan 03: Droits vocaux selon l’état de partie — Summary

**La voix synthétique TLS suit désormais les droits publics des vivants et des morts, tandis qu’un réglage hôte peut couper le canal vivant la nuit sans fermer celui des morts.**

## Référence et comportement préservé

`docs/REFERENCE-LOUPGAROU.md` et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6, 8, 10 ont été relus avant les deux tâches et la revue. Le plugin distingue avatars visibles, identités, écriture et lecture des chats, et supprime les indices sonores des sélections secrètes (§§1–3, 5, 8). La mort conserve le participant et le chat des morts (§6) ; le plugin ne contient pas de vocal (§10). `VoicePermissions` est donc l’adaptation Unity approuvée par `05-CONTEXT.md` D-01/D-03/D-05 : aucun rôle, état de sommeil, cible, potion ou mort en attente ne décide des droits vocaux. Les scripts de visée/clic, la Sorcière Vie/Mort → premier clic et les droits textuels n’ont pas changé. Vérification : matrice EditMode, vraies sessions TLS et régression `GameChatNetworkTests` 10/10.

## Livraison

- Un vivant connecté émet vers vivants et morts, même endormi pendant une nuit normale, mais n’entend que les vivants. Un mort connecté émet vers les morts et entend aussi les vivants lorsque leur canal est ouvert. Le salon et le résultat sont communs. La succession nocturne utilise `Continuation.ScenePeriod`, et le silence optionnel coupe le principal sans fermer les morts.
- `GameRules.PermissionChanging` révoque avant mutation publique. `BroadcastGameViews` publie ensuite les audiences autorisées depuis un stamp composé seulement de `GameId`, phase/période, option et sièges publics Alive/Connected. Une commande secrète sans transition publique ne renouvelle pas l’epoch. Les files et compteurs anti-rejeu sont purgés sous `voiceGate`; admission, `Pump`, writer TLS et lecture recontrôlent epoch et audience. `VoiceAccess` fiable arrive avant les vues de partie. L’epoch reste monotone pendant retour salon et nouvelle partie ; une connexion à un autre lobby ouvre un nouvel espace d’epoch.
- Le snapshot de salon transporte `SilenceVoiceAtNight` en octet strict 0/1, avec longueur exacte ; protocole TLS 12. L’hôte seul change l’option avant lancement. Elle est OFF dans un nouveau salon, visible aux invités, conservée au retour et figée par l’autorité dès `TryStartGame`.
- Le salon montre « Couper le vocal pendant la nuit », la valeur et l’aide exacte de `05-UI-SPEC.md`. Le bouton reprend `UiStyle`, mesure 48 px à 100 % et 72 px à 150 %, conserve le parcours clavier et donne un retour textuel immédiat. Le menu de partie affiche le choix verrouillé. Application d’`apple-design` : hiérarchie, libellés explicites, cible de clic et texte adaptable ; un test UI n’est pas une revue de rendu Player.

## Tests et commits

| Porte | Commit | Preuve |
|---|---|---|
| Tâche 1 RED | `7f39855` | `artifacts/tests/20260926T204316Z-903d3167/results.xml` : test compilé, assertion matrice échouée ; test réseau de première nuit ajouté |
| Tâche 1 GREEN | `a38c0ca` | `VoicePermissionsTests` 1/1 : `20260926T204513Z-e45f870d`; `VoiceNetworkTests` 8/8 : `20260926T204659Z-41d32dd1` |
| Tâche 2 RED | `d63a0ac` | `20260926T204859Z-dbd2a1ba/results.xml` : deux assertions métier échouées, sans erreur de compilation |
| Tâche 2 GREEN | `e956a4e` | `VoiceUiTests` 3/3 : `20260926T205245Z-a05e52da`; `VoicePermissionsTests` 2/2 : `20260926T205514Z-a54c39da`; `VoiceNetworkTests` 10/10 : `20260926T205734Z-e79ac48f` |

Les tests réseau emploient de vrais sockets TLS locaux et un bloc audio synthétique. Ils prouvent première nuit normale, première nuit silencieuse, aube, vote loup privé sans changement d’epoch, voix en attente chez le writer puis révoquée, mort de l’hôte par vote loup, seconde mort par vote village, échange mort→mort, absence de voix morte chez un vivant, résultat commun, retour salon et revanche avec choix nocturne conservé. Régressions ciblées : `LobbyTransportTests` 13/13 (`20260926T205818Z-6768d503`), `GameChatNetworkTests` 10/10 (`20260926T205831Z-0c4f60fa`), `GameNightNetworkTests` 2/2 (`20260926T205857Z-ae67efd3`). Les XML cités sont sous `artifacts/tests/`.

## Déviations et revue ciblée

- **[Règle 1 — client]** La première `GameView` effaçait le `VoiceAccess` fiable reçu juste avant. Le reset sur arrivée du nouvel ID a été retiré ; la génération vocale, déjà purgée par l’accès, demeure utilisable dès la première nuit. Preuve : voix réellement reçue sur TLS dans `VoiceNetworkTests`.
- **[Règle 2 — cohérence]** L’autorité publie une carte d’audiences sous `voiceGate`, sans lecture de collection en mutation par les threads réseau ou les prédicats writer. Les crédits et séquences de réception sont mis à jour sous la même garde. Preuve : tests de révocation avec writer retenu et régressions de transport.
- **[Règle 3 — protocole]** Le nouveau bool snapshot impose la version réseau 12 et une validation stricte ; les anciennes invitations de version 11 sont refusées comme incompatibles. Le format WW2 reste séparé de cette version. Preuve : snapshot malformé rejeté et `LobbyTransportTests` 13/13.

Revue du diff : aucun fichier de vote, Sorcière, chat, art ou source Blender indexé ; aucune suppression suivie. Les nouveaux `.meta` existent. Aucun stub de production ni nouvelle dépendance n’a été introduit.

## Limites et suite

Un bloc déjà écrit sur TCP ou préchargé par le matériel audio ne peut pas être retiré rétroactivement ; l’implémentation purge au plus tôt en admission, avant écriture, à réception et dans le callback de lecture. Les preuves restent synthétiques et locales. Il n’y a ni capture microphone, ni autorisation OS, ni conversation humaine, ni essai Windows/Internet. Le nouveau contrôle n’a pas encore de capture du Player ciblé ; inspection réelle à 100 %, 150 % et 960×540/150 % prévue en 05-08 avec le build ultérieur de 05-04. Aucun avis esthétique ou physique du créateur n’est présumé. Les exigences VOICE restent ouvertes jusqu’aux autres plans et recettes humaines.

## Self-Check: PASSED

Les six nouveaux fichiers source/test et `.meta`, ce SUMMARY et les commits de tâche existent ; `git diff --check` est propre. Les sources d’art présentes dans le checkout partagé sont restées hors index.

## Addendum — départ d’un membre au salon

La revue après le premier SUMMARY a découvert une régression directe de 05-03 : `Remove` révoquait tous les flux lors d’un départ au salon, puis ne publiait pas le nouvel accès des survivants. `49c45d1` rétablit `ResetVoice(true)` après le snapshot de départ, seulement hors partie ; en partie, la révocation précède toujours `GameRules.Disconnect` et `BroadcastGameViews` réautorise après la mutation publique. Le test TLS existant est étendu : après la sortie d’un troisième membre, les deux survivants reçoivent une génération neuve puis la première voix de cette génération. `VoiceNetworkTests` **10/10 vert** : `artifacts/tests/20260926T210242Z-728ce1bf/results.xml`. La fixture de revanche emploie aussi un tirage déterministe pour garantir que l’hôte n’est pas le loup déconnecté. Référence préservée : `docs/REFERENCE-LOUPGAROU.md` et chapitre04 §§1–6,8,10, notamment déconnexion (§6) et séparation des canaux (§§1,3,10).
