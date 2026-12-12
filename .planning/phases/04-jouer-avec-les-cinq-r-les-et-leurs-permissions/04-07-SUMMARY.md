---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
plan: "07"
subsystem: game, network, qa, delivery
tags: [unity, tls, five-roles, apple-design]
requires:
  - phase: 04-06
    provides: cinq rôles et confidentialité transverse
provides:
  - parties TLS complètes à six et douze, trois verdicts et reset
  - deux Players Mac avec preuves de composition, pouvoirs et permissions
  - paquets Mac et Windows, notice et recettes humaines
requirements-completed: [LOBBY-05, ROLE-03, ROLE-04, ROLE-05, TEXT-02, SCENE-02, SECRET-02]
affects: [05]
tech-stack:
  added: []
key-files:
  created: [docs/DEMO-CINQ-ROLES.md]
  modified: [Unity/Assets/Tests/PlayMode/GameFullNetworkTests.cs, Unity/Assets/Scripts/Multiplayer/GameEvidence.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, tools/unity/game_probe.py]
completed: 2026-09-26
metrics:
  tasks: 3
  editmode_passed: 107
  playmode_passed: 103
  subsequent_menu_passed: 10
  full_player_scenarios: 15
  final_targeted_player_scenarios: 2
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 4 Plan 07 : parties complètes et livraison

Les cinq rôles terminent des parties à six et douze sur les vraies connexions TLS. Les tests parcourent les victoires Village et Loups, l’égalité par morts atomiques, la succession et la revanche. Le vote et les pouvoirs restent des actions sur les personnages ; la Sorcière choisit Vie/Mort puis agit au premier clic, sans confirmation.

## Référence et comportements conservés

`docs/REFERENCE-LOUPGAROU.md`, chapitre01 §§1–5 : composition, première nuit, ordre, aube atomique, capitaine sans double voix, victoire sans parité automatique. Chapitre02, fiches Voyante/Sorcière/Petite Fille : délais, résultats privés, ressources uniques et écoute seule. Chapitre04 §§1–6,8 : audiences, masquage, chats, sélection et absence d’indices sonores des actions privées. Les adaptations sont identifiées dans04-CONTEXT et DECISION-SORCIERE-ACTION-DIRECTE. Apple Design a été lu par root et les intervenants visuels ; son application est inspectée dans les captures réelles, pas déduite des tests.

## Changements et commits

| Commit | Changement |
|---|---|
| `dceffae` | Six nouveaux parcours TLS cinq rôles, en plus des quatre parcours existants : six/douze, sauver, empoisonner, passer, succession, issues et grandes meutes. |
| `9483255` | Scénarios deux Players five-roles-six/twelve, comparaison du hash d’état public et observation réelle de la revanche, captures et schéma public du runner. |
| `ad0cea4` | Le titre du verdict affiche Résultat même après consultation de la Voyante. Seule modification de production de cette revue finale. |
| `1ddbb78` | Le pilote attend les permissions de chat et son propre bulletin avant message/avance d’horloge ; corrige une course QA reproduite en petite fenêtre. |
| `38856ba` | Le pilote cadre réellement Composition et chaque compteur à100/125/150 %, contrôle lignes/boutons dans le viewport et masque l’invitation avant capture. |

`MultiplayerBootstrap` ne nécessitait aucun changement. Les API de livraison03 réellement réutilisées sont `LobbySession.HostAsync/JoinAsync/TrySetComposition/TryStartGame/TryVote/TryConsultRole/TryUseWitch/TrySendChat/TryReturnToLobby` et `game_probe.py --build-dir --scenario --presentation-audit --width --height`, avec `--self-test`. Aucun moteur QA parallèle ni commande administrative TLS. Horloge et hasard déterministes sont injectés uniquement côté hôte QA ; un parcours séparé conserve horloge réelle et hasard cryptographique.

## Vérifications et provenance exacte

