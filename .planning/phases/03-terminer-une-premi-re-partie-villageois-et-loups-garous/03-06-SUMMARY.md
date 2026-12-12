---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
plan: "06"
subsystem: testing
tags: [unity, tls, game, macos, windows, privacy, ugui]
requires:
  - phase: 03-05
    provides: Canaux textuels, projections privées et protocole 6
provides:
  - Parcours 6 et 12 participants sur vrais sockets TLS avec résultats autoritaires
  - Deux Players macOS graphiques par scénario et preuves expurgées
  - Paquets Mac et Windows vérifiés, notice et traçabilité locale
affects: [phase-04, phase-05, recette-humaine, phase-06]
tech-stack:
  added: []
  patterns: [qa-game opt-in, observation des octets avant parsing, manifest vérifié avant Player]
key-files:
  created: [Unity/Assets/Tests/PlayMode/GameFullNetworkTests.cs, Unity/Assets/Scripts/Multiplayer/GameEvidence.cs, tools/unity/game_probe.py, docs/DEMO-PARTIE.md]
  modified: [Unity/Assets/Scripts/Multiplayer/LobbySession.cs, Unity/Assets/Scripts/Multiplayer/TlsTransport.cs, Unity/Assets/Scripts/Multiplayer/MultiplayerBootstrap.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, Unity/Assets/Scripts/Multiplayer/GameChatPanel.cs, Unity/Assets/Scripts/Multiplayer/GamePresenter.cs, Unity/Assets/Tests/PlayMode/GameChatNetworkTests.cs]
key-decisions:
  - La QA accélère le temps et fixe le hasard uniquement au démarrage, sans commande réseau privilégiée ni règles parallèles.
  - Les preuves privées s'évaluent sur les octets de trois audiences en mémoire et sur toute la durée de la session.
  - Les captures de carte sont masquées avant écriture ; la revue visuelle complète le scan textuel des artefacts.
patterns-established:
  - Le probe refuse un binaire dont les fichiers ou l'archive divergent du manifest de build.
  - Les résultats de scénario déclarent les assertions non exercées sans les faire passer pour des échecs ou des preuves.
requirements-completed: [LOBBY-06, GAME-01, GAME-02, GAME-03, GAME-04, VOTE-01, VOTE-02, VOTE-03, VOTE-04, END-01, END-02, ROLE-01, ROLE-02, TEXT-01, SECRET-01, SECRET-03]
duration: 3h
completed: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 3 Plan 06 : Parcours complet et paquets de test

**Six puis douze connexions TLS atteignent un verdict cohérent dans le moteur de production ; deux vrais Players Mac affichent la partie sur un build vérifié, avec canaux privés contrôlés sur les octets reçus.**

## Performance

- **Durée :** environ 3 h, reprises et revue comprises.
- **Début :** 2026-09-26T08:57:10Z (premier commit).
- **Fin :** 2026-09-26T11:56Z environ.
- **Tâches :** 3/3.
- **Fichiers source, tests et outils modifiés/créés :** 10, plus deux métadonnées Unity et la notice.

## Livrables et preuve finale

