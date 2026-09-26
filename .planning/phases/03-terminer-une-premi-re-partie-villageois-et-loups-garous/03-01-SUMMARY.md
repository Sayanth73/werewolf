---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
plan: "01"
subsystem: game-start
tags: [unity, tls, game-rules, projection, privacy, ui]
requires:
  - phase: 02-03
    provides: Salon TLS, identités de connexion, cercle et regard réseau
provides:
  - Lancement hôte de 6 à 12 connectés avec preset de 2 ou 3 loups
  - Distribution indépendante des rôles et places, GameId commun et places figées
  - Carte personnelle et connaissances de meute projetées avant sérialisation
  - Révocation des regards nocturnes jusque dans le writer TLS
affects: [03-02, 03-03, 03-04, 03-05, 03-06, phase-04]
tech-stack:
  added: []
  patterns: [moteur C# pur, horloge monotone et CSPRNG injectables, DTO par destinataire, séquence de vue propre, epoch public de permissions]
key-files:
  created: [Unity/Assets/Scripts/Game/GameState.cs, Unity/Assets/Scripts/Game/GameClock.cs, Unity/Assets/Scripts/Game/GameRules.cs, Unity/Assets/Scripts/Game/GameProjection.cs, Unity/Assets/Scripts/Multiplayer/GameWire.cs, Unity/Assets/Scripts/Multiplayer/GamePresenter.cs, Unity/Assets/Tests/EditMode/GameStartTests.cs, Unity/Assets/Tests/PlayMode/GameStartNetworkTests.cs]
  modified: [Unity/Assets/Scripts/Multiplayer/LobbySession.cs, Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs, Unity/Assets/Scripts/Multiplayer/TlsTransport.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, Unity/Assets/Scripts/Multiplayer/LobbyScenePresenter.cs, Unity/Assets/Scripts/Multiplayer/MultiplayerBootstrap.cs]
key-decisions:
  - "Le moteur garde GameState.Revision interne ; une projection inchangée hors ServerNow ne consomme aucune séquence de vue et n'est pas émise au tiers."
  - "L'epoch de regards suit les transitions publiques de permissions et est vérifié sous le verrou du writer TLS avant séquence et écriture."
  - "Le menu de partie reste l'unique gestionnaire clavier ; la barre de phase est passive et met à jour son texte sans reconstruire le panneau."
requirements-completed: [LOBBY-06, GAME-01]
requirements-partial: [ROLE-01, SECRET-01, SECRET-03]
duration: 25min
completed: 2026-09-26
---

# Phase 03 Plan 01 : lancement et carte privée

**L'hôte lance une partie commune sur six ou douze connexions TLS, avec places mélangées figées et carte privée dont les octets ne contiennent que le rôle du destinataire et, pour un loup, ses partenaires.**

## Réalisation

- `GameRules` valide l'hôte, la session, le nombre de connectés et le roster, puis effectue deux mélanges Fisher–Yates indépendants. Il distribue 2 loups à 6–8 et 3 à 9–12, crée un seul `GameId` et initialise la première nuit de 10 secondes sur horloge monotone. La source aléatoire de production utilise `RandomNumberGenerator` et le rejet des tirages biaisés ; les tests injectent temps et tirages déterministes.
- `GameProjection` produit des vues immuables par destinataire. `GameWire` n'accepte que des commandes, accusés et vues dédiés, avec UTF-8 strict, bornes, enums et fin exacte. Le serveur déduit l'acteur de son pair TLS. Un cache de 256 commandes et une séquence haute par acteur empêchent la redistribution après double lancement, collision d'ID ou rejeu évincé. `CommandResult.Revision` reflète uniquement la séquence de vue de l'acteur.
- `LobbySession` ferme l'admission au lancement sur son `Pump` autoritaire et garde le roster de jeu figé après départ. Il n'émet aucune nouvelle vue vers un tiers quand une révision privée ne change pas sa projection sémantique. Le protocole de trame passe à la version 2, avec invitation incompatible toujours diagnostiquée par `VersionMismatch` ; les types regard 8 et 9 restent conservés.
- `LobbyMenu` affiche l'effectif et le preset, lie le vrai bouton « Lancer la partie », puis ouvre la carte personnelle à réception de `LocalGameView`. `GamePresenter` affiche phase, temps restant et sommeil dans une couche passive ; Échap, focus, échelle de texte 100/125/150 %, contraste et EventSystem unique restent gérés par le menu existant. `LobbyScenePresenter` ordonne les sièges par `SeatIndex` du jeu et masque tous les avatars distants au sommeil.
- Les regards en attente sont associés à leur epoch ; `TlsPeer.SendIfAsync` revalide ce droit une fois son writer acquis, avant de prendre une séquence de trame. Un regard périmé est abandonné sans trou et sans fermer le pair. Le client refuse aussi les regards arrivés après sa vue de sommeil.

## Commits par tâche

| Tâche | Commit | Preuve |
|---|---|---|
| 1 — contrats et RED réseau | `59dfcd7` | XML RED `artifacts/tests/20260926T062314Z-de40152d/results.xml` : 1 test exécuté, assertion « Host should launch through public API », aucune erreur C# |
| 2 — moteur, projection et transport GREEN | `af98257` | EditMode 14/14 `artifacts/tests/20260926T063126Z-38ce286a/results.xml` ; PlayMode 2/2 `artifacts/tests/20260926T063135Z-4eed5f0e/results.xml` |
| 3 — menu, carte, places, writer et tests | `ea06087` | EditMode 15/15 `artifacts/tests/20260926T064012Z-9b3e6aa5/results.xml` ; PlayMode 4/4 `artifacts/tests/20260926T064304Z-bb560341/results.xml` ; LobbyMenu 10/10 `artifacts/tests/20260926T063819Z-da885e6a/results.xml` |
| Correction de libellé public de phase | `9f22f3e` | LobbyMenu 10/10 `artifacts/tests/20260926T064449Z-ba2a5ec5/results.xml` |

Les 4 tests réseau comprennent les vrais rosters 6 et 12, le refus d'une commande de lancement envoyée par un invité, l'idempotence, le refus d'admission tardive, l'absence d'émission après révision privée, un writer TLS volontairement retenu pendant le passage à la nuit et le bouton UGUI normal jusqu'à la carte et au siège local. La régression du regard avant partie reste verte 5/5 (`artifacts/tests/20260926T063639Z-4b748a81/results.xml`) et le protocole existant 5/5 (`artifacts/tests/20260926T063651Z-58ced434/results.xml`). Les tests EditMode couvrent les sept effectifs 6–12, 5/13 refusés, roster invalide, rôle indisponible, cache et rejeu, octets projetés et wire malformé.

## Interfaces pour 03-02

- Namespace `Werewolf.Game` : `GameRules(Guid sessionId, Guid hostId, IGameClock, IGameRandom)`, `TryStart(actor, roster, command)`, `Apply(actorFromConnection, command)`, `Tick()`, `Disconnect(id)`, `Project(recipient)` et `State` côté autorité uniquement. `GameState.Revision` et `PermissionEpoch` sont internes ; le premier tour est `GamePhase.FirstNight`, `TurnId=1`, `NightNumber=1`, échéance `NowSeconds+10`.
- `GameCommand` fournit `SessionId`, `GameId`, `TurnId`, `CommandId`, `Sequence`, `Kind`, `TargetId?`, sans `ActorId`. `GameView` fournit `Revision` par destinataire, `PermissionEpoch`, phase/échéance, carte propre, sièges publics, partenaires autorisés et `CanSeeGaze`/`CanSendGaze`. L'UI lit seulement `LobbySession.LocalGameView` et `GameViewChanged`.
- `LobbySession.TryStartGame(Guid)`, `TryGameCommand(GameCommand)` et `LastGameResult` sont les entrées réseau ; le pair TLS dérive l'acteur. `GameWire.Write/ReadCommand`, `Write/ReadView` et `Write/ReadResult` sont les seuls codecs de partie. Le prochain plan doit ajouter ses commandes et phases dans ce moteur, appeler `BroadcastGameViews` quand une projection autorisée change et faire avancer `Tick` sur `Pump`.

## Écarts et incidents

**[Règle 1 — libellé de phase]** Le menu aurait gardé « Première nuit » comme titre lors des phases suivantes. `9f22f3e` lit désormais la phase publique courante ; LobbyMenu 10/10 après correction.

Une exécution PlayMode a produit un XML 4/4 vert puis l'éditeur batch est resté bloqué à sa fermeture ; seule cette instance de test a été arrêtée. La relance identique `20260926T064304Z-bb560341` s'est terminée normalement avec 4/4 et code 0. Le fichier de crash généré par l'éditeur a été supprimé sans toucher aux assets ou applications de l'utilisateur.

## Limites et suite

`Tick()` et les commandes non `Start` n'appliquent pas encore de transition : la première nuit ne progresse pas avant 03-02, conformément à la découpe. Les états de sommeil, attaques, votes, chats et résultat restent aux plans suivants ; ROLE-01 et SECRET-01/03 ne sont donc que partiellement couverts. Les preuves sont locales en Unity PlayMode, pas des essais de six/douze humains ni une validation Windows, LAN/Internet, microphone ou artistique. La phase 2 reste `human_needed` avec ses quatre recettes ouvertes ; la phase 3 reste en cours après ce seul plan.

## Known Stubs

- `Unity/Assets/Scripts/Game/GameRules.cs` : `Tick()` et le rejet des commandes après `Start` sont des points d'extension intentionnels pour 03-02. Ils ne bloquent pas le lancement, la carte ni la révocation initiale du regard.

## Self-Check: PASSED

Les huit fichiers créés, leurs `.meta`, les quatre commits ci-dessus et les XML cités existent. Aucun `GameState` n'est sérialisé ou transmis à l'UI ; aucune nouvelle dépendance, endpoint ou surface hors du registre de menace du plan n'a été introduite. `git diff --check` est vert et Unity batch est libéré.
