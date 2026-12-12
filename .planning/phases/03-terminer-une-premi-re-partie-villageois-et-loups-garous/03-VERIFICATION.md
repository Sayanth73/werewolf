---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
verified: 2026-09-26T12:01:08Z
status: human_needed
score: 5/5 must-haves verified
overrides_applied: 0
human_verification:
  - test: "Partie à six sur Mac et Windows"
    expected: "Six personnes terminent avec verdict commun, secrets individuels, texte, et revanche propre."
    why_human: "La preuve Player utilise deux Mac graphiques et quatre sessions TLS QA ; Windows est construit mais non exécuté."
  - test: "Lisibilité à douze"
    expected: "Douze personnes accèdent aux sièges, cibles et résultats à 100 et 150 pour cent."
    why_human: "Les captures ne prouvent pas le geste physique ni la lisibilité sur les machines cibles."
  - test: "Droits vécus par les joueurs"
    expected: "Sommeil, chat de meute, lecture seule des morts et révocation des contrôles sont compris et utilisables."
    why_human: "Les tests de DTO et d'octets ne prouvent pas la compréhension des écrans en situation."
  - test: "Départ, succession et interruption"
    expected: "La succession et les sorties sont claires ; une perte d'hôte ne crée aucun faux gagnant."
    why_human: "Les scénarios pilotés et captures ne couvrent pas la perception des transitions et confirmations."
  - test: "Clavier, souris et appréciation esthétique"
    expected: "Carte, vote, chat, focus et options d'accessibilité restent utilisables ; le créateur donne son avis visuel."
    why_human: "Les gestes physiques et l'approbation du créateur ne peuvent être déduits du code."
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 3 — Vérification goal-backward

> **Portée historique :** les tableaux et le score ci-dessous vérifient03-01 à03-06, avant le recadrage du vote directement sur les personnages et la refonte UI du créateur. Ils ne prouvent pas ces nouvelles interactions. `VOTE-01` a été rouvert pour03-07 ; consulter son SUMMARY final et `03-UI-REFONTE-REVIEW.md` avant toute conclusion sur l'interface courante. La clôture03-07 est documentée dans l’addendum suivant. Les recettes humaines restent ouvertes.

## Addendum — vote dans la scène et refonte03-07

**VOTE-01 vérifiée localement, statut de phase toujours `human_needed`.** La base courante est364a686+a955e76 puis577b1d9 ; les anciennes listes de scrutin ne satisfont plus le parcours. Références relues : `docs/REFERENCE-LOUPGAROU.md`, chapitre01§4 et chapitre04§§1–6. Effets conservés : un bulletin par participant, changement/annulation au clic, voix/participants/pourcentage et marque personnelle au-dessus de la cible, audiences distinctes jour/Loups, capitaine sans double voix, succession nocturne privée sans réveil. Les gardes géométriques et raccourcis Unity sont explicités dans03-VOTE-SCENE-PATTERNS.

| Contrôle nouveau | Preuve et portée |
|---|---|
| Visée/clic dans les deux Players, changement, annulation et compteurs convergents6/12 | `artifacts/game/20260926T145741Z-995f5fc5/vote-scene-six/result.json` et `vote-scene-twelve/result.json`, PASS ; deux PIDs distincts par scénario, plus4/10 sessions QA TLS. Buildcbb3bf. |
| Droits, sommeil, mort, menus et clavier | Sept scénarios PASS du même run ; octets privés comparés en mémoire. UI réelle d’un vivant et d’un mort comparée avant expurgation ; le masquage des captures n’est pas une preuve de confidentialité. Vote12/petite fenêtre : `145910Z-d3a75b23`. |
| Régressions du jeu et de l’UI | EditMode69/69 `144450Z-80ac9e27`, PlayMode78/78 `145503Z-e1566d9d`, XML inspectés par root ; assertions métier conservées lors de la migration des anciens libellés/tailles/défilements. |
| Dernière correction de navigation |577b1d9 ajuste uniquement les largeurs des boutons selon leurs libellés. LobbyMenu10/10 `150420Z-05cf9586`, buildcourant52eba (`150445Z-81a5eab6`), probeUI960×540/150% PASS `150508Z-523d4632`. L’ancienne campagne métier conserve son hashcbb3bf ; elle n’est pas comptée comme réexécutée sur52eba. |
| Apple Design effectivement appliqué | UiStyle partagé, hiérarchie, contraste, navigation, mouvement interruptible, composeur stable et compteurs lisibles. Root et relecteur inspectent le rendu100/150% et960×540 ; détails et limites dans03-UI-REFONTE-REVIEW et03-VOTE-SCENE-CODE-REVIEW. Aucun accord esthétique du créateur supposé. |