- `GameFullNetworkTests` exerce des connexions TLS réelles à 6 et 12, les commandes normales du moteur, victoire Village et Loups, parité non terminale, plusieurs cycles d'abstention totale, retour/revanche et octets privés avant parsing. Ce sont des tests de raccordement et de caractérisation du circuit existant : aucun test déjà vert n'a été présenté comme RED. Aucune mutation directe de `Alive`, `Role` ou `Outcome` dans ces parcours.
- `GameEvidence` et `game_probe.py` sont opt-in avec `--qa-game`. Le probe lance deux PIDs de Players Mac graphiques par scénario, puis 4 ou 10 sessions TLS QA pour atteindre 6 ou 12. Scénarios `six`, `twelve`, `permissions`, `ui`, `host-loss` : **5/5 PASS** sur `artifacts/game/20260926T115228Z-6e7ecb10/`. Le scénario douze refuse aussi le treizième. Les cinq résultats portent le SHA Mac final `b476c997440ee6b67b438e1e098303951f8761268e0b93ee9035462107f0dc56`.
- `permissions/result.json` porte `privateBytesCorrect`, `privateBytesAbsent` et `deadBytesAbsent` vrais. Le loup, le Villageois et le mort sont instrumentés sur tous types de trames sensibles avant parse, avec contrôle cumulé jusqu'à fermeture/revanche. Dans les quatre autres scénarios ces booléens faux sont **non exercés**, sans conclusion négative. `ui/result.json` porte `successionObserved` et `chatReadOnlyObserved` vrais ; ailleurs ces booléens ne sont pas exercés.
- Captures réelles inspectées : `six/host-captures/resultat-100.png` et `resultat-150.png` sont deux tailles effectives différentes, `vote-100.png` et `vote-150-contraste-mouvement-reduit.png`, carte masquée, sommeil, `twelve/host-captures/salon-100.png` et `salon-12-bas-100.png`, `ui/host-captures/succession-150.png` et `chat-lecture-seule-150.png`, `host-loss/guest-captures/interruption-150.png`. Elles se trouvent sous le RunID ci-dessus. Résultat et sortie sont visibles en haut ; vote et CTA de lancement restent accessibles à 150 %. Un contrôle programmatique et des PNG ne constituent pas un essai physique complet clavier/souris.
- Suites complètes avant le dernier correctif ciblé : EditMode **56/56** (`artifacts/tests/20260926T114606Z-48fe8d7b/results.xml`) et PlayMode **69/69** (`artifacts/tests/20260926T114618Z-2f1d43fc/results.xml`). Après le correctif du garde de preuve et du retour chat : `GameFullNetworkTests` **4/4** (`artifacts/tests/20260926T114811Z-0fb443eb/results.xml`), `GameChatNetworkTests` **9/9** (`artifacts/tests/20260926T115058Z-e0ba064a/results.xml`), auto-test probe PASS. XML neufs avec assertions exécutées >0. Pas de nouvelle suite complète sans modification de ces autres domaines.
- Build final `artifacts/builds/20260926T115144Z-42f8238e/` : archives Mac `b476c997440ee6b67b438e1e098303951f8761268e0b93ee9035462107f0dc56` et Windows `c2812525cb50d0342516b44930f708c6a85af39c711e6ab36e4185e3013b5ecf` (SHA-256). `build.py --verify-artifacts` PASS après le probe. Windows est compilé et vérifié, jamais exécuté ici.
- [Notice de partie](../../../docs/DEMO-PARTIE.md) : lancement, règles, contrôles, preuves pour les 16 exigences et D-01…D-07, distinction des limites.

## Commits par tâche

1. **Tâche 1 — partie et confidentialité TLS :** `b535f15` (tests de caractérisation/raccordement). Les cas Loups, abstention et horloge de production ont été ajoutés avec `100b519`.
2. **Tâche 2 — deux Players et QA :** `6378a69` (harness opt-in, premier rendu). Les corrections d'accessibilité, scénarios distincts et fail-closed ont suivi dans `100b519`, `14f99d4` et `824c1dd`.
3. **Tâche 3 — build et notice :** build final et cinq scénarios sur `824c1dd`; `docs/DEMO-PARTIE.md` et ce résumé dans le commit documentaire final.

## Décisions et écarts corrigés

**[Règle 1 — défaut UI, tâche 2]** Les premières images montraient des titres de vote répétés et une action hors écran à 150 %, un lancement rogné dans le salon, un chat actif trop accentué et une sortie de résultat trop basse. `LobbyMenu`, `GamePresenter` et `GameChatPanel` regroupent maintenant les informations, placent les actions immédiatement visibles, réservent l'ambre à la décision ou sélection confirmée, et alignent sommeil et erreurs sur le contrat UI. Les captures finales 100/150 ont été examinées suivant [apple-design](/Users/sayanth/.agents/skills/apple-design/SKILL.md). Commits `6378a69`, `100b519`, `824c1dd`.

