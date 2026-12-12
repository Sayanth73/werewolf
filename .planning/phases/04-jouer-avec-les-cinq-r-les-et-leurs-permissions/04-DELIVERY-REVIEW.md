---
phase: 04
plan: "07"
status: verified_locally
source: 38856ba
reviewer: root
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Revue de livraison — cinq rôles

Référence relue : `docs/REFERENCE-LOUPGAROU.md`, chapitre01 §§2–5 (cycle, morts atomiques, votes, succession, victoire), chapitre02 fiches Voyante/Sorcière/Petite Fille, chapitre03 §2 (vote loup), chapitre04 §§1–6 et8 (audiences et absence d’indices sonores). Les adaptations sont identifiées dans04-CONTEXT. La décision du créateur sur la Sorcière prévaut : Vie/Mort puis premier clic de scène, aucune confirmation supplémentaire.

## Portée et méthode

Cette revue est celle de l’orchestrateur. La tentative de lancer la revue GSD déléguée, puis de réutiliser un agent, a échoué avec `agent thread limit reached`. Elle n’est pas présentée comme une revue indépendante réussie et aucun rapport d’agent fictif n’est créé. Les revues déjà livrées de composition, Voyante, Sorcière, Murmures, présentation et confidentialité sont conservées ; cette passe consolide leurs constats corrigés et contrôle les raccords de livraison.

Lecture ciblée des chemins `GameRules` → `GameProjection` → `LobbySession`/wire → `LobbyMenu`/`SceneVoteInteraction`/`LobbyScenePresenter`, de `GameChat`/`GameChatWire`, puis des nouveaux parcours `GameFullNetworkTests` et `GameEvidence`/`game_probe.py`. La revue suit les permissions réellement utilisées, pas seulement l’existence de fichiers. Apple Design a été relu : action directe, réponse immédiate, transition interruptible, focus et texte agrandi. L’inspection des captures finales est consignée après les probes.

## Constats de cette passe

| ID | Observation | Correction / vérification |
|---|---|---|
| D01 | La fixture Draw mesurait la parité seulement pendant le vote diurne, alors que son dernier duo apparaît après ce vote. | Assertion de parité sur chaque vue publique convergée ; aucune règle modifiée. Test Draw TLS vert. |
| D02 | Le reset de fixture ne vérifiait que l’absence de victime, pas les deux ressources restaurées. | Assertion explicite Vie et Mort disponibles après nouveau GameId. Tests cinq rôles6/12 verts. |
| D03 | Deux nouvelles attentes d’admission hôte étaient non bornées. | Échéance12s et assertion de terminaison avant suite. |
| D04 | Le compteur de rôles côté hôte QA incluait à tort la Petite Fille du second Player parmi ses sessions locales. | Hôte+QA contrôlés séparément ; second Player prouve son propre rôle et ses permissions. |
| D05 | Le premier indicateur de reset invité déduisait à tort la revanche de la fermeture de l’hôte. | Observation réelle de `GameViewChanged(null)` puis nouveau GameId sans état privé ; accusé de la sonde invitée avant départ hôte. |
| D06 | La comparaison des Players portait surtout sur GameId et verdict. | Empreinte identique des sièges publics, morts, rôles révélés et verdict dans les deux rapports ; self-test refuse deux empreintes différentes. |
| D07 | Les attentes de succès QA pouvaient lire le dernier ACK au lieu de celui de l’intention courante. | CommandId attendu pour consultation et potion ; aucun accès administratif TLS ajouté. |
| D08 | Les captures salon précédaient le choix du preset cinq rôles. | Captures dédiées après projection de la composition, à100/150 et125/contraste en audit ; cadrage960 corrigé séparément en D11. |
| D09 | Après consultation, le titre de fin restait « Votre consultation » au lieu de « Résultat ». | `ad0cea4` exclut Result du titre de consultation ; LobbyMenu10/10 et captures finales du verdict vérifient le libellé. |
| D10 | Le scénario QA pouvait envoyer le texte loup avant réception de ChatAccess, ou avancer son horloge avant réception de son propre bulletin. | `1ddbb78` attend ces projections réelles ; les parties finales six/douze passent. Aucun changement du moteur de jeu. |
| D11 | À960×540, les captures nommées composition cadraient les présences en haut du salon. | Correction38856ba : scroll réel avant chaque PNG et garde du viewport sur la ligne et les deux boutons. Deux Players six/douze à960×540 passent ; root et vérificateur indépendant inspectent les cinq rangées100/150. Gap clos, avis humain toujours ouvert. |

