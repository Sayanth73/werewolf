---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
reviewed: 2026-09-26
depth: deep
base_commit: ea06087
files_reviewed: 12
files_reviewed_list:
  - Unity/Assets/Scripts/Game/GameState.cs
  - Unity/Assets/Scripts/Game/GameClock.cs
  - Unity/Assets/Scripts/Game/GameRules.cs
  - Unity/Assets/Scripts/Game/GameProjection.cs
  - Unity/Assets/Scripts/Multiplayer/GameWire.cs
  - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
  - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
  - Unity/Assets/Scripts/Multiplayer/GamePresenter.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyScenePresenter.cs
  - Unity/Assets/Tests/EditMode/GameStartTests.cs
  - Unity/Assets/Tests/PlayMode/GameStartNetworkTests.cs
findings:
  critical: 1
  warning: 1
  info: 0
  total: 2
status: issues_found
---

# Phase 03-01 : revue adversariale de la fondation

**Source examinée :** `ea06087` pour tous les constats de code. Le SUMMARY ultérieur `03-01-SUMMARY.md` et ses XML ont été consultés comme preuves déclarées ; aucun test, build ou lancement Unity indépendant n'a été exécuté pendant cette revue. Le correctif ultérieur `9f22f3e` ne touche qu'au libellé public de phase selon le SUMMARY et n'est pas inclus dans les lignes citées.

## Narrative Findings (AI reviewer)

### CR-01 — Lancement possible avec un participant déjà parti

**Classification : BLOCKER**

**Fichiers :** `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:72-82`, `:382-418`, `:420-430` ; `Unity/Assets/Scripts/Game/GameRules.cs:122-130`.

**Scénario :** le salon affiche six joueurs. Un invité envoie `Leave` ou coupe son socket ; `ReadMember` termine et place `Remove(member)` dans la file, mais l'hôte clique « Lancer » avant le prochain `Pump`. `TryStartGame` lit directement `PublicSnapshot.Players`, encore à six, et `ValidRoster` vérifie les IDs, sièges et noms sans vérifier la connexion effective. La partie est donc attribuée à six sièges alors qu'il n'y a plus que cinq participants ; le départ n'est appliqué qu'au `Pump` suivant. Les tests réseau lancent seulement après les admissions et ne couvrent pas cette intercalation.

**Correction :** avant de figer le roster, traiter les départs déjà reçus puis reconstruire la liste depuis les membres dont le pair est encore actif ; sérialiser ce contrôle avec l'admission et le lancement sur le fil d'autorité. Ajouter un test qui retient `Pump` après réception du départ, tente le lancement, puis vérifie le refus à cinq participants.

### WR-01 — `VersionMismatch` n'est pas renvoyé aux vrais clients de version 1

**Classification : WARNING**

**Fichiers :** `Unity/Assets/Scripts/Multiplayer/TlsTransport.cs:70-85`, `Unity/Assets/Scripts/Multiplayer/LobbySession.cs:313-354`, `:161-198`, `Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs:131-134`.

**Scénario :** une invitation `WW1` émise pour ce salon est ouverte par une ancienne version du jeu. Sa trame `Hello` porte l'enveloppe protocole 1. Le serveur version 2 la rejette dans `TlsPeer.ReceiveAsync` à la ligne 78 et ferme le socket dans `AcceptPeer`, avant que `Admit` puisse comparer `version` et envoyer `LobbyError.VersionMismatch`. L'ancien client voit une fermeture de connexion ; réciproquement, un nouveau client vers un hôte version 1 voit `HostClosed` ou `Unreachable`. Le diagnostic promis dans le plan et le SUMMARY n'est donc pas assuré par le chemin normal.

**Correction :** distinguer explicitement l'erreur de version dès la lecture de l'enveloppe de bienvenue, avec une réponse de rejet compatible avec l'ancienne trame ou un marqueur de version dans l'invitation permettant au client de refuser localement avant TLS. Tester une vraie trame version 1 face au serveur version 2, puis l'erreur présentée par le client.

## Couverture et limites des preuves

Les XML référencés par le SUMMARY indiquent 15/15 tests EditMode (`20260926T064012Z-9b3e6aa5`), 4/4 réseau PlayMode (`20260926T064304Z-bb560341`) et 10/10 menu (`20260926T063819Z-da885e6a`). Les cas existants couvrent l'identité issue du pair TLS, l'hôte seul, les presets et sièges sans remise, les vues privées, le rejeu, une révision privée sans émission tierce et le regard retenu dans le writer pendant l'entrée en nuit. Ils ne reproduisent pas les deux scénarios ci-dessus. Aucune conclusion n'est tirée sur les cycles, votes, chats ou résultats réservés aux plans 03-02 à 03-06, ni sur les essais humains Windows/Internet encore ouverts.

_Reviewer : Codex (gsd-code-reviewer). Revue de sources et preuves existantes uniquement._
