---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
plan: "02"
reviewed: 2026-09-26
depth: deep
base_commit: 8b32d4b
source_commit: 2cd97cd
closure_commit: db27d4e
files_reviewed: 10
files_reviewed_list:
  - Unity/Assets/Scripts/Game/GameState.cs
  - Unity/Assets/Scripts/Game/GameRules.cs
  - Unity/Assets/Scripts/Game/GameVoting.cs
  - Unity/Assets/Scripts/Game/GameProjection.cs
  - Unity/Assets/Scripts/Multiplayer/GameWire.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
  - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
  - Unity/Assets/Tests/EditMode/GameNightTests.cs
  - Unity/Assets/Tests/EditMode/GameProjectionTests.cs
  - Unity/Assets/Tests/PlayMode/GameNightNetworkTests.cs
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
status: clean
---

# Phase 03-02 : revue bornée du moteur nocturne et du transport

**Source du constat initial :** blobs de `2cd97cd`. **Fermeture ciblée :** `db27d4e`. Les deux constats initiaux sont fermés pour les scénarios décrits. Aucun Unity, test ou build indépendant lancé pendant cette revue. Cette revue ne porte pas sur jour, succession ou chat des plans suivants.

## Constats historiques et fermeture

### CR-01 — L'hôte endormi reçoit localement un regard nocturne

**Classification : BLOCKER**

**Fichier :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:302-319`.

**Scénario :** dans une partie de six, l'hôte a la carte Villageois et un invité loup vivant émet `TrySendGaze` pendant `GamePhase.Wolves`. `AcceptGaze` vérifie uniquement le droit de l'émetteur, puis invoque `GazeReceived(sample)` à la ligne 308 pour l'hôte avant de filtrer les destinataires réseau. La projection locale de l'hôte indique pourtant `CanSeeGaze == false`. Le présentateur de scène peut ignorer cet événement, mais un abonné local reçoit déjà l'identité et les angles du loup ; la frontière « hôte UI soumis à sa projection » est rompue.

**Correction :** n'émettre l'événement local que si `gameRules.State == null || gameRules.Project(LocalPlayerId)?.CanSeeGaze == true` et que l'émetteur figure dans `VisiblePlayerIds` de l'hôte en partie. Ajouter un test avec hôte Villageois endormi, loup invité, abonnement à `host.GazeReceived` et assertion zéro événement ; contrôler aussi qu'un hôte loup éveillé reçoit toujours le regard d'un pair autorisé.

**Verdict : FERMÉ à `db27d4e` pour l'hôte endormi.** `AcceptGaze` compare désormais l'epoch porté par l'intention à l'epoch autoritaire et n'invoque `GazeReceived` local que si la projection de l'hôte autorise `CanSeeGaze`. La régression réseau fixe l'hôte au rôle Villageois, souscrit à `host.GazeReceived`, fait envoyer un regard par un loup pendant `Wolves` et vérifie zéro événement. Le même test conserve le contrôle du writer retenu puis de la reprise sans déconnexion. L'assertion ne vérifie pas séparément le cas positif d'un hôte loup éveillé ; le correctif conditionnel conserve ce chemin dans le code.

### WR-01 — Déconnexion du dernier loup sans bulletin ne raccourcit pas le vote devenu complet

**Classification : WARNING**

**Fichiers :** `Unity/Assets/Scripts/Game/GameVoting.cs:38-47`, `Unity/Assets/Scripts/Game/GameRules.cs:175-182`.

**Scénario :** deux loups commencent avec une échéance à `t=143`. Le loup A vote à `t=114`, le loup B n'a pas voté puis se déconnecte à `t=115`. `RemovePlayer` retire B des votants, mais ne réévalue jamais `EligibleVoters.All(Ballots.ContainsKey)` ni ne raccourcit `Deadline`. A est pourtant désormais l'unique votant admissible et a déjà voté ; le tour attend jusqu'à `t=143` au lieu de `t=125`. Le test `RemovingParticipantClearsOutgoingAndIncomingBallots` vérifie les suppressions, pas la nouvelle échéance.

**Correction :** après retrait des bulletins entrants et sortants, recalculer la condition « tous les votants encore admissibles ont choisi » et appliquer `Math.Min(Deadline, now + 10)` avec l'horloge autoritaire ; synchroniser `State.Deadline` et diffuser la nouvelle échéance publique. Préserver le raccourcissement déjà acquis si un bulletin est ensuite annulé. Ajouter un test déterministe de déconnexion avec un loup restant déjà votant.

**Verdict : FERMÉ à `db27d4e`.** `GameVoting.ShortenIfAllVoted(now)` applique le minimum uniquement avant l'échéance et quand les votants restants ont tous un bulletin. `GameRules.Disconnect` l'appelle après `RemovePlayer` puis copie la nouvelle échéance dans `State.Deadline` ; la révision et l'epoch modifiés déclenchent la projection actualisée au prochain `BroadcastGameViews`. Le test `DepartingWolfMakesRemainingBallotCompleteWithoutExtendingDeadline` vérifie `143 → 125` à `t=115`, la même échéance dans la vue, puis l'absence d'allongement après annulation. `DepartingTargetRemovesBallotWithoutFalseAllVotedShortcut` contrôle que le retrait d'une cible ne provoque pas de raccourcissement erroné.

## Contrôles sans constat supplémentaire

Le code ferme les commandes à `now >= Deadline` avant le prochain `Tick`, garde le cache de commande et la séquence par acteur, filtre les égalités entre cibles loups, ne programme rien à zéro vote, résout les morts en attente une fois à l'aube, puis vérifie les camps avant le jour. La projection des dormeurs n'inclut ni bulletins, ni cible en attente, ni `WolfResult`. Les `GameView` déjà en attente du writer passent par la garde d'epoch et de dernière séquence dans `BroadcastGameViews` ; un changement public d'epoch produit une nouvelle projection. Le test réseau existant du writer retient explicitement un regard ; il ne constitue pas une preuve indépendante pour chaque type de vue privée, mais aucun défaut de leur garde n'est démontré par ce code.

Les tests de `2cd97cd` couvraient les cas principaux de vote et d'aube, une projection villageoise inchangée après vote secret et une reprise TLS après regard retenu. Les deux scénarios historiques ci-dessus n'y figuraient pas ; `db27d4e` ajoute leurs assertions ciblées. Une absence de test n'est pas, à elle seule, un constat de bug.

## Preuves de fermeture

Les XML frais fournis indiquent 2/2 tests réseau dans `artifacts/tests/20260926T071725Z-e0f4750b/results.xml`, dont `SixTlsPeersReceiveDawnAfterHostClockAdvances` avec l'assertion du regard local endormi, et 7/7 tests moteur dans `artifacts/tests/20260926T071807Z-a7cf282c/results.xml`, dont les deux cas de déconnexion cités. Ces XML ont été inspectés ; aucune exécution indépendante n'est revendiquée.

_Reviewer : Codex (gsd-code-reviewer). Rapport en lecture seule sur source figée._
