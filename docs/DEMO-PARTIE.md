> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Démo de partie privée — Villageois et Loups-Garous

Cette démo permet à 6 à 12 participants de jouer une partie privée complète avec le preset de phase 3. Deux vrais Players macOS ont été exécutés sur le même build final ; les autres places de la recette automatisée étaient tenues par des sessions TLS de QA, et non par des personnes ou des Players graphiques. La version Windows a été construite et vérifiée comme artefact, sans exécution sur Windows. La recette humaine Mac/Windows, le réseau distant et l'avis esthétique du créateur restent ouverts.

## Lancer une partie

Sur macOS, ouvrir `artifacts/builds/20260926T115144Z-42f8238e/macos/WerewolfPhase01.app`. Sur Windows x64, le paquet à essayer est `artifacts/builds/20260926T115144Z-42f8238e/windows/WerewolfPhase01.zip` ; extraire son contenu puis lancer `WerewolfPhase01.exe` sur le PC de test. L'hôte choisit « Créer un salon », un nom, l'adresse annoncée joignable par ses invités et le port TCP. Il transmet lui-même l'invitation privée affichée dans le salon. Chaque invité choisit « Rejoindre un salon », saisit son nom et colle cette invitation. Le salon affiche les présences et la composition ; seul l'hôte peut lancer à 6–12 connectés. Le treizième participant est refusé.

Le preset attribue **2 Loups-Garous à 6–8 joueurs**, **3 à 9–12**, les autres étant Villageois. Les places et les rôles sont mélangés séparément et figés pour la partie. La carte personnelle peut être consultée et refermée ; chaque joueur ne reçoit que sa carte et les connaissances permises par son rôle. Les loups connaissent leurs partenaires. Voyante, Sorcière et Petite Fille, composition libre à cinq types et vocal relèvent des phases 4 et 5.

La partie commence par une première nuit, puis enchaîne tour des loups, aube, élection du Capitaine lorsqu'elle est requise et vote du village. Les délais et votes sont décidés par l'hôte autoritaire ; le chronomètre client n'est qu'un affichage. Les loups discutent dans leur canal et votent une cible admissible. Un vivant peut choisir, changer ou annuler son vote en rechoisissant la même cible. Le Capitaine a une voix ordinaire ; il départage une égalité d'élimination et désigne un successeur selon le tour prévu. Une abstention complète n'élimine personne et ne crée pas de victoire. La parité numérique des camps ne termine pas la partie à elle seule. L'issue affiche le camp gagnant, les gagnants y compris ceux déjà morts, les survivants et les rôles révélés.

Les canaux « Commun », « Morts » et « Loups » n'apparaissent que selon les droits du destinataire ; un champ en lecture seule est explicite. Les messages sont limités à 240 caractères et au débit autorisé. La saisie conserve son brouillon après un refus et n'oriente pas la caméra. Les votes et messages ne deviennent confirmés qu'après réponse autoritaire. La vue reste assise ; Échap ouvre ou ferme le panneau supérieur, le clavier parcourt les commandes avec Tab puis Entrée/Espace. Après résultat, l'hôte peut « Retourner au salon » pour une revanche avec les connectés ; un invité peut quitter. Une perte de l'hôte avant verdict interrompt sans gagnant, tandis qu'un verdict déjà reçu reste consultable après sa fermeture.

L'invitation WW2 contient l'adresse et le port annoncés ainsi que l'empreinte du certificat TLS éphémère du salon ; le protocole de jeu courant est 6. L'invité doit réellement pouvoir joindre l'adresse et le port TCP de l'hôte. Il n'y a ni annuaire, relais, traversée automatique de NAT/CGNAT ni service cloud. Une invitation recréée remplace l'ancienne. Ne partagez l'invitation qu'avec les personnes voulues : elle donne accès au salon. Aucun micro n'a été ouvert ou capturé pendant la recette ci-dessous.

## Build final et preuves exécutées

| Élément | Preuve locale du 26 septembre 2026 |
|---|---|
| Build final | `artifacts/builds/20260926T115144Z-42f8238e/` ; `build-report.json` Mac et Windows réussis ; `python3 tools/unity/build.py --verify-artifacts artifacts/builds/20260926T115144Z-42f8238e` réussi. |
| Archive Mac | `macos/WerewolfPhase01.tar.gz` ; SHA-256 `b476c997440ee6b67b438e1e098303951f8761268e0b93ee9035462107f0dc56`. |
| Archive Windows | `windows/WerewolfPhase01.zip` ; SHA-256 `c2812525cb50d0342516b44930f708c6a85af39c711e6ab36e4185e3013b5ecf`. Compilation et intégrité seulement. |
| EditMode complet | 56/56, XML `artifacts/tests/20260926T114606Z-48fe8d7b/results.xml`. |
| PlayMode complet | 69/69, XML `artifacts/tests/20260926T114618Z-2f1d43fc/results.xml`. |
| Régressions après dernier correctif ciblé | `GameFullNetworkTests` 4/4, XML `artifacts/tests/20260926T114811Z-0fb443eb/results.xml` ; `GameChatNetworkTests` 9/9, XML `artifacts/tests/20260926T115058Z-e0ba064a/results.xml` ; auto-test du probe réussi. Les suites complètes précèdent ce seul correctif de preuve et de retour d'erreur. |
| Players finaux | `artifacts/game/20260926T115228Z-6e7ecb10/` : cinq `result.json` PASS, deux PIDs de Players Mac distincts par scénario, même empreinte Mac ci-dessus, vraies connexions TLS. Six = 2 Players + 4 sessions QA ; douze = 2 Players + 10 sessions QA, puis un treizième refusé. |

