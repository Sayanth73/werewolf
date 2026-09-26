---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
plan: "02"
subsystem: night-cycle
tags: [unity, game-rules, wolf-vote, tls, privacy, ugui]
requires:
  - phase: 03-01
    provides: Autorité pure, horloge monotone, projections par destinataire et transport TLS de partie
provides:
  - Première nuit 10 s, transition 3 s, scrutin loups 30 s, aube atomique et préjour 2 s
  - Scrutin collectif avec choix, changement, annulation, raccourcissement irréversible et pluralité fidèle
  - Vues de vote par destinataire et révocation des regards au passage de phase
  - Panneau UGUI des loups, sommeil de scène et voile de nuit interruptible
affects: [03-03, 03-04, 03-05, phase-04]
tech-stack:
  added: []
  patterns: [deadline autoritaire avant mutation, vote secret projeté avant sérialisation, epoch révoqué avant transition]
key-files:
  created: [Unity/Assets/Scripts/Game/GameVoting.cs, Unity/Assets/Tests/EditMode/GameNightTests.cs, Unity/Assets/Tests/EditMode/GameProjectionTests.cs, Unity/Assets/Tests/PlayMode/GameNightNetworkTests.cs]
  modified: [Unity/Assets/Scripts/Game/GameRules.cs, Unity/Assets/Scripts/Game/GameProjection.cs, Unity/Assets/Scripts/Game/GameState.cs, Unity/Assets/Scripts/Multiplayer/GameWire.cs, Unity/Assets/Scripts/Multiplayer/LobbySession.cs, Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, Unity/Assets/Scripts/Multiplayer/GamePresenter.cs, Unity/Assets/Scripts/Multiplayer/LobbyScenePresenter.cs]
key-decisions:
  - "Un vote secret inchangé publiquement ne produit ni octet ni nouvelle séquence de vue chez le dormeur."
  - "Le passage de phase révoque l'epoch des regards avant de changer l'état, puis les nouvelles permissions sont publiées."
  - "Le protocole réseau passe à 3 pour GameWire et les regards horodatés par epoch ; l'invitation reste WW2."
requirements: [GAME-02, GAME-03, GAME-04, ROLE-01, ROLE-02, VOTE-01, SECRET-01, SECRET-03]
requirements-completed: []
requirements-partial: [GAME-02, GAME-03, GAME-04, ROLE-01, ROLE-02, VOTE-01, SECRET-01, SECRET-03]
duration: 25min
completed: 2026-09-26
---

# Phase 03 Plan 02 : nuit collective et aube

**Six à douze participants traversent la première nuit sur l'horloge de l'hôte ; les loups choisissent une cible par scrutin privé, dont le décès et le rôle ne deviennent publics qu'à l'aube.**

## Réalisation

- `GameRules.Tick` parcourt les échéances autoritaires, même après un grand saut d'horloge : annonce initiale 10 s, transition 3 s, loups 30 s, aube atomique, préjour 2 s. `BeginNextNight` ouvre l'annonce suivante à 5 s pour le futur moteur de jour du plan 03-03. Le jour n'ajoute aucun débat chronométré. Une commande reçue à l'échéance exacte est refusée avant le prochain `Tick`.
- `GameVoting` garde les bulletins par loup vivant, autorise toutes les cibles vivantes, y compris soi et alliés, et distingue une nouvelle intention d'un duplicata de commande. Tous les votants réduisent l'échéance à `min(échéance, maintenant + 10 s)` ; annulation et départ ne l'allongent jamais. Un départ supprime bulletin sortant et bulletins entrants, puis réévalue le cas « tous ont voté ». Le premier unique gagne, même loup ; une égalité exclut les loups et tire seulement parmi les autres ex æquo ; zéro vote ou égalité entre seuls loups ne tue personne.
- L'attaque reste dans `PendingDeaths` privé jusqu'à l'aube. Le rôle n'entre dans `GameSeat.RevealedRole` qu'après décès effectif. La disparition d'un camp donne une issue terminale ; deux camps vivants continuent même à parité et aucun nouveau tour ne démarre après `Result`.
- `GameProjection` sépare `CanVote`, `CanObserveVote`, `IsAsleep`, cibles, bulletins, choix propre, résultat loup et avatars visibles. Seuls les loups vivants reçoivent le scrutin ; le vote non final d'un loup ne modifie ni octets ni `GameView.Revision` d'un dormeur. L'échéance publique raccourcie, elle, est émise. `GameWire` sérialise ces seuls champs autorisés, valide les bornes et la fin exacte. `LobbyProtocol.Version` vaut 3 ; WW2 garde son format et son octet de protocole séparé.
- `LobbySession.Pump` fait avancer l'autorité et émet uniquement les projections modifiées. Les regards portent l'epoch dans les deux sens ; une transition révoque l'ancien epoch avant la mutation, purge les permissions en attente et revalide sous le writer TLS sans trou de séquence ni fermeture du pair. L'hôte endormi ne reçoit pas non plus `GazeReceived` localement. Le client rejette ancien epoch, ancien tour et auteur absent de ses avatars autorisés.
- `LobbyMenu`, unique propriétaire du clavier et d'Échap, ouvre le panneau au réveil du loup. Il affiche la liste reçue, l'envoi neutre, puis le choix confirmé par l'hôte ; cliquer le choix confirmé l'annule. Focus et défilement hérités sont conservés, les contrôles indisponibles sortent du parcours Tab, les tailles 100/125/150 % et le contraste existants s'appliquent. `LobbyScenePresenter` masque immédiatement les corps non autorisés et remet leur pose à zéro avant réapparition. Le voile de scène se déplace depuis son opacité courante sur 160 ms, ou 80 ms en mouvement réduit, sous les interfaces publiques ; la caméra reste assise.

