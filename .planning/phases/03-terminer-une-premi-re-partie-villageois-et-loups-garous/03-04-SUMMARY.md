---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
plan: "04"
subsystem: game
tags: [unity, tcp-tls, succession, outcome, rematch, ugui, tdd]
requires:
  - phase: 03-03
    provides: Capitaine, scrutins diurnes et départage autoritaires
provides:
  - décès unique, succession avec continuation discriminée et verdict de camp après résolution atomique
  - résultat stable avec gagnants historiques et survivants distincts, retour salon et revanche sur les mêmes connexions TLS
  - écran de résultat et départ confirmé, interruption locale seulement si la partie n'était pas terminée
affects: [03-05, 03-06, phase-04, phase-05]
tech-stack:
  added: []
  patterns: [GameId neuf, epoch de permissions monotone, génération de lifecycle sur writers TLS, projection par destinataire]
key-files:
  created: [Unity/Assets/Tests/EditMode/GameEndTests.cs, Unity/Assets/Tests/PlayMode/GameEndNetworkTests.cs]
  modified: [Unity/Assets/Scripts/Game/GameRules.cs, Unity/Assets/Scripts/Game/GameState.cs, Unity/Assets/Scripts/Game/GameProjection.cs, Unity/Assets/Scripts/Multiplayer/GameWire.cs, Unity/Assets/Scripts/Multiplayer/LobbySession.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, Unity/Assets/Scripts/Multiplayer/GamePresenter.cs, Unity/Assets/Scripts/Multiplayer/TlsTransport.cs]
key-decisions:
  - "La succession suspend un seul tour typé ClosedTurn ou InterruptedTurn ; un scrutin expiré est résolu à la reprise et les nouvelles phases repartent de cette résolution."
  - "Un départ après résultat modifie seulement la connexion historique ; le verdict, les gagnants et les survivants restent figés."
  - "Le protocole passe de 4 à 5 pour la projection finale et LobbyReset ; le format WW2 de l'invitation reste inchangé."
patterns-established:
  - "Une trame de jeu ou un regard retenu par un writer TLS revalide lifecycle, GameId ou epoch avant écriture et à la réception."
  - "LobbyMenu garde le clavier et le focus ; GamePresenter reste une barre passive sans minuteur en résultat."
requirements-addressed: [GAME-03, GAME-04, VOTE-03, END-01, END-02, SECRET-01, SECRET-03]
requirements-completed: [VOTE-03, END-01, END-02]
duration: 28min
completed: 2026-09-26
---

# Phase 3 Plan 04: Succession, résultat et retour salon Summary

**La mort du Capitaine suspend puis reprend le tour exact, la victoire fige les gagnants historiques, et l'hôte peut ramener tous les participants connectés au même salon TLS pour une nouvelle partie.**

## Performance

- **Durée :** environ 28 minutes, de 07:47 à 08:15 UTC le 26 septembre 2026.
- **Tâches :** 3/3 ; 2 tests RED initiaux, autorité/protocole, puis UI et revues corrigées.
- **Fichiers source/test touchés :** 12, dont deux tests nouveaux et leurs `.meta`.

## Réalisations et interfaces