La notice `docs/DEMO-VOTE-SCENE.md` et03-07-SUMMARY donnent les chemins et empreintes complets. Les cinq essais03-HUMAN-UAT sont actualisés pour la visée/clic et restent pending. Aucun microphone, connexion Internet/NAT, essai Windows exécuté, souris/pavé tactile physiques ni groupe humain6/12 n’est validé par cet addendum. Les pouvoirs04 et le vocal05 restent la suite autorisée.

## Vérification historique03-01…06

**Objectif :** Un groupe de six à douze amis termine une partie privée Villageois/Loups-Garous selon les règles de référence sans divulguer les secrets. L'objectif MVP est une user story valide (`user-story.validate: true`). **Verdict technique :** les cinq critères du roadmap sont étayés ; **statut global `human_needed`** car les cinq recettes de `03-HUMAN-UAT.md` restent en attente. Aucune personne supplémentaire, exécution Windows, connexion Internet ni validation esthétique n'est inférée des sondes QA.

## User Flow Coverage

| Étape de l'histoire | Attendu | Preuve primaire | État |
|---|---|---|---|
| Réunir puis lancer | Hôte seul, 6–12 connectés, même GameId | `GameRules.TryStart` valide hôte/roster, mélange rôles et sièges ; `LobbySession.TryStartGame` emploie le roster des pairs ; résultats `six`/`twelve` du build final, deux PIDs Mac distincts, 4/10 sessions TLS QA, refus du treizième | ✓ VERIFIED localement |
| Connaître sa carte sans divulguer celle des autres | Carte propre et partenaires loups seulement | `GameProjection.ForRecipient` construit un DTO par destinataire ; `LobbySession.BroadcastGameViews` sérialise chaque DTO via `GameWire.WriteView` ; `GameProjectionTests`, `GameStartNetworkTests` et sonde `permissions` inspectent les audiences | ✓ VERIFIED localement |
| Jouer nuit, aube, jour, texte et votes | Horloge hôte, délais et résolutions, canaux autorisés | `GameRules.Tick`, `GameVoting`, `GameChat` et permissions de projection ; tests EditMode/PlayMode et sondes 6/12 jusqu'au verdict | ✓ VERIFIED localement |
| Terminer et lire l'issue | Élimination de camp, égalité possible, gagnants morts inclus, arrêt terminal | `GameRules.CheckTerminal`, `GameProjection` pour `WinnerIds`/`SurvivorIds`, `GameEndTests` et `GameFullNetworkTests` ; captures Player de résultat à 100/150 % | ✓ VERIFIED localement |
| Vivre la partie entre amis sur les appareils visés | Six à douze humains, Windows/Mac et interactions physiques | `03-HUMAN-UAT.md` liste cinq essais en attente ; aucun essai humain déclaré | ? HUMAN |

## Critères observables du roadmap

