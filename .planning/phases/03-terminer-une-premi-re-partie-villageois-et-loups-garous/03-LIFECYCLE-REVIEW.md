---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
reviewed: 2026-09-26T08:08:55Z
depth: deep
source_commit: 21d89a9
initial_review_commit: be9f520
diff_base: 3dd4066
files_reviewed: 11
files_reviewed_list:
  - Unity/Assets/Scripts/Game/GameState.cs
  - Unity/Assets/Scripts/Game/GameRules.cs
  - Unity/Assets/Scripts/Game/GameProjection.cs
  - Unity/Assets/Scripts/Game/GameVoting.cs
  - Unity/Assets/Scripts/Multiplayer/GameWire.cs
  - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
  - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
  - Unity/Assets/Scripts/Multiplayer/GamePresenter.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
  - Unity/Assets/Tests/EditMode/GameEndTests.cs
  - Unity/Assets/Tests/PlayMode/GameEndNetworkTests.cs
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
status: clean
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 03-04 : revue du cycle de partie

**Portée :** revue initiale des blobs `be9f520` contre `3dd4066`, puis contrôles différentiels figés de `c29da48` pour l'UI, `a7cb85f` pour les corrections moteur et `21d89a9` pour la perte d'hôte après résultat. Tous les constats ci-dessous sont conservés comme historique et fermés ; le frontmatter compte zéro constat ouvert. Revue statique, sans exécution de test indépendante ni capture/Player.

## Narrative Findings (AI reviewer)

### CR-01 — BLOCKER : victoire figée avant le départage provoqué par le départ du Capitaine

**Fichier :** `Unity/Assets/Scripts/Game/GameRules.cs:320-324`

**Problème :** `Disconnect` appelle `CheckTerminal()` immédiatement après la mort du Capitaine, puis ne résout `CaptainTieBreak` que si la partie n'est pas déjà terminale. Si le Capitaine est le dernier Villageois et que le dernier Loup est le seul candidat ex æquo encore vivant, son départ fige `Outcome.Wolves` et retourne sans éliminer le Loup. Le résultat attendu après résolution du départage est `Draw`. L'assertion existante `CaptainDepartureDuringTieResolvesRemainingWolfBeforeSuccession` garde encore d'autres Villageois vivants et ne couvre donc pas cet ordre décisif.

**Correction :** Dans le cas `tieCaptain`, révoquer l'arbitre, filtrer les candidats vivants, résoudre une seule fois la victime du départage, puis appeler `CheckTerminal` sur l'ensemble des décès avant toute succession. Ajouter le cas dernier Villageois/dernier Loup.

**Statut à `a7cb85f` : FERMÉ.** `Disconnect` résout désormais le départage avant `CheckTerminal`; `LastCaptainAndLastWolfDieInSameTieResolutionSoOutcomeIsDraw` couvre le cas. Le XML RED `20260926T081215Z-3b6c1526` échoue sur ce test ; le XML GREEN `20260926T081231Z-07830008` passe 9/9.

### CR-02 — BLOCKER : l'échéance du scrutin interrompu peut être raccourcie au départ du Capitaine

**Fichier :** `Unity/Assets/Scripts/Game/GameRules.cs:313-329`

**Problème :** `EffectiveDeath` retire le Capitaine des électeurs, puis `ShortenIfAllVoted(clock.NowSeconds)` peut réduire `State.Deadline` avant que `PendingContinuation.OriginalDeadline` soit renseigné. Scénario : vote village ouvert jusqu'à `508`, cinq autres joueurs ont voté et le Capitaine n'a pas voté ; il quitte à `400`. Le retrait rend tous les électeurs restants votants et avance l'échéance à `420`. La succession se termine à `430` et résout aussitôt le scrutin, alors que le contrat D-04 conserve son échéance absolue `508` pendant la succession.

**Correction :** Capturer l'échéance avant le retrait du Capitaine et ne pas appliquer le raccourcissement automatique au scrutin interrompu par sa disparition ; reprendre les bulletins filtrés avec cette échéance. Tester le cas où tous les autres ont déjà voté.

**Statut à `a7cb85f` : FERMÉ.** `Disconnect` capture `interruptedDeadline` avant le retrait et exclut `lostCaptain` du raccourcissement. `CaptainDepartureDoesNotShortenInterruptedPublicBallot` échoue dans le même XML RED, puis passe dans le XML GREEN 9/9.