| Contrôle | Preuve | Résultat |
|---|---|---|
| Parcours TLS complets ciblés | `artifacts/tests/20260926T184203Z-4b6447a5/results.xml` | 10/10, caractérisation GREEN ; aucun faux RED métier |
| EditMode complet, source9483255 | `20260926T184437Z-0d80e43f/results.xml` | 107/107, zéro ignoré/échec |
| PlayMode complet, source9483255 | `20260926T184533Z-16974d64/results.xml` | 103/103, zéro ignoré/échec |
| Menus après correctif de titread0cea4 | `20260926T185420Z-1d4f6c03/results.xml` | 10/10 |
| Self-test du runner après derniers changements | `python3 tools/unity/game_probe.py --self-test` | PASS, allowlist, PIDs, nettoyage |
| Campagne quinze scénarios, build1ddbb78 | `artifacts/game/20260926T190511Z-eebd584e` | 15PASS sur le paquet190050Z-4c47fa9c |
| Compléments cinq rôles6/12 à960×540, même build | `190426Z-a52e51b5`, `190831Z-ecba7233` | PASS ; cadrage composition insuffisant découvert ensuite |
| Derniers cinq rôles6/12 à960×540, build38856ba | `192331Z-40ef52ff`, `192353Z-57519d9e` | PASS,46/46captures ; chaque compteur réellement dans le viewport |
| Paquets finaux et archives | `artifacts/builds/20260926T192211Z-59a9fb89` | Mac arm64 et Windows x64 Succeeded ; verify-artifacts PASS |

Les suites complètes précèdent le seul correctif de titre, vérifié par les10 tests menus. Les changements ultérieurs sont exclusivement QA ; seule la chaîne touchée est rejouée, sans présenter les anciennes exécutions comme nouvelles. La campagne15 conserve son binaire exact et ses hashes. Le dernier build ne change que le cadrage des captures de composition ; ses deux scénarios impactés sont réexécutés jusqu’au verdict et à la revanche.

XML EditMode SHA256 `fce51bd1e85f953fe488aad8575cabfd302b32a3dbd7768348290075ef394ea2` ; PlayMode `45cc16b9c758ddc72aafe4e898db2fb2f6248123d59ddde44d06e422a127e0a6`. Source finale `38856bac2d0f90505dcb0fbe84f8f93b7a2bde3b`,279fichiers Unity suivis, SHA256 `c2a1b1d871ce042700a84fc199793a17f65141e48450ccae81e888ccc97cd2a6`. Les deux builds partagent cette source propre ; `source-provenance.json` conserve la méthode.

Archives finales : Mac `14e5d6ab7063e486aeb6d750915fea23e4c5c4efef7e1ec0e8e1fb17c1d106b9`, Windows `641ce326cdebbaea0093593450dcce8b72546e22ed006375db46343c49973143`.

## Revue, visuel et écarts

04-DELIVERY-REVIEW détaille D01…D11 : corrections de fixtures, titre de résultat et cadrage de preuve. La première tentative de revue de code déléguée a échoué par limite d’agents ; root a effectué cette revue sans la présenter comme indépendante. Une vérification GSD indépendante a ensuite pu être menée :04-VERIFICATION contrôle5/5 critères localement et identifie le manque de cadrage960, corrigé dans38856ba. La reprise de ce rapport examine uniquement les nouvelles images. Aucune régression de règle ou fuite observée.

Root inspecte choix de potion100/150, résultat Voyante, compteurs de vote àdouze, Murmures960, verdict et composition : mêmes surfaces, focus, navigation fixe, texte agrandi et contenu défilable. Les cinq compteurs restent accessibles à150 % et leurs boutons sont dans le viewport. Les captures secrètes sont expurgées avant écriture. Cela atteste le rendu inspecté, pas l’approbation esthétique du créateur ou une manipulation physique.

## Couverture et limites

LOBBY-05 : composition et grandes meutes ; ROLE-03 : Voyante et consultation ; ROLE-04 : Sorcière et aube ; ROLE-05/TEXT-02 : Petite Fille/Murmures et révocation ; SCENE-02 : visibilité ; SECRET-02 : projections/octets/effets des tiers. Voir04-VERIFICATION et les tests par plan pour le détail.

Cinq recettes04-HUMAN-UAT restent ouvertes, ainsi que celles02/03. Deux Players Mac et4/10 sessions TLS QA ne sont pas6/12 humains. Windows est construit mais pas exécuté ; aucun Internet/NAT ou microphone humain vérifié. Les graphismes restants01-04…06, les rôles supplémentaires, la phase06 et Steam restent hors de cette tranche.

La phase04 est livrée localement, statut `human_needed`. Poursuivre la phase05 autorisée, après contrôle de ses plans ; aucune demande de réapprobation des choix déjà décidés.

## Self-Check: PASSED

Sources et commits présents, XML lus, rapports exacts inspectés, archives vérifiées, captures relues. Les fichiers artistiques préexistants sont conservés. Root garde les leases Unity et index Git pour la suite.