D01–D03 sont dans `dceffae`, D04–D08 dans `9483255`. Ce sont des corrections de fixtures et de preuves, pas huit défauts du jeu. Aucun faux RED métier revendiqué : les dix parcours TLS passent en caractérisation. Le correctif de production ACK périmé vient de04-06 et possède son vrai RED/GREEN dans04-PRIVACY-REVIEW.

## Contrôles de production consolidés

- Les commandes de pouvoir vérifient acteur lié à la connexion, phase, partie, tour, échéance et cible avant consommation. La Sorcière utilise au plus une potion par nuit ; passer ferme son tour sans consommation. L’aube traite les victimes avant la victoire.
- La projection donne la consultation à sa seule Voyante, ressources/victime à sa seule Sorcière, avatars et regards aux audiences autorisées. Les raisons internes poison/loups deviennent la même cause publique `Night`.
- Murmures possède un format distinct sans auteur réel ; aliases tirés indépendamment des sièges, bornés à11. Les permissions et les écritures différées révoquent l’accès à la fin du tour, à la mort et au reset.
- Le ciblage local lit uniquement la vue personnelle ; garde de menu, geste de choix consommé jusqu’au relâchement et retrait immédiat des labels lors d’une révocation. Aucun nouveau son public ou animation de bras ne traduit un choix secret.
- Le pilote QA reste local et opt-in. Les sessions auxiliaires emploient les commandes de production ; aucune commande administrative distante ni second moteur. Les images sont expurgées dans le rendu avant écriture.

## Campagne finale à ce stade

Source `9483255` : EditMode **107/107** (`20260926T184437Z-0d80e43f`) et PlayMode **103/103** (`20260926T184533Z-16974d64`), zéro échec ou test ignoré. XML lus par root. Self-test du runner vert. Mac arm64 et Windows x64 construits dans `artifacts/builds/20260926T184816Z-bf59adcd` et vérifiés par `build.py --verify-artifacts` ; source Unity identique avant/après construction, empreinte dans `source-provenance.json`.

Après la campagne complète, le seul correctif de production est le titre `ad0cea4`, contrôlé par LobbyMenu10/10 (`20260926T185420Z-1d4f6c03`). `1ddbb78` ne modifie que les attentes du pilote QA. Le build Mac/Windows `20260926T190050Z-4c47fa9c` est vérifié ; les quinze sondes `20260926T190511Z-eebd584e` passent sur ce Player Mac. Les compléments cinq rôles6/12 à960×540 passent dans `20260926T190426Z-a52e51b5` et `20260926T190831Z-ecba7233`.

Root inspecte les vrais rendus100/150 : choix Vie/Mort, ciblage, consultation, compteurs, Murmures et verdict. Le titre de résultat corrigé est visible. La navigation fixe, le focus, les surfaces, le défilement et les tailles héritent de la refonte Apple Design ; à150%, les panneaux longs défilent sans réduire la police. La revue indépendante de fin de phase a finalement pu être lancée : `04-VERIFICATION.md` vérifie5/5 critères puis clôt D11 après les nouvelles captures. Cela ne transforme pas rétroactivement la revue de code root en revue indépendante.

Les essais humains restent dans04-HUMAN-UAT. Deux Players+sockets QA ne sont pas6/12 personnes ; Windows est compilé, pas exécuté, Internet et microphones non testés. Aucun accord esthétique présumé.


## Clôture ciblée D11

Paquets finaux38856ba : `artifacts/builds/20260926T192211Z-59a9fb89`, verify-artifacts PASS. Les seuls changements depuis1ddbb78 sont dans `GameEvidence.cs`. Les scénarios impactés cinq rôles six/douze sont rejoués à960×540 dans `192331Z-40ef52ff` et `192353Z-57519d9e` : PASS46/46images. Les cinq compteurs et boutons sont maintenant cadrés et inspectés à100/150 ; l’invitation est masquée. La vérification indépendante a contrôlé huit PNG et clôt le gap de preuve. Aucun constat technique ouvert ; cinq recettes humaines restent pending.