### WR-01 — WARNING : les regards restent autorisés après le résultat

**Fichiers :** `Unity/Assets/Scripts/Game/GameProjection.cs:35-41`, `Unity/Assets/Scripts/Game/GameProjection.cs:61-62`, `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:347-367`

**Problème :** `Result` entre dans le calcul `day`, ce qui laisse `CanSendGaze` aux survivants et `CanSeeGaze` à tous. `AcceptGaze` continue donc d'accepter et d'émettre des regards dans l'état terminal, y compris l'événement local de l'hôte, tandis que `VisiblePlayerIds` est vide. Les invités rejettent ensuite les trames, mais le moteur garde une permission et une activité contradictoires après la fin.

**Correction :** Séparer le contexte visuel de résultat des droits de regard : `CanSendGaze` et `CanSeeGaze` doivent être faux en `Result`, et vérifier qu'une ancienne intention n'est plus relayée après la transition terminale.

**Statut à `c29da48` et `a7cb85f` : FERMÉ.** La projection met les deux droits à faux en `Result`, tout en laissant visibles les survivants dans la scène finale. Une assertion EditMode vérifie ces droits ; les anciens envois sont filtrés par l'epoch et le cycle de vie existants.

## Revue différentielle UI — `c29da48`, toujours présente dans `a7cb85f`

### CR-03 — BLOCKER : la perte de l'hôte efface un résultat déjà attribué

**Fichiers :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:673-678`, `Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs:167-170`

**Problème :** `Fail(HostClosed)` traite toute `LocalGameView` comme une partie interrompue, y compris lorsque `Phase == Result`. Scénario : un invité a reçu la vue finale et consulte les gagnants ; l'hôte ferme sa session avant le retour collectif. `Fail` pose `WasGameInterrupted`, appelle `ResetGameView` et détruit le résultat établi ; le menu affiche ensuite « Aucun résultat n'a été attribué ». Le résultat n'est plus consultable bien qu'il ait été autoritairement reçu. Le test réseau d'interruption ne couvre que la perte pendant une partie non terminée.

**Correction :** Ne poser `WasGameInterrupted` que pour une vue non terminale. Lors d'une fermeture après `Result`, conserver la vue finale localement en lecture seule jusqu'au retour à l'accueil, et proposer une sortie locale claire puisque le retour collectif n'est plus possible. Ajouter le cas hôte fermé après réception du résultat.

**Statut à `21d89a9` : FERMÉ.** `Fail` ne réinitialise la vue et ne pose `WasGameInterrupted` que lorsque la phase n'est pas `Result`. Une vue finale reçue demeure consultable et le menu conserve le bouton invité « Quitter la partie », qui ferme la session locale. `TryGameCommand` et `TrySendGaze` exigent `State == Joined` et rejettent donc toute action sur la connexion en échec. Le XML RED `20260926T081455Z-3c999109` échoue sur `ReceivedResultSurvivesLaterHostClosure` ; le XML GREEN `20260926T081518Z-c53415d4` passe 4/4 tests EndNetwork.

**Limite de la revue UI :** la navigation, le focus et les libellés ont été lus statiquement avec `03-UI-SPEC.md` et `apple-design`. Aucune conclusion esthétique ou de taille réelle ne découle de cette lecture sans capture Player.

## Contrôles sans constat supplémentaire

La vérification des types de trame TLS est stricte de `Hello` à `LobbyReset` (type 13) au protocole 5. Le retour au salon invalide les anciennes vues par `retiredGameIds`, change le cycle de vie utilisé par les écritures en attente et reconstruit le roster des seuls membres connectés. Les XML existants indiquent : RED 7/9 (`20260926T081215Z-3b6c1526`), puis GameEnd 9/9 (`20260926T081231Z-07830008`), EndNetwork 3/3 (`20260926T081303Z-f54199de`) et DayVote 9/9 (`20260926T081319Z-be2b4233`). Le cas de résultat conservé a son propre RED 0/1 (`20260926T081455Z-3c999109`) et GREEN EndNetwork 4/4 (`20260926T081518Z-c53415d4`). Ces exécutions ont été fournies par l'exécuteur ; elles n'établissent ni recette humaine ni validation visuelle.

_Reviewer : Codex (revue de cycle 03-04)_
