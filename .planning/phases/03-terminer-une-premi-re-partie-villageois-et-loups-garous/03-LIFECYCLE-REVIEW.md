---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
reviewed: 2026-09-26T08:08:55Z
depth: deep
source_commit: be9f520
diff_base: 3dd4066
files_reviewed: 9
files_reviewed_list:
  - Unity/Assets/Scripts/Game/GameState.cs
  - Unity/Assets/Scripts/Game/GameRules.cs
  - Unity/Assets/Scripts/Game/GameProjection.cs
  - Unity/Assets/Scripts/Game/GameVoting.cs
  - Unity/Assets/Scripts/Multiplayer/GameWire.cs
  - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
  - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
  - Unity/Assets/Tests/EditMode/GameEndTests.cs
  - Unity/Assets/Tests/PlayMode/GameEndNetworkTests.cs
findings:
  critical: 2
  warning: 1
  info: 0
  total: 3
status: issues_found
---

# Phase 03-04 : revue du cycle de partie

**Portée :** blobs du commit `be9f520`, comparés à `3dd4066`. Revue statique du moteur, des projections, de la session TLS, du codec et des assertions existantes. Aucune exécution de test indépendante ; les résultats annoncés par l'exécuteur ne sont pas repris comme preuve de cette revue.

## Narrative Findings (AI reviewer)

### CR-01 — BLOCKER : victoire figée avant le départage provoqué par le départ du Capitaine

**Fichier :** `Unity/Assets/Scripts/Game/GameRules.cs:320-324`

**Problème :** `Disconnect` appelle `CheckTerminal()` immédiatement après la mort du Capitaine, puis ne résout `CaptainTieBreak` que si la partie n'est pas déjà terminale. Si le Capitaine est le dernier Villageois et que le dernier Loup est le seul candidat ex æquo encore vivant, son départ fige `Outcome.Wolves` et retourne sans éliminer le Loup. Le résultat attendu après résolution du départage est `Draw`. L'assertion existante `CaptainDepartureDuringTieResolvesRemainingWolfBeforeSuccession` garde encore d'autres Villageois vivants et ne couvre donc pas cet ordre décisif.

**Correction :** Dans le cas `tieCaptain`, révoquer l'arbitre, filtrer les candidats vivants, résoudre une seule fois la victime du départage, puis appeler `CheckTerminal` sur l'ensemble des décès avant toute succession. Ajouter le cas dernier Villageois/dernier Loup.

### CR-02 — BLOCKER : l'échéance du scrutin interrompu peut être raccourcie au départ du Capitaine

**Fichier :** `Unity/Assets/Scripts/Game/GameRules.cs:313-329`

**Problème :** `EffectiveDeath` retire le Capitaine des électeurs, puis `ShortenIfAllVoted(clock.NowSeconds)` peut réduire `State.Deadline` avant que `PendingContinuation.OriginalDeadline` soit renseigné. Scénario : vote village ouvert jusqu'à `508`, cinq autres joueurs ont voté et le Capitaine n'a pas voté ; il quitte à `400`. Le retrait rend tous les électeurs restants votants et avance l'échéance à `420`. La succession se termine à `430` et résout aussitôt le scrutin, alors que le contrat D-04 conserve son échéance absolue `508` pendant la succession.

**Correction :** Capturer l'échéance avant le retrait du Capitaine et ne pas appliquer le raccourcissement automatique au scrutin interrompu par sa disparition ; reprendre les bulletins filtrés avec cette échéance. Tester le cas où tous les autres ont déjà voté.

### WR-01 — WARNING : les regards restent autorisés après le résultat

**Fichiers :** `Unity/Assets/Scripts/Game/GameProjection.cs:35-41`, `Unity/Assets/Scripts/Game/GameProjection.cs:61-62`, `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:347-367`

**Problème :** `Result` entre dans le calcul `day`, ce qui laisse `CanSendGaze` aux survivants et `CanSeeGaze` à tous. `AcceptGaze` continue donc d'accepter et d'émettre des regards dans l'état terminal, y compris l'événement local de l'hôte, tandis que `VisiblePlayerIds` est vide. Les invités rejettent ensuite les trames, mais le moteur garde une permission et une activité contradictoires après la fin.

**Correction :** Séparer le contexte visuel de résultat des droits de regard : `CanSendGaze` et `CanSeeGaze` doivent être faux en `Result`, et vérifier qu'une ancienne intention n'est plus relayée après la transition terminale.

## Contrôles sans constat supplémentaire

La vérification des types de trame TLS est stricte de `Hello` à `LobbyReset` (type 13) au protocole 5. Le retour au salon invalide les anciennes vues par `retiredGameIds`, change le cycle de vie utilisé par les écritures en attente et reconstruit le roster des seuls membres connectés. Les tests présents couvrent plusieurs fins et une revanche sur sockets, mais leurs assertions ne couvrent pas les deux scénarios critiques ci-dessus.

_Reviewer : Codex (revue de cycle 03-04)_