- `GameState` porte `GameOutcome.None/Village/Wolves/Draw`, les états de connexion séparés de la vie, la raison de mort, `ScenePeriod` et une unique `PendingContinuation`. `ClosedTurn` indique `PreDay` ou `NextNight` ; `InterruptedTurn` garde phase, échéance initiale, bulletins filtrés et ancien Capitaine. La parité continue ; zéro camp donne égalité sans tirage ; les gagnants comprennent tous les membres du camp vainqueur, même morts/déconnectés, alors que les survivants sont listés séparément.
- L'élimination diurne, l'aube et la déconnexion utilisent une mort idempotente. Le résultat est calculé avant succession. Le Capitaine mort mais encore connecté peut seulement choisir un successeur vivant pendant 30 s ; mort déconnecté attend le tirage à l'échéance. Une succession nocturne masque les avatars et suspend scrutin/regards privés ; une succession diurne garde son contexte public. Les bulletins et l'échéance d'un scrutin interrompu sont conservés. Si l'ancien scrutin expire pendant la succession, il se résout une seule fois au retour, puis le **nouveau** tour obtient sa durée normale.
- Pendant un départage, la perte du Capitaine révoque son choix et résout immédiatement parmi les ex æquo encore vivants ; la victoire est calculée après ce décès, avant toute succession. Aucun départage n'est transmis au successeur.
- `GameWire` transporte période, issue, gagnants et survivants ; la révélation globale des rôles encore secrets intervient au résultat. Le rôle d’un joueur mort est déjà public dès sa mort effective, conformément au cycle livré en 03-02. Le protocole est v5 ; le préfixe WW2 de l'invitation n'a pas changé. `LobbyReset` conserve les pairs connectés et reconstruit le roster. Les anciennes commandes gardent leur GameId et sont refusées ; les anciennes vues sont écartées côté client. Une génération monotone invalide aussi les écritures de vues/regards retenues derrière le writer TLS au retour salon.
- `LobbyMenu` présente succession, issue, gagnants, survivants, rôles et états, puis propose « Retourner au salon » à l'hôte ou « Quitter la partie » à l'invité. Un départ actif demande « Rester dans la partie »/« Quitter la partie ». `GamePresenter` affiche le contexte jour/nuit et ne montre plus de minuteur au résultat. Le banc d'un déconnecté reste vacant et la caméra locale garde son siège. Perte hôte avant verdict : interruption sans gagnant. Perte hôte **après** verdict reçu : résultat conservé et sortie possible, aucune nouvelle action réseau.

## Commits des tâches et corrections

| Tâche | Commit | Contenu |
|---|---|---|
| 1 — RED | `525e832` | Tests EditMode et TLS, `.meta` |
| 2 — GREEN | `be9f520` | Mort/succession/résultat, projections, wire v5, retour TLS |
| 3 — UGUI | `c29da48` | Résultat, départ confirmé, interruption, tests UI et writer retenu |
| Revue cycle | `a7cb85f` | Départage avant verdict et échéance conservée |
| Revue résultat | `21d89a9` | Résultat reçu préservé malgré départ ultérieur de l'hôte |

## Preuves de tests

Les RED ont exécuté des tests compilés et échoué sur des assertions de comportement : `artifacts/tests/20260926T074847Z-7140b4ed/results.xml` (EditMode 2 exécutés, 2 échecs ; SHA-256 `8d288e9234313f10485380e07b43de1d3d9205a6a210540acfa9dc06068030d8`) et `artifacts/tests/20260926T074903Z-9f619488/results.xml` (PlayMode TLS 1 exécuté, 1 échec ; SHA-256 `6e81eb0f9de7333c0406344ef88c0af9350b63c35db9215ee76d238e56823ce7`). La revue a reçu ses propres RED : `artifacts/tests/20260926T081215Z-3b6c1526/results.xml` (9 exécutés, 2 échecs : Draw et échéance ; SHA-256 `5d8bdd6ed60f0d3a171ab78b32ba3f19e17850a10db94f28698ebebd8db0a7e8`) et `artifacts/tests/20260926T081455Z-3c999109/results.xml` (1 exécuté, 1 échec : résultat effacé après HostClosed ; SHA-256 `106054b250c048bc408843daff07414583c9511eaa120b1bcd2412595c38046a`). Aucun échec de compilation ou timeout n'a été compté comme RED.

| Cible GREEN finale | Résultat | XML |
|---|---:|---|
| `GameEndTests` | 9/9 | `artifacts/tests/20260926T081231Z-07830008/results.xml` |
| `GameEndNetworkTests` | 4/4 | `artifacts/tests/20260926T081518Z-c53415d4/results.xml` |
| `GameDayVoteTests` | 9/9 | `artifacts/tests/20260926T081319Z-be2b4233/results.xml` |
| `GameProjectionTests` | 2/2 | `artifacts/tests/20260926T075831Z-40d48b5b/results.xml` |
| `GameNightTests` | 9/9 | `artifacts/tests/20260926T080525Z-3b1e80df/results.xml` |
| `LobbyProtocolTests` | 5/5 | `artifacts/tests/20260926T080920Z-c2930d5e/results.xml` |
| `GameDayNetworkTests` | 2/2 | `artifacts/tests/20260926T080553Z-5c877d39/results.xml` |
| `NetworkSeatsTests` | 2/2 | `artifacts/tests/20260926T080542Z-c589f93c/results.xml` |