Reproduire le parcours local sur **ce** build avec `python3 tools/unity/game_probe.py --self-test`, puis `python3 tools/unity/game_probe.py --build-dir artifacts/builds/20260926T115144Z-42f8238e/macos --scenario all`. Le pilote vérifie d'abord les empreintes du manifest et du binaire exécuté. Les scénarios `six`, `twelve`, `permissions`, `ui` et `host-loss` ont tous `passed: true`. L'horloge monotone décalée et la source aléatoire déterministe sont **injectées explicitement au démarrage QA** pour accélérer et reproduire la partie ; elles utilisent les commandes et les règles du moteur de production, sans protocole réseau d'administration. Un test PlayMode séparé exerce brièvement l'horloge monotone et la source cryptographique de production.

Dans les JSON, les booléens `privateBytesCorrect`/`deadBytesAbsent` sont vrais pour `permissions`, où les trois audiences et canaries sont réellement instrumentés. Les valeurs `false` dans `six`, `twelve`, `ui` et `host-loss` signifient **contrôle non exercé dans ce scénario**, pas une assertion de fuite ou une preuve de confidentialité. De même `successionObserved` et `chatReadOnlyObserved` ne sont attendus que dans `ui`. Les octets reçus par loup, Villageois et mort sont examinés en mémoire avant parsing, y compris vues et chats ; aucun payload privé n'est enregistré. Les canaries sont contrôlés cumulativement après fermeture et revanche. Les invitations QA résident temporairement dans un dossier privé `0700`, fichier `0600`, puis sont supprimées. Un masque opaque est posé sur la carte **avant** chaque capture. Le scan des rapports/logs/fichiers détecte des chaînes connues ; le scan des octets d'un PNG ne peut pas lire le texte raster, raison pour laquelle les captures réelles ont aussi été examinées visuellement. Une première capture exploratoire dont le masque était insuffisant a été rejetée et ses artefacts supprimés ; elle ne fait partie d'aucune preuve finale.

Les captures à 100 et 150 % viennent des vrais Players du build final : [carte masquée](../artifacts/game/20260926T115228Z-6e7ecb10/six/host-captures/carte-masquee-150.png), [sommeil](../artifacts/game/20260926T115228Z-6e7ecb10/six/host-captures/sommeil-150.png), [vote à 100 %](../artifacts/game/20260926T115228Z-6e7ecb10/six/host-captures/vote-100.png), [vote à 150 % avec contraste renforcé et mouvement réduit](../artifacts/game/20260926T115228Z-6e7ecb10/six/host-captures/vote-150-contraste-mouvement-reduit.png), [douze présents, haut](../artifacts/game/20260926T115228Z-6e7ecb10/twelve/host-captures/salon-100.png) et [bas du défilement](../artifacts/game/20260926T115228Z-6e7ecb10/twelve/host-captures/salon-12-bas-100.png), [succession](../artifacts/game/20260926T115228Z-6e7ecb10/ui/host-captures/succession-150.png), [chat en lecture seule](../artifacts/game/20260926T115228Z-6e7ecb10/ui/host-captures/chat-lecture-seule-150.png), [résultat à 100 %](../artifacts/game/20260926T115228Z-6e7ecb10/six/host-captures/resultat-100.png), [résultat à 150 %](../artifacts/game/20260926T115228Z-6e7ecb10/six/host-captures/resultat-150.png) et [hôte perdu](../artifacts/game/20260926T115228Z-6e7ecb10/host-loss/guest-captures/interruption-150.png). Les deux captures de résultat portent bien deux échelles effectives distinctes. Leur examen montre l'issue et la sortie accessibles en haut, des cibles de vote neutres avant sélection, ainsi que le lancement visible sans parcourir tout le salon. La navigation clavier/souris physique à 6–12 personnes, le contraste mesuré sur diverses machines et l'avis esthétique du créateur ne sont pas établis par ces images.

## Traçabilité des 16 exigences de phase 3

Les lignes ci-dessous décrivent la **preuve technique locale** ; les coches de `REQUIREMENTS.md` ne valent pas recette humaine. Les tests de plans antérieurs restent la référence pour les détails unitaires, et le parcours 03-06 valide leur raccord réseau réel.

