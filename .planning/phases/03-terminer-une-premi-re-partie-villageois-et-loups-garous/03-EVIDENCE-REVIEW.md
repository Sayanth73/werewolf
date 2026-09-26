---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
reviewed: 2026-09-26T11:48:07Z
re_reviewed: 2026-09-26T11:52:20Z
depth: standard
source_commit: 824c1dd
initial_source_commit: 100b519
diff_base: 6378a69
files_reviewed: 7
files_reviewed_list:
  - Unity/Assets/Scripts/Multiplayer/GameEvidence.cs
  - Unity/Assets/Scripts/Multiplayer/MultiplayerBootstrap.cs
  - Unity/Assets/Tests/PlayMode/GameFullNetworkTests.cs
  - tools/unity/game_probe.py
  - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
  - Unity/Assets/Scripts/Multiplayer/GamePresenter.cs
  - Unity/Assets/Scripts/Multiplayer/GameChatPanel.cs
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
status: clean
---

# Phase 03-06 : revue des preuves de partie

**Portée :** première revue figée à `100b519`, puis relecture ciblée des correctifs `14f99d4` et `824c1dd`, contre la base de production `6378a69`. La revue porte sur le pilote Player, le test réseau complet et les corrections d’interface du plan 06. Les constats fermés des revues Foundation, Night, Day, Lifecycle et Chat ne sont pas rouverts. Lecture statique et inspection ciblée des captures Player fournies ; aucun test Unity ni Player lancé par cette revue. Le frontmatter compte les constats encore ouverts au dernier snapshot : **zéro**. Les essais humains, le runtime Windows et Internet restent distincts.

## Narrative Findings (AI reviewer)

### CR-01 — BLOCKER corrigé : la preuve Player de confidentialité pouvait passer malgré une fuite tardive ou hors ChatPage

**Fichiers :** `Unity/Assets/Scripts/Multiplayer/GameEvidence.cs:119-124`, `Unity/Assets/Scripts/Multiplayer/GameEvidence.cs:185-195`, `Unity/Assets/Scripts/Multiplayer/GameEvidence.cs:285-288`, `Unity/Assets/Scripts/Multiplayer/GameEvidence.cs:314-317`, `tools/unity/game_probe.py:129-143`

**Problème :** le scénario `permissions` ne conserve que les payloads `ChatPage` de sockets QA et vérifie une fois le canary chez un loup et un villageois, dès que le loup autorisé a reçu le message. Le booléen de l’invité est figé dès `Result`, avant la fermeture du socket. Une trame privée interdite livrée ensuite, une fuite dans un autre type de trame ou vers une audience morte ne ferait donc pas échouer ce scénario, alors que `result.json` pourrait indiquer `passed: true`. Le runner ne cherche dans les rapports/logs que l’invitation, pas le message privé. Le test `GameFullNetworkTests` vérifie déjà le loup mort **en mémoire** ; cette lacune concerne la preuve Player et son contrôle de bout en bout, sans invalider ce test réseau.

**Correction :** observer tous les payloads reçus avant parsing pendant toute la session, établir les trois audiences loup/villageois/mort dans le scénario Player, puis n’acter les assertions qu’après les dernières trames et la fermeture. Faire échouer le runner si le canary apparaît dans un rapport ou un log non autorisé. Pour les PNG, masquer les surfaces secrètes **avant** `ScreenCapture` et inspecter les captures pertinentes ; une recherche de bytes dans un PNG compressé ne prouverait pas l’absence de texte visible.

**Statut à `824c1dd` : FERMÉ.** `14f99d4` observe désormais tous les types de payload, ajoute le canary après mort et vérifie trois audiences. `824c1dd` réévalue les buffers hôte après résultat, rematch et fermeture, ainsi que le flag invité après fermeture. Le runner scanne les valeurs privées dans les rapports et logs ; la carte est masquée avant capture, et les PNG inspectés demeurent une preuve visuelle séparée du scan lexical. Une nouvelle exécution Player du build final reste à fournir pour confirmer le chemin complet de ces correctifs.

### WR-01 — WARNING corrigé : un message court interdit recevait une consigne de longueur erronée

**Fichiers :** `Unity/Assets/Scripts/Multiplayer/GameChatPanel.cs:45-46`, `Unity/Assets/Scripts/Multiplayer/GameChatPanel.cs:74-75`

**Problème :** `GameChat.TryNormalizeText` refuse aussi les messages blancs, `A&B`, les contrôles et certains caractères Unicode (`GameChat.cs:102-115`). La nouvelle interface répond dans tous ces cas « Raccourcissez votre message à 240 caractères ». Un joueur qui saisit `A&B` ne peut pas corriger son message en suivant ce retour. Cette modification contredit l’objectif de retour utile et immédiat de l’interface.

**Correction :** retourner une raison de validation distincte ou employer un libellé exact pour tous les échecs, par exemple « Vérifiez le texte : 1 à 240 caractères, sans caractères interdits ».

**Statut à `824c1dd` : FERMÉ.** Le panel distingue le dépassement de 240 caractères et les autres refus, avec un libellé couvrant les caractères interdits. Le XML ChatNetwork fourni à `artifacts/tests/20260926T115058Z-e0ba064a/results.xml` indique 9/9, sans valoir test visuel indépendant.

### WR-02 — WARNING corrigé : le hash du paquet rapporté n’était pas lié au Player lancé

**Fichier :** `tools/unity/game_probe.py:169-174` et `tools/unity/game_probe.py:145-150`

**Problème :** `--build-dir` lit `archiveSha256` du manifeste puis lance l’exécutable du répertoire, sans recalculer le hash de l’archive ni les hashes `manifest.files`. Si le répertoire contient un Player remplacé après génération du manifeste, le scénario peut réussir et publier le hash d’un paquet différent de celui exécuté. `build.py --verify` possède déjà la vérification, mais elle n’est pas appelée par ce runner autonome.

**Correction :** vérifier le manifeste et les fichiers exécutés avant de lancer les Players, en réutilisant la logique de `build.py --verify` ou une validation équivalente ; refuser tout écart avant d’écrire `result.json`.

**Statut à `824c1dd` : FERMÉ.** `verify_manifest` calcule le hash de l’archive et de chaque fichier déclaré, exige la présence du Player exécuté dans le manifeste et vérifie les chemins avant lancement. Le self-test altère l’exécutable et vérifie le refus. La preuve d’un nouveau build Player reste une étape distincte.

La suite PlayMode fournie pour `GameFullNetworkTests` indique 4/4 à `artifacts/tests/20260926T114452Z-c9d9475f` sur le snapshot antérieur aux derniers correctifs QA. Les captures locales montrent des panneaux de vote et de succession à 150 %, ainsi que la carte masquée avant écriture. Ces éléments ne remplacent ni une revue esthétique humaine, ni un lancement Windows, ni un trajet réseau distant.

_Reviewer : Codex (gsd-code-reviewer) ; aucun fichier source modifié._