Le parcours TLS utilise six sockets et vérifie résultat partagé, refus d'ancienne commande, retour sans déconnexion, nouveau GameId, nouvelle admission et revanche. Il retient volontairement un writer au résultat puis le libère après reset : l'ancienne projection ne réapparaît pas. Les tests UGUI cliquent les vrais boutons de départ, retour et résultat ; ils observent banc vacant, siège local stable et absence de barre après retour. La perte de l'hôte est testée avant et après verdict. Ce sont des preuves Editor locales, pas un essai Player Mac/Windows ou Internet.

## Déviations et corrections

- **[Rule 3 — raccord wire]** `TlsPeer.ReceiveAsync` n'acceptait que les types 1–12 ; la nouvelle trame `LobbyReset` (13) causait `Invalid frame envelope` puis `HostClosed` chez les invités. La borne stricte nommée suit désormais `FrameType.LobbyReset` ; 03-05 devra l'étendre lors de tout nouveau type de trame. Vérifié par le TLS retour/revanche, commit `be9f520`.
- **[Rule 2 — sécurité lifecycle]** La garde initiale d'epoch pouvait réutiliser zéro au salon après reset ; un writer de regard retenu pouvait survivre à ce cycle. Une génération de lifecycle en plus de l'epoch, avec GameId retiré côté client, ferme ce passage. Vérifié avec writer retenu, commits `be9f520`/`c29da48`.
- **[Rule 1 — ordre des décès]** Revue `03-LIFECYCLE-REVIEW.md` : Capitaine dernier Villageois et dernière cible Loup pendant départage doit produire Draw après les deux morts ; l'ancien ordre figeait Wolves. Le départage est résolu avant vérification de victoire. RED puis GREEN, commit `a7cb85f`.
- **[Rule 1 — échéance reprise]** Le départ du Capitaine avec les autres votants déjà enregistrés raccourcissait l'échéance interrompue. La limite initiale est capturée avant le décès et gardée jusqu'à la reprise. RED puis GREEN, commit `a7cb85f`.
- **[Rule 1 — résultat stable]** Une fermeture hôte après verdict reçu déclenchait à tort « aucun résultat attribué ». La projection finale reste consultable ; seule une partie inachevée déclenche l'interruption. RED puis GREEN, commit `21d89a9`.
- **[Rule 2 — droits terminaux]** Le contexte visuel diurne ne donne plus de droit d'émission/réception de regard après `Result`, malgré les avatars visibles. Test règle et TLS, commit `c29da48`.

## Limites et suite

`GAME-03`, `GAME-04`, `SECRET-01` et `SECRET-03` restent partiels jusqu'aux pouvoirs, chats, sondes de confidentialité et recettes des plans suivants ; seuls `VOTE-03`, `END-01` et `END-02` sont cochés ici. Les canaux de 03-05, la recette 6/12 de 03-06 et les tests humains Mac/Windows/Internet restent ouverts. La phase 1 demeure à 3/6 ; la phase 2 a trois plans livrés mais reste `human_needed` avec quatre recettes `02-HUMAN-UAT`. Aucun compte, service public, achat ou ressource du plugin n'a été ajouté.

## Self-Check: PASSED

Les deux tests et leurs `.meta`, ce SUMMARY, les cinq commits de tâche/revue et les six XML RED/GREEN contrôlés existent. Les XML rapportent respectivement 2/2, 1/1, 2/9 et 1/1 échecs comportementaux pour les RED, puis 9/9 et 4/4 verts pour les GREEN finaux. Aucune suppression suivie ni fichier artistique n'appartient aux commits du plan.