| Exigence | Preuve pertinente | Limite |
|---|---|---|
| LOBBY-06 | `GameFullNetworkTests` ; `six`/`twelve` et captures salon ; refus treizième. | Deux Players graphiques, autres sessions QA. |
| GAME-01 | `GameStartNetworkTests` et `GameFullNetworkTests` ; cartes masquées des deux Players. | Carte masquée sur preuve publique. |
| GAME-02 | `GameNightNetworkTests`, `GameDayNetworkTests`, parcours `six`/`twelve` jusqu'au verdict. | Horloge accélérée QA pour parcours Player. |
| GAME-03 | `GameNightTests`, `GameDayVoteTests`, `GameFullNetworkTests` : échéances et plusieurs cycles d'abstention. | Pas d'attente nominale de 180 s dans chaque Player. |
| GAME-04 | `GameNightTests`, `GameEndTests`, `GameFullNetworkTests` : aube et décès unique. | Rôles à pouvoirs futurs hors de ce preset. |
| VOTE-01 | `GameDayVoteTests`, `GameFullNetworkTests` et captures vote 100/150. | Clic QA piloté, geste humain à confirmer. |
| VOTE-02 | `GameDayVoteTests`, `GameDayNetworkTests`, parcours Player `ui`. | Aucun double poids de voix. |
| VOTE-03 | `GameEndTests`, `GameEndNetworkTests`, capture `ui/succession-150.png`. | Contrôle humain des gestes ouvert. |
| VOTE-04 | `GameDayVoteTests`, `GameFullNetworkTests` : zéro voix, égalités, expiration. | Scénarios adversariaux surtout tests déterministes. |
| END-01 | `GameEndTests`, `GameFullNetworkTests` : Village et Loups ; parité non terminale et abstention répétée. | Parcours Player final montre Village ; victoire Loups prouvée par PlayMode TLS. |
| END-02 | `GameEndNetworkTests`, `GameFullNetworkTests`, captures résultat 100/150 et fermeture hôte après verdict. | Lecture humaine de la liste complète ouverte. |
| ROLE-01 | `GameStartNetworkTests`, `GameFullNetworkTests` et droits de vote/chat. | Aucun pouvoir Villageois individuel. |
| ROLE-02 | `GameNightNetworkTests`, `GameChatNetworkTests`, `permissions` : canary privé loup et vote. | Échanges QA synthétiques, sans humains. |
| TEXT-01 | `GameChatTests`, `GameChatNetworkTests`, `permissions`, capture lecture seule. | Pas de microphone ni vocal. |
| SECRET-01 | `GameProjectionTests`, `GameChatNetworkTests`, `GameFullNetworkTests` et `permissions` : octets loup/Villageois/mort avant parse, toute durée. | Le réseau local ne prouve pas Internet hostile ni toute analyse du trafic. |
| SECRET-03 | Tests réseau 03-01…05 et `GameFullNetworkTests` : commandes hors tour, doublons, départs, ancienne partie. | Adversariaux automatisés, pas un audit de sécurité exhaustif. |

## Décisions D-01 à D-07 et interface

| Décision | Preuve et portée |
|---|---|
| D-01 — Composition, départ | Presets 2/3 loups, mélange et admission dans `GameStartNetworkTests` ; 6/12 Players + TLS et treizième refusé dans `twelve/result.json`. |
| D-02 — Temps | `GameNightTests`/`GameDayVoteTests` et cycles abstention `GameFullNetworkTests` ; horloge QA déclarée, horloge production brièvement testée. |
| D-03 — Scrutins | `GameDayVoteTests`, `GameFullNetworkTests` et capture vote 150 % ; choix, égalité et départage restent autoritaires. |
| D-04 — Morts et fin | `GameEndTests`/`GameEndNetworkTests`, capture succession/résultat/interruption ; hôte fermé après verdict conserve le résultat. |
| D-05 — Texte et secrets | `GameChatNetworkTests`, `GameProjectionTests`, `permissions/result.json` ; octets de trois audiences, canaries en mémoire, lecture seule visible. |
| D-06 — UI et scène | Captures réelles 100/150, contraste renforcé et mouvement réduit ; panneaux de vote, salon et résultat corrigés selon [apple-design](/Users/sayanth/.agents/skills/apple-design/SKILL.md). Focus, saisie et accusés ont des tests UGUI/comportementaux ; l'essai physique reste dans la recette humaine. |
| D-07 — Vérification | XML neufs >0, deux PIDs Mac par scénario, quatre/dix sockets QA TLS, hashes et manifest vérifiés, captures inspectées ; limites Windows/Internet/humains conservées. |

La vérification globale de phase 3 et la recette humaine sont suivies séparément dans les documents de phase. La phase 1 demeure à 3/6 plans et la phase 2 en `human_needed`. Le PC Windows, un réseau LAN/Internet réel entre amis, les interactions physiques et le retour du créateur doivent encore être éprouvés ; cette démo locale ne clôt ni la phase 6 ni le jalon Steam.