**[Règle 1 — défaut de preuve, tâche 2]** Une première capture exploratoire de carte n'était pas suffisamment masquée. Cette tentative a été **rejetée**, ses répertoires temporaires supprimés, puis le masque a été posé dans le Player avant `ScreenCapture`. Elle ne constitue aucune preuve d'expurgation réussie. Les captures finales ont été inspectées visuellement ; le scan de canaries textuels sur PNG brut ne prétend pas lire les pixels. Commits `6378a69`, `14f99d4`.

**[Règle 2 — confidentialité des preuves, tâche 2]** L'instrumentation initiale ne surveillait pas assez longtemps les trames privées et n'incluait pas le mort. Observation des payloads avant parsing pour loup, Villageois et mort, canaries en mémoire, contrôle final cumulé après fermeture/revanche, scan des rapports/logs et refus d'émettre `passed` si une sortie contient un marqueur privé. L'invitation temporaire est `0600` dans un dossier `0700`, jamais en arguments/logs/rapport. Commits `14f99d4`, `824c1dd`.

**[Règle 2 — intégrité de preuve, tâche 2]** Copier un SHA depuis un manifest sans vérifier le binaire lancé aurait permis une preuve liée au mauvais Player. Le probe vérifie les fichiers et archives avant exécution, et son auto-test couvre le rejet d'altération. Commit `824c1dd`.

**[Règle 1 — retour chat, tâche 2]** Un texte invalide de moins de 240 caractères affichait à tort « Raccourcissez ». La validation distingue désormais longueur et caractères interdits tout en gardant le brouillon ; régression `GameChatNetworkTests` 9/9. Commit `824c1dd`.

## Limites et risques restants

- La recette est locale sur deux Players macOS graphiques et des sockets QA ; elle ne simule pas six ou douze personnes, Windows exécuté, LAN/Internet/NAT réel, microphone ou validation esthétique du créateur. Voir `03-HUMAN-UAT.md` pour les gestes et systèmes à éprouver.
- L'horloge et le hasard du parcours Player sont injectés à l'initialisation QA et déclarés ; le test court de l'horloge/CSPRNG de production n'est pas une partie de 180 secondes jouée par humains.
- Le hook opt-in d'observation des payloads et les fichiers temporaires de preuve ajoutent une surface de données locale. Ils sont absents du parcours normal, en mémoire seulement pour les secrets, avec sorties allowlist et suppression en `finally` ; une revue de sécurité de phase reste distincte.
- Le contraste cible du contrat UI et la lisibilité physique à 12 personnes demandent encore une mesure/recette sur machines cibles. Les captures sont une preuve de rendu, pas un accord artistique.

## Menaces et stubs

| Marqueur | Fichier | Surface et garde |
|---|---|---|
| `threat_flag: diagnostic-frame-observer` | `TlsTransport.cs`, `GameEvidence.cs` | Hook QA sur les octets déchiffrés, jamais écrit en sortie ; activé explicitement au lancement QA, contrôle en mémoire. |
| `threat_flag: qa-private-files` | `game_probe.py` | Invitation temporaire locale et captures ; dossier/fichier privés, masque pré-capture, allowlist, suppression systématique. |

Recherche de stubs dans les fichiers créés/modifiés : aucun placeholder ou donnée vide alimentant l'interface finale pour le périmètre de ce plan. Les rôles et services des phases ultérieures sont volontairement absents et refusés, pas des stubs de phase 3.

## Suite

Le code de phase 3 est exécuté à **6/6 plans**, mais la revue globale du root et les essais humains restent à conclure. La phase 2 demeure `human_needed`, la phase 1 à 3/6, et aucune phase entière n'est déclarée validée (`completed_phases: 0`). Les sept plans de phase 4 sont planifiés et contrôlés, **pas exécutés** ; leur remapping de preuve peut partir de ces interfaces une fois la revue de phase 3 close.

## Self-Check: PASSED

Les fichiers `GameFullNetworkTests.cs`, `GameEvidence.cs`, `game_probe.py`, `docs/DEMO-PARTIE.md` et ce résumé existent ; les cinq commits source cités existent dans Git ; les XML, manifest, builds et cinq `result.json` cités existent. Vérification effectuée avant la mise à jour de STATE/ROADMAP/REQUIREMENTS.