| # | Critère | État | Évidence et limite |
|---|---|---|---|
| 1 | Partie commune 6–12, preset, cartes aléatoires et secret ; Villageois sans tour propre | ✓ VERIFIED | `GameRules.cs:35-72`, `GameProjection.cs:9-62`, `LobbySession.cs:336-353,397-430` ; XML et résultats `six`/`twelve`/`permissions`. La source de hasard déterministe est limitée au pilote QA ; `CryptoGameRandom` est la source de production. |
| 2 | Première nuit, alternance, loups collectifs, Commun et Morts selon droits | ✓ VERIFIED | `GameRules.cs:128-229`, `GameVoting.cs:14-72`, `GameChat.cs:41-60,126-175` ; sondes complètes et tests réseau. Le vocal est explicitement phase 5. |
| 3 | Expirations, mort à l'aube une fois, refus des commandes invalides | ✓ VERIFIED | `GameRules.cs:74-126,139-180,230-328`, `GameVoting.cs:26-54` ; tests ciblés et suites XML. |
| 4 | Changer/annuler, élection, succession et départage sans double voix | ✓ VERIFIED | `GameVoting.ToggleChoice/Leaders`, `GameRules.cs:171-225,249-328`, `LobbySession.TryVote` ; `GameDayVoteTests`, `GameEndTests`, scénario `ui`. Les gestes humains restent à confirmer. |
| 5 | Verdict et gagnants incluant morts ; parité non terminale ; aucun redémarrage spontané | ✓ VERIFIED | `GameRules.CheckTerminal`, `GameProjection.ForRecipient`, `LobbySession.TryReturnToLobby` ; tests de fin/TLS et sonde 6/12. La revanche nécessite la commande de l'hôte. |

**Score : 5/5.** Aucun gap de code observé pour ces critères. Leur usage réel reste sujet à la recette humaine ci-dessous.

## Artifacts, wiring et flux de données

| Artefact | Existence / substance / liaison | Flux réel |
|---|---|---|
| `GameRules.cs`, `GameVoting.cs`, `GameState.cs` | Présents, règles et état non vides ; utilisés par `LobbySession` | Roster réel TLS → autorité → événements de tour, mort et résultat |
| `GameProjection.cs`, `GameWire.cs` | Présents ; `LobbySession.BroadcastGameViews` projette pour chaque pair avant sérialisation | État autoritaire → DTO personnel → trame TLS ; seules les données permises par le destinataire y figurent |
| `GameChat.cs`, `GameChatWire.cs`, `GameChatPanel.cs` | Présents ; `LobbySession.AcceptChat` et diffusion des pages appellent les permissions | Texte et auteur de connexion → stockage borné par canal → projection lisible → panneau ; pas de prop vide permanente |
| `GamePresenter.cs`, `LobbyMenu.cs`, `LobbyScenePresenter.cs` | Présents, attachés par le bootstrap ; vues `LocalGameView`, permissions et roster les alimentent | Vues reçues → HUD, carte, vote, chat et résultat ; `TryVote` et `TryStartGame` reviennent à la session |
| `GameEvidence.cs`, `game_probe.py`, `GameFullNetworkTests.cs`, `docs/DEMO-PARTIE.md` | Présents et substantiels ; le SDK confirme les quatre artifacts 03-06 | Le probe lance deux Players `--qa-game`, vérifie manifest/hash/PIDs ; le pilote utilise `LobbySession.JoinAsync/TryStartGame/TryVote/TrySendChat`, les mêmes commandes que la production |

Le vérificateur automatique `verify.key-links` signale quatre « Source file not found » pour le plan 03-06 parce que ses noms de source sont des basenames (`GameEvidence`, `game_probe.py`), alors que les fichiers réels sont sous `Unity/...` et `tools/...`. Les liens ont été suivis manuellement : `game_probe.py:157` lance `--qa-game`, `GameEvidence.cs:118,152,191,219,252` passe par la session normale, `GameFullNetworkTests.cs:163-248` observe les octets du transport et `docs/DEMO-PARTIE.md` pointe les RunIDs matériels. Il s'agit d'une limite du résolveur de chemins, pas d'un lien manquant.

## Preuves comportementales et limites

