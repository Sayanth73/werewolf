---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
plan: "03"
subsystem: game
tags: [unity, tcp-tls, captain, voting, ugui, tdd]
requires:
  - phase: 03-02
    provides: nuit autoritaire, scrutin privé, projections par destinataire
provides:
  - élection publique du Capitaine, vote village et départage avec échéances autoritaires
  - bulletins publics observables par vivants et morts sans accès au scrutin privé des loups
  - panneau UGUI contextuel et protocole réseau v4
affects: [03-04, 03-05, 03-06, phase-04]
tech-stack:
  added: []
  patterns: [tour distinct par scrutin, projection publique par destinataire, échéance monotone]
key-files:
  created: [Unity/Assets/Tests/EditMode/GameDayVoteTests.cs, Unity/Assets/Tests/PlayMode/GameDayNetworkTests.cs]
  modified: [Unity/Assets/Scripts/Game/GameRules.cs, Unity/Assets/Scripts/Game/GameVoting.cs, Unity/Assets/Scripts/Game/GameProjection.cs, Unity/Assets/Scripts/Game/GameState.cs, Unity/Assets/Scripts/Multiplayer/GameWire.cs, Unity/Assets/Scripts/Multiplayer/LobbySession.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, Unity/Assets/Scripts/Multiplayer/GamePresenter.cs, Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs]
key-decisions:
  - "Chaque scrutin public augmente TurnId pour refuser une intention d'élection arrivée pendant le vote village."
  - "Le format d'invitation WW2 reste stable ; le protocole passe de 3 à 4 pour le champ CaptainId et les bulletins publics."
  - "La transition finale nocturne dure 3 secondes avant l'aube, conformément à la séquence du plugin épinglé."
patterns-established:
  - "L'autorité résout chaque échéance depuis l'heure prévue ; aucune abstention n'arrête le cycle."
  - "LobbyMenu reste seul propriétaire du clavier et du focus ; GamePresenter reste la barre publique passive."
requirements-addressed: [GAME-02, GAME-03, VOTE-01, VOTE-02, VOTE-04, SECRET-03]
requirements-completed: [VOTE-01, VOTE-02, VOTE-04]
duration: 15min
completed: 2026-09-26
---

# Phase 3 Plan 03: Élection et votes diurnes Summary

**Élection du Capitaine, vote public à la pluralité et départage jouables dans le menu Unity sur une autorité TLS, avec délais qui expirent sans bloquer les nuits suivantes.**

## Performance

- **Durée :** environ 15 minutes, de 07:27 à 07:42 UTC le 26 septembre 2026.
- **Tâches :** 3/3.
- **Fichiers source et test touchés :** 15, dont deux nouveaux tests et leurs `.meta`.

## Réalisations et contrat

- Préjour 2 s → élection si aucun Capitaine et plus de deux vivants → village. Élection et village durent 180 s maximum ; tous votants plafonnent le restant à 20 s sans rallonge ultérieure. Le départage des premiers ex æquo donne 30 s au seul Capitaine vivant. Son bulletin ordinaire vaut un.
- Élection : premier unique, tirage entre premiers ou tirage parmi les vivants sans vote. Village : premier unique éliminé, abstention et égalité sans Capitaine sans victime, départage choisi ou tiré parmi les candidats encore vivants. Le décès passe par la vérification de camp ; une absence de victime conduit à la nuit suivante.
- Les bulletins diurnes et le Capitaine sont sérialisés dans une projection propre à chaque destinataire ; les morts observent sans cible active. Les bulletins privés loups restent réservés aux loups admis. `GameView.Revision` reste propre au destinataire et la garde d'epoch des regards reste en place.
- `LobbyMenu` affiche les bulletins reçus, les pseudonymes complets avec suffixe stable en cas d'homonymie, l'état confirmé et les seuls boutons permis. L'attente d'un accusé n'ajoute aucun vote optimiste. Le focus, le défilement et le réglage 150 % suivent les composants existants du menu ; `GamePresenter` affiche la phase et le temps.
- La clôture du tour des loups révoque ses actions, puis attend 3 s avant l'aube effective. Le résultat de meute reste visible seulement aux loups autorisés ; la visibilité diurne reprend à `PreDay`.

## Commits des tâches

| Tâche | Commit | Contenu |
|---|---|---|
| 1 — RED | `4fb7b27` | Tests de règle et TLS, nouveaux `.meta` |
| 2 — GREEN | `fc18943` | Autorité, projection, sérialisation, protocole 4 et régressions nocturnes |
| 2 — correction | `1e9ee32` | Tours distincts élection/village pour rejeter une ancienne intention |
| 2 — correction | `6b589b2` | Départage conserve sa propre échéance après retrait d'un joueur |
| 3 — UGUI | `3dd4066` | Panneau de vote, statut et parcours réel menu/TLS |
| Revue du départage | `cf037a8` | Assertion que l'échéance et la victime restent inchangées avant 30 s après départ d'une cible |

