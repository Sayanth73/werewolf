---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
plan: "03"
reviewed: 2026-09-26
depth: deep
base_commit: 60c312f
source_commit: fc18943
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

**Verdict : aucun défaut démontrable dans les blobs de `fc18943` examinés.** Revue statique du diff depuis `60c312f`, sans Unity, build ou test indépendant. L'UI non commitée, la succession, le rematch et le chat sont hors de ce rapport.

## Narrative Findings (AI reviewer)

Aucun constat ouvert.

## Contrôles effectués

- L'élection ouvre seulement sans Capitaine et avec plus de deux vivants ; zéro bulletin tire parmi les vivants, premier unique est élu, égalité tire parmi les premiers. Le vote village élimine le premier unique, mais zéro vote ou égalité sans Capitaine n'élimine personne. Les bulletins restent unitaires, y compris celui du Capitaine (`GameRules.cs:152-175`, `GameVoting.cs:54-72`).
- Les scrutins publics ont 180 s et une fenêtre finale de 20 s ; le minimum empêche de rallonger après annulation ou retrait. Le départ retire voix sortante et entrantes, revalide les cibles et garde le départage à 30 s. Une commande à `now >= Deadline` est refusée avant `Tick` ; la fermeture de phase retire le vote avant d'ouvrir la suivante (`GameRules.cs:73-114`, `:244-259`, `GameVoting.cs:26-52`).
- Le départage n'accepte que le Capitaine et une cible vivante parmi les ex æquo ; l'expiration choisit dans l'ensemble restant, avec résultat nul si cet ensemble est vide. La mort est appliquée une fois, puis les camps sont contrôlés avant la nuit suivante (`GameRules.cs:101-110`, `:164-205`).
- Les morts observent les bulletins publics mais n'ont ni `CanVote` ni cibles d'action. `GameWire` accepte les bulletins publics de ces vues sans exiger qu'ils figurent dans la liste personnelle de cibles ; les scrutins loups restent privés (`GameProjection.cs:27-57`, `GameWire.cs:99-105`, `:165-188`).
- La clôture Wolves entre en `NightEndTransition` pendant 3 s ; le vote et les regards y sont fermés, la cible retenue reste réservée aux loups vivants. Le décès et le rôle ne deviennent publics qu'à l'aube, puis la visibilité diurne revient dès `PreDay` pour 2 s (`GameRules.cs:134-156`, `GameProjection.cs:21-35`).

Les tests présents au commit vérifient notamment 180→20, l'annulation sans rallonge, zéro voix, premier village, départage et commande à échéance exacte, ainsi qu'un observateur mort sur le wire. Ils ne constituent pas une exécution indépendante par ce reviewer ; les cas complémentaires du plan restent à démontrer par les preuves de l'exécuteur. L'absence éventuelle d'un test ne vaut pas constat de bug.

_Reviewer : Codex (gsd-code-reviewer). Source figée, lecture seule._
