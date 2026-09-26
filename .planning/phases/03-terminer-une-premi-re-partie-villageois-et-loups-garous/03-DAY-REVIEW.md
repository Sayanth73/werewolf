---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
plan: "03"
reviewed: 2026-09-26
depth: deep
base_commit: 60c312f
source_commit: fc18943
final_source_commit: 3dd4066
executor_fixes: [1e9ee32, 6b589b2]
files_reviewed: 11
files_reviewed_list:
  - Unity/Assets/Scripts/Game/GameState.cs
  - Unity/Assets/Scripts/Game/GameRules.cs
  - Unity/Assets/Scripts/Game/GameVoting.cs
  - Unity/Assets/Scripts/Game/GameProjection.cs
  - Unity/Assets/Scripts/Multiplayer/GameWire.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
  - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
  - Unity/Assets/Tests/EditMode/GameDayVoteTests.cs
  - Unity/Assets/Tests/EditMode/GameNightTests.cs
  - Unity/Assets/Tests/PlayMode/GameDayNetworkTests.cs
  - Unity/Assets/Tests/PlayMode/GameNightNetworkTests.cs
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
status: clean
---

# Phase 03-03 : revue bornée de l'autorité et des projections du jour

**Verdict initial : aucun défaut démontrable dans les blobs de `fc18943` examinés.** Les tests de l'exécuteur ont ensuite trouvé deux écarts que cette revue initiale n'avait pas repérés ; ils sont corrigés à `1e9ee32` et `6b589b2`. Vérification différentielle jusqu'à la source finale `3dd4066`, sans Unity, build ou test indépendant. La succession, le rematch, le chat et l'audit large de l'UI sont hors de ce rapport.

## Narrative Findings (AI reviewer)

Aucun constat ouvert à `3dd4066` dans ce périmètre.

## Corrections découvertes par les tests de l'exécuteur

**Isolement des tours élection et vote village — fermé à `1e9ee32`.** À `fc18943`, `StartPublicVote` gardait le même `TurnId` entre l'élection et le vote village. Une commande `ChooseTarget` créée pour l'élection, reçue après son expiration avec une nouvelle séquence, pouvait alors être admise comme bulletin village. Le correctif incrémente `TurnId` à chaque ouverture de scrutin public et à l'entrée dans le départage ; la régression `ElectionIsPublicAndItsDeadlineOnlyShrinks` réémet une commande avec l'ancien tour et vérifie son rejet. Ce défaut a été découvert par l'exécuteur, pas par la revue initiale.

**Échéance de départage conservée après un départ — fermé à `6b589b2`.** À `fc18943`, `Disconnect` copiait `State.Voting.Deadline` même pendant `CaptainTieBreak`, où `Voting` conservait encore l'échéance du vote village expiré. Le départ d'un candidat ramenait donc l'échéance de 30 s à une date passée et le prochain `Tick` tranchait immédiatement. Le correctif ne resynchronise l'échéance depuis `Voting` que hors départage. À `6b589b2`, `RemovingTieTargetRevokesItWithoutADeadVictim` vérifiait la cible restante et la résolution à `t=538`, sans vérifier explicitement l'échéance juste après le départ ni un `Tick` anticipé. Le complément `cf037a8` ferme cette limite de preuve : échéance 538 conservée, phase de départage et cible encore vivante après `Tick` à 537, puis résolution à 538. Root a lu ces assertions et vérifié le XML ciblé `artifacts/tests/20260926T074325Z-72649178/results.xml` (9/9), sans relancer Unity. `CaptainDisconnectDuringTieRevokesChoiceAndResolvesOnce` couvre séparément le départ du Capitaine. Ce défaut a aussi été découvert par l'exécuteur.

## Contrôles effectués

- L'élection ouvre seulement sans Capitaine et avec plus de deux vivants ; zéro bulletin tire parmi les vivants, premier unique est élu, égalité tire parmi les premiers. Le vote village élimine le premier unique, mais zéro vote ou égalité sans Capitaine n'élimine personne. Les bulletins restent unitaires, y compris celui du Capitaine (`GameRules.cs:152-175`, `GameVoting.cs:54-72`).
- Les scrutins publics ont 180 s et une fenêtre finale de 20 s ; le minimum empêche de rallonger après annulation ou retrait. Le départ retire voix sortante et entrantes, revalide les cibles et garde le départage à 30 s. Une commande à `now >= Deadline` est refusée avant `Tick` ; la fermeture de phase retire le vote avant d'ouvrir la suivante (`GameRules.cs:73-114`, `:244-259`, `GameVoting.cs:26-52`).
- Le départage n'accepte que le Capitaine et une cible vivante parmi les ex æquo ; l'expiration choisit dans l'ensemble restant, avec résultat nul si cet ensemble est vide. La mort est appliquée une fois, puis les camps sont contrôlés avant la nuit suivante (`GameRules.cs:101-110`, `:164-205`).
- Les morts observent les bulletins publics mais n'ont ni `CanVote` ni cibles d'action. `GameWire` accepte les bulletins publics de ces vues sans exiger qu'ils figurent dans la liste personnelle de cibles ; les scrutins loups restent privés (`GameProjection.cs:27-57`, `GameWire.cs:99-105`, `:165-188`).
- La clôture Wolves entre en `NightEndTransition` pendant 3 s ; le vote et les regards y sont fermés, la cible retenue reste réservée aux loups vivants. Le décès et le rôle ne deviennent publics qu'à l'aube, puis la visibilité diurne revient dès `PreDay` pour 2 s (`GameRules.cs:134-156`, `GameProjection.cs:21-35`).

Les tests présents au commit vérifient notamment 180→20, l'annulation sans rallonge, zéro voix, premier village, départage et commande à échéance exacte, ainsi qu'un observateur mort sur le wire. Ils ne constituent pas une exécution indépendante par ce reviewer ; les cas complémentaires du plan restent à démontrer par les preuves de l'exécuteur. L'absence éventuelle d'un test ne vaut pas constat de bug.

_Reviewer : Codex (gsd-code-reviewer). Source figée, lecture seule._