## Preuves de tests

Le RED était comportemental : `artifacts/tests/20260926T072745Z-ba213685/results.xml` exécute 1 test PlayMode et échoue sur l'assertion d'entrée en élection à la ligne 49 ; `artifacts/tests/20260926T072812Z-54715fd1/results.xml` exécute 4 tests EditMode, dont 3 échouent sur les scrutins absents. Aucune erreur de compilation ne constituait cette preuve.

Après GREEN et corrections, XML frais :

| Suite | Résultat | XML |
|---|---:|---|
| GameDayVoteTests | 9/9 | `artifacts/tests/20260926T074325Z-72649178/results.xml` |
| GameDayNetworkTests | 2/2 | `artifacts/tests/20260926T074000Z-fd3d0546/results.xml` |
| SeatedViewTests | 3/3 | `artifacts/tests/20260926T074015Z-2713ea39/results.xml` |
| EditMode complet | 42/42 | `artifacts/tests/20260926T074122Z-8f7151d9/results.xml` |
| PlayMode complet | 52/52 | `artifacts/tests/20260926T074132Z-bc4808ff/results.xml` |

Le test TLS vérifie les mêmes octets de bulletin chez un observateur mort et chez les vivants, le refus de sa commande, et l'absence de décès avant la fin de la transition nocturne. Le parcours UGUI invoque les vrais boutons d'élection, annulation, vote village et départage. Les tests de règle couvrent zéro voix, pluralité, égalité sans Capitaine, délai exact avant `Tick`, retrait de cibles, ancien tour, raccourcissement irréversible et plusieurs nuits d'abstention. Le Player Mac ou Windows n'a pas été lancé pour ce plan ; ces XML sont des preuves Editor locales.

## Déviations du plan

**[Rule 2 — raccord indispensable]** L'UI active du vote appartenait à `LobbyMenu`, tandis que `GamePresenter` ne porte que la barre passive. L'UI y a été ajoutée afin de garder un seul propriétaire du clavier, d'Échap et du focus. `LobbySession`, `GameWire`, `GameState` et `LobbyProtocol` ont été étendus pour porter la commande et la projection réelles, sans changement du format WW2 de l'invitation. Commit `fc18943` et `3dd4066`.

**[Rule 1 — cadence nocturne]** La source épinglée garde 60 ticks de transition finale après le vote des loups avant l'aube ; le socle 03-02 passait immédiatement à l'aube. `NightEndTransition` conserve les morts en attente 3 s et ferme les accès privés, avec régressions adaptées. Commit `fc18943`.

**[Rule 2 — commande différée]** Élection et village partageaient le même `TurnId` alors que leurs commandes utilisent le même genre. Une commande retardée aurait pu devenir un bulletin du scrutin suivant ; incrémenter le tour à chaque scrutin l'empêche. Commit `1e9ee32`.

**[Rule 1 — échéance du départage]** Lors d'une déconnexion en départage, le retrait du joueur recopiait l'ancienne échéance du vote village. La correction conserve les 30 s propres au départage, retire les voix entrantes et sortantes, et revalide les candidats vivants. Commit `6b589b2` ; le test `RemovingTieTargetRevokesItWithoutADeadVictim` renforcé dans `cf037a8` vérifie explicitement l'échéance à 538, l'absence de victime à 537 et la résolution à 538.

## Limites et suite

La succession du Capitaine mort, le résultat complet et le retour au salon appartiennent à 03-04. `PendingContinuation` est le point de reprise typé `ScenePeriodDay` / `ScenePeriodNight` prévu pour ce plan ; il n'est pas encore consommé par 03-03. Les canaux de 03-05, la recette de 03-06 et les essais humains Mac/Windows, réseau réel et souris physique restent ouverts. La phase 2 garde quatre recettes `02-HUMAN-UAT` et le statut `human_needed`. Aucun compte cloud, service public ou publication n'a été utilisé.

## Self-Check: PASSED

Les deux fichiers de tests et leurs `.meta` existent. Les six commits de tâche et de revue sont présents dans Git. Les XML des suites complètes exécutent 42 tests EditMode et 52 PlayMode sans échec ; la dernière modification de test repasse dans le XML ciblé 9/9 ci-dessus. Aucun fichier artistique préexistant n'a été indexé ni modifié par ce plan.