## Commits par tâche et preuves

| Tâche | Commit | Preuve Unity |
|---|---|---|
| 1 — RED comportemental et réseau | `b9b9e3d` | PlayMode `artifacts/tests/20260926T070304Z-863c4ec3/results.xml` : 1 exécuté, 1 assertion d'absence de transition ; EditMode `20260926T070321Z-9a2cd71c` : 1 exécuté, 1 échec comportemental ; aucun échec C# |
| 2 — autorité, scrutin, projection et transport | `2cd97cd` | EditMode GameNight 5/5 `20260926T071256Z-fa1c4f4e`, GameProjection 2/2 `20260926T071344Z-8eeda8c5`, PlayMode GameNightNetwork 2/2 `20260926T071422Z-64963f0c` |
| 3 — panneau, scène, révocation et cas de revue | `db27d4e` | PlayMode GameNightNetwork 2/2 `20260926T071959Z-2f4b84cd`, GameStartNetwork 8/8 `20260926T072024Z-29ee0855`, LobbyMenu 10/10 `20260926T072040Z-365a2dd9`, NetworkGaze 5/5 `20260926T071535Z-e63e4515` |
| 3 — ouverture au réveil | `8434c43` | PlayMode GameNightNetwork 2/2 `20260926T072209Z-185ef217` ; EditMode GameNight final 9/9 `20260926T072120Z-6d42e7e0` |
| 3 — contrôle de scène et ancrage | `60c312f` | PlayMode GameNightNetwork 2/2 `20260926T072636Z-ec7e7013` : corps distants masqués au sommeil puis visibles au réveil du loup, siège caméra inchangé |

Le test TLS utilise six sessions réelles et une horloge de test injectée uniquement dans l'autorité. Il voit le vote et son accusé, constate l'absence de changement d'octets chez un villageois, puis la mort et le rôle publics à l'aube. Un writer volontairement retenu pendant le passage à l'aube abandonne le regard ancien sans déconnecter son pair. Le test UGUI ouvre le vrai menu, sélectionne puis annule, vérifie six cibles dont soi et un allié, le sommeil reçu, le texte à 150 %, le masque réel des corps et l'ancrage stable du siège.

## Écarts et corrections

**[Règle 1 — livraison locale du regard]** La revue ciblée a trouvé que `AcceptGaze` émettait `GazeReceived` localement même lorsque l'hôte villageois dormait. La livraison locale vérifie maintenant son droit de destinataire, avec régression TLS hôte endormi dans GameNightNetwork. Commit `db27d4e`.

**[Règle 1 — départ pendant le vote]** Retirer un loup pouvait rendre tous les loups restants votants sans raccourcir l'échéance. `Disconnect` réévalue le scrutin ; un départ de cible retire ses bulletins entrants sans raccourci indu. Les deux chemins sont dans GameNight 9/9. Commit `db27d4e`.

**[Règle 2 — révocation avant writer]** Pour fermer la fenêtre entre mutation de phase et publication, `PermissionChanging` invalide l'epoch et les permissions sous l'autorité avant la transition. Les intentions et vues de regard transportent l'epoch ; les entrées déjà retenues sont abandonnées avant séquence/écriture. Commit `db27d4e`.

## Interfaces pour 03-03

`GameRules` conserve `TryStart/Apply/Tick/Disconnect/Project` et ajoute `BeginNextNight()` lorsque le vote de jour est résolu. `GamePhase` ajoute `RoleTransition`, `PreDay`, `NightAnnouncement` ; `Day` est un point de jonction sans scrutin tant que 03-03 ne l'ouvre pas. `GameVoting` expose `ToggleChoice`, `RemovePlayer`, `ShortenIfAllVoted` et `Resolve`, mais reste détenu par l'autorité ; `GameState.Voting` et `PendingDeaths` ne traversent jamais le réseau. `GameView` ajoute les droits et données de vote par destinataire, `VisiblePlayerIds`, `GameSeat.RevealedRole` et `WolfResult` privé. `LobbySession.TryVote(target, out commandId)` fabrique l'intention côté client et `GameResultChanged` annonce l'accusé ; le moteur déduit encore l'acteur du pair TLS. `LobbyProtocol.Version=3`, invitation WW2 inchangée dans sa structure, anciens WW1/protocole 1 incompatibles localement.

## Limites et suite

La transition instantanée `Dawn` est résolue avant toute vue suivante ; `PreDay` porte l'annonce de deux secondes. L'élection, le vote village, le Capitaine et la reprise automatique du cycle diurne relèvent de 03-03. Le rendu final des gagnants et survivants, les canaux texte et les autres rôles relèvent des plans suivants ; les exigences transversales restent donc partielles et ne sont pas cochées ici. Les preuves sont locales Unity EditMode/PlayMode ; essais humains Mac/Windows, réseau extérieur, microphones et avis artistique restent ouverts, tout comme les quatre recettes de phase 2.

## Known Stubs

- `Unity/Assets/Scripts/Game/GameRules.cs` : `Day` attend l'autorité de vote du plan 03-03 ; aucune fin ni nuit suivante n'est inventée par ce plan.
- `Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs` : `Result` n'a pas encore son écran final, livré en 03-04. Les rôles cachés et actions déjà résolus restent dans l'autorité.

## Self-Check: PASSED

Les quatre fichiers C# créés, leurs `.meta`, les cinq commits de production/test ci-dessus et les XML cités existent. Les suites ciblées ont exécuté plus de zéro test sans erreur C#. `git diff --check` est vert ; aucune instance Unity batch de ce plan ne reste active. Aucun asset artistique, GLB ou outil Blender préexistant n'a été modifié par ce plan.