| Contrôle | Résultat observé |
|---|---|
| XML Editor / PlayMode complets | `artifacts/tests/20260926T114606Z-48fe8d7b/results.xml` : 56/56 ; `20260926T114618Z-2f1d43fc/results.xml` : 69/69, zéro échec. Régressions finales : Full 4/4, Chat 9/9. Les XML ont été parsés ici ; suites non relancées. |
| Builds finaux | Mac et Windows `build-report.json` portent `Succeeded`, zéro erreur. Les archives sont présentes ; SHA-256 recalculés : Mac `b476c997440ee6b67b438e1e098303951f8761268e0b93ee9035462107f0dc56`, Windows `c2812525cb50d0342516b44930f708c6a85af39c711e6ab36e4185e3013b5ecf`. Windows non lancé. |
| Sondes Players finales | Les cinq `result.json` sous `artifacts/game/20260926T115228Z-6e7ecb10/` portent `passed: true`, PIDs hôte/invité différents ; `six` et `twelve` finissent Village, `permissions` établit `privateBytesCorrect` et `deadBytesAbsent`, `ui` établit succession et chat lecture seule, `host-loss` établit interruption. Les `false` privés des autres scénarios signifient non exercé. Rapports inspectés ; sonde non relancée pendant cette vérification déléguée. |
| Anti-patterns | Aucun `TBD`, `FIXME` ou `XXX` dans les fichiers de règles, projection, chat, session, présentation et sonde de cette phase. Les `return null` trouvés sont des gardes d'absence/abstention, pas un rendu figé. `03-REVIEW.md` est clean ; `03-SECURITY.md` ferme les 30 menaces déclarées. |
| UI | Revue finale `03-UI-REVIEW.md` : 18/24 sans bloqueur ; double titre « Résultat » mineur. Captures Mac 100/150 % et clavier programmatique ne remplacent pas le contrôle physique. Skill `apple-design` pris en compte pour cette revue. |

## Couverture des exigences

| ID | Plan | Preuve principale | Statut technique |
|---|---|---|---|
| LOBBY-06 | 01, 06 | `GameRules.TryStart`, `six`/`twelve`, refus treizième | ✓ |
| GAME-01 | 01, 06 | `GameRules.TryStart`, `GameProjection.ForRecipient`, tests Start | ✓ |
| GAME-02 | 02, 03, 06 | `GameRules.Tick`, tests Night/Day et parcours complets | ✓ |
| GAME-03 | 02, 03, 06 | échéances `GameRules`/`GameVoting`, abstentions en tests | ✓ |
| GAME-04 | 02, 04, 06 | `PendingDeaths` et `ResolveDawn`, tests Night/End | ✓ |
| VOTE-01 | 02, 03, 06 | `GameVoting.ToggleChoice`, `LobbySession.TryVote`, tests Day | ✓ |
| VOTE-02 | 03, 06 | élection et départage `GameRules`, tests Day/TLS | ✓ |
| VOTE-03 | 04, 06 | `OpenSuccession`/`CompleteSuccession`, scénario `ui` | ✓ |
| VOTE-04 | 03, 06 | `GameVoting.Leaders`, résolution `VillageVote`, tests Day | ✓ |
| END-01 | 04, 06 | `CheckTerminal`, tests End/Full : victoire, égalité, parité | ✓ |
| END-02 | 04, 06 | `WinnerIds`/`SurvivorIds`, phase `Result`, captures finales | ✓ |
| ROLE-01 | 01, 02, 05, 06 | enum limité, aucune commande nocturne Villageois, droit Commun | ✓ |
| ROLE-02 | 02, 05, 06 | `Wolves` + `GameVoting.Resolve` + canal Loups, tests/probe permissions | ✓ |
| TEXT-01 | 05, 06 | `ChatPermissions.For`, `GameChat.TrySend`, tests Chat | ✓ |
| SECRET-01 | 01, 02, 04, 05, 06 | projection personnelle, pages par droit, canaries avant parsing | ✓ |
| SECRET-03 | 01, 02, 03, 04, 05, 06 | gardes identité/tour/échéance/ID, tests adversariaux | ✓ |

Les 16 IDs figurent tous dans les six plans ; aucun ID orphelin de phase 3 n'est détecté. Les pouvoirs des trois autres rôles appartiennent à la phase 4, le vocal à la phase 5, et la validation de groupe sur les deux plateformes à la phase 6 ; aucune de ces portées n'est revendiquée ici.

## Vérification humaine requise

Les cinq scénarios détaillés de `03-HUMAN-UAT.md` restent `pending` : partie à six sur Mac/Windows, lisibilité à douze, droits vécus, départ/succession/interruption, navigation physique et avis esthétique. Ils couvrent la différence entre preuve locale instrumentée et partie entre amis ; aucun n'a été converti en approbation implicite. Le rapport est donc `human_needed`, même avec cinq critères techniques vérifiés.

_Vérifié : 2026-09-26T12:01:08Z — Codex (gsd-verifier). Aucun commit._
