---
phase: 02-r-unir-ses-amis-dans-un-salon-priv
plan: "03"
subsystem: multiplayer-scene
tags: [unity, tls, seating, gaze, macos, windows, qa]
requires:
  - phase: 02-01
    provides: Session TCP/TLS privée et présences autoritaires
  - phase: 02-02
    provides: Menus de salon et cycle de vie Player
provides:
  - Association stable des identités réseau aux sièges et à la caméra locale
  - Regard distant tête/cou à 10 Hz via socket TLS et interpolation bornée
  - Preuves locales à deux Players, charge de douze sockets QA et paquets Mac/Windows
affects: [phase-03, phase-04, multiplayer, scene]
tech-stack:
  added: []
  patterns: [projection de snapshot par révision, identité de regard attribuée par l'hôte, interpolation au temps monotone]
key-files:
  created: [Unity/Assets/Scripts/Multiplayer/LobbyScenePresenter.cs, Unity/Assets/Tests/PlayMode/NetworkSeatsTests.cs, Unity/Assets/Tests/PlayMode/NetworkGazeTests.cs, docs/DEMO-MULTIJOUEUR.md]
  modified: [Unity/Assets/Scripts/Seating/SeatRing.cs, Unity/Assets/Scripts/Camera/ExternalGaze.cs, Unity/Assets/Scripts/Multiplayer/LobbySession.cs, Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs, Unity/Assets/Scripts/Multiplayer/MultiplayerBootstrap.cs, Unity/Assets/Scripts/Multiplayer/MultiplayerEvidence.cs, Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, tools/unity/multiplayer_probe.py]
key-decisions:
  - "Les présences révisées reconstruisent atomiquement le cercle ; les paquets regard n'affectent que les os de l'identité ciblée."
  - "La recette oriente SeatedView puis laisse son échantillonnage normal à 10 Hz envoyer le regard ; une injection TrySendGaze isolée serait écrasée par cet échantillonnage."
  - "L'interpolation utilise Time.realtimeSinceStartupAsDouble avec un pas plafonné à 0,25 s pour les Players occultés."
requirements-completed: [LOBBY-01, LOBBY-02, LOBBY-03, LOBBY-04, SCENE-04]
duration: 42min
completed: 2026-09-26
---

# Phase 02 Plan 03 : présences, sièges et regards réseau

**Deux Players Mac retrouvent les mêmes identités aux mêmes sièges ; l'invité observe depuis sa propre place et voit l'hôte tourner réellement tête et cou à gauche puis à droite.**

## Réalisation

- `SeatRing` installe exactement un avatar par présence, conserve les bancs nécessaires aux effectifs 1–5, et associe le corps/caméra local au véritable `PlayerId`, y compris hors siège zéro. Le mode démo local de phase 1 reste disponible. Les changements de roster détachent puis réattachent le rig sans perdre le yaw/pitch ; le départ nettoie les anciens avatars.
- `LobbyScenePresenter` applique les snapshots révisés et les seuls regards de l'identité visée. `LobbySession` transporte les intentions à 10 Hz, dérive l'expéditeur de la connexion TLS, rejette les angles/séquences invalides et relaie des vues par destinataire admis. `ExternalGaze` anime les vrais os Neck/Head depuis leur pose de repos, sans accumulation.
- Le pilote QA produit les rapports et captures avec invitation masquée avant chaque capture de menu, fichier temporaire privé `0600` supprimé et scan des sorties contre la capacité connue. Les captures de scène utilisent deux Players, mesurent les angles après stabilisation et montrent aussi la caméra normale assise orientée vers l'hôte.

## Commits par tâche

| Tâche | Commits |
|---|---|
| 1 — sièges et caméra | `7633064` RED, `5379b2f` GREEN |
| 2 — regard sur TLS et os | `debc67f` RED, `eeec6ff` GREEN |
| 3 — preuves, corrections et notice | `d6111b7`, `2a0a918`, `9083710`, `5ce7f89`, `b2a043e` |

Les deux portes TDD RED étaient des échecs XML d'assertions comportementales, sans échec de compilation ; les suites sont devenues vertes après leur implémentation.

## Preuves exactes

- Tests complets avant les dernières corrections de revue : EditMode **7/7** dans `artifacts/tests/20260926T054533Z-edf9f920/results.xml` ; PlayMode **36/36** dans `artifacts/tests/20260926T054546Z-f190ff02/results.xml`. Après ces corrections : NetworkSeats **2/2** (`20260926T054918Z-ef90495d`), NetworkGaze **5/5** (`20260926T055253Z-8ddf4109`), LobbyMenu **7/7** (`20260926T054950Z-44bc41b9`), SeatRing **1/1** (`20260926T055013Z-34e93e9a`), tous sous `artifacts/tests/`. Les tests regard couvrent une vraie socket, la trame usurpée, la séquence rejouée et l'immobilité des vrais os du participant non ciblé.
- Build final `artifacts/builds/20260926T055025Z-be5f458b` : Mac et Windows x64 `BuildReport` **Succeeded**, zéro erreur, vérification des deux archives réussie. SHA-256 Mac `3cf72e8fbafb0daf5343d2d7a5f98defd8a5adfcaeb1a93ecc5b34edb588993f` ; Windows `301f6f8ef624bc9fd3f8d47a7a4f761696651b43b8d7d438ce5cb0396bade4fe`.
- Recette finale sur ce build : TLS `artifacts/multiplayer/20260926T055110Z-3538615b/result.json`, menu `artifacts/multiplayer/20260926T055114Z-5166556e/result.json`, scène `artifacts/multiplayer/20260926T055125Z-fd3aee61/result.json`, capacité `artifacts/multiplayer/20260926T055133Z-47b70180/result.json` : **tous PASS**. Le scénario scène compare la révision, les ID→sièges et positions des deux Players, le siège local non zéro, les angles −60°/+60°, départ/retour invité et fermeture hôte. Captures : `client-captures/scene-regard-gauche.png`, `scene-regard-droite.png` et `scene-vue-hote.png` dans ce même dossier ; avatar cadré et visible. Le scénario capacité observe six puis douze présences avec un Player hôte et onze sockets QA admises, puis refuse la douzième socket invitée (treizième participant). `multiplayer_probe.py --self-test` réussit.
- `docs/DEMO-MULTIJOUEUR.md` donne les commandes, l'usage du salon et les limites de ces mesures. La revue clavier native de 02-02 est dans `artifacts/multiplayer/20260926T050929Z-811b1d0e/root-native-keyboard.json`.

## Écarts et corrections bornées

- **[Règle 1 — bug]** Une nouvelle attribution de siège remettait la rotation locale du rig à zéro alors que `SeatedView.Yaw` restait inchangé ; `9083710` réapplique l'orientation et vérifie le quaternion réel de la caméra.
- **[Règle 1 — bug]** L'interpolation basée sur `deltaTime` progressait trop lentement lorsqu'un Player Mac était occulté. `2a0a918` utilise le temps monotone réel plafonné ; le regard QA passe exclusivement par `SeatedView` et le sampler normal, après constat qu'un envoi `TrySendGaze` isolé était écrasé au cycle suivant.
- **[Règle 2 — validation/sécurité]** Revue antérieure 02-01/02-02 : `d6111b7` refuse une adresse annoncée non spécifiée, multicast ou broadcast avant Host, borne visuellement l'aperçu d'invitation tout en gardant la copie complète, et évite que `InputField.characterLimit=24` tronque des pseudos Unicode pourtant valides. `9083710` préserve les hôtes IPv4 en `.255` valides sur certains masques.
- **[Règle 2 — preuve de frontière]** `2a0a918` ajoute le scan de capacité T-02-15 et des essais via socket de trame GazeView usurpée et de séquence rejouée. `5ce7f89` remplace l'assertion sur la racine de l'autre avatar par ses vrais os Head/Neck.

## Limites et suite

Le Player Windows est compilé mais n'a pas été exécuté sur Windows. Les recettes réseau ont lieu en loopback ; elles ne prouvent ni Internet/NAT/CGNAT ni douze humains avec machines et microphones. La faible cadence des Players occultés a été observée localement ; aucune performance à douze humains n'est promise. Les images ne valent pas approbation artistique du créateur. Une passe UI issue de l'audit indépendant reste prévue avant vérification de toute la phase 2 ; ce plan fonctionnel est terminé, la phase demeure en vérification. « Lancer la partie » est intentionnellement désactivé jusqu'à la phase 3.

## Contrôles de source

Le scan des fichiers modifiés n'a trouvé aucun stub empêchant le but du plan. Les champs vides d'initialisation du rapport QA et le bouton de partie désactivé sont intentionnels. Les surfaces de confiance introduites (regard TLS, identité de connexion, rapports/captures) sont celles du registre T-02-11…15 du plan ; aucun nouvel endpoint hors registre.

## Self-Check: PASSED

Fichiers de scène, tests, pilote et notice présents ; tous les commits ci-dessus existent ; les deux archives et leurs rapports ont été vérifiés ; les scénarios finaux sont passés. L'exigence SCENE-04 est couverte localement ; les essais humains et la revue complète de phase restent ouverts.
