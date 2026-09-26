---
phase: 02-r-unir-ses-amis-dans-un-salon-priv
plan: "02"
subsystem: multiplayer-ui
tags: [unity, ugui, tls, lobby, accessibility, macos, windows]
requires:
  - phase: 02-01
    provides: Session TLS et snapshots de présence autoritaires
provides:
  - Parcours Player normal créer, inviter, rejoindre, annuler, réessayer et fermer le salon
  - Salons de 6 à 12 places vérifiés par sockets réelles, rejet du treizième
  - Menus accessibles et captures Player expurgées sur deux tailles
affects: [02-03, scene-presence, phase-03]
tech-stack:
  added: []
  patterns: [Bootstrap sérialisé avec démarrage Player explicite, préférences UI locales isolées en QA, session autoritaire unique]
key-files:
  created: [Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs, Unity/Assets/Scripts/Multiplayer/LobbyUiPreferences.cs, Unity/Assets/Scripts/Multiplayer/MultiplayerEvidence.cs]
  modified: [Unity/Assets/Scripts/Multiplayer/LobbySession.cs, Unity/Assets/Scripts/Multiplayer/MultiplayerBootstrap.cs, Unity/Assets/Editor/Phase02Setup.cs, tools/unity/multiplayer_probe.py]
key-decisions:
  - "Une admission réussie ne consomme pas le quota d'échecs d'authentification par adresse, afin de permettre douze amis derrière un même NAT."
  - "Le Player hôte continue son Pump et ses connexions en arrière-plan quand le client prend le focus."
  - "Les préférences UI QA ont leur propre stockage ; les choix réels du joueur persistent sans être changés par les captures."
patterns-established:
  - "Les captures d'invitation sont masquées dans le rendu avant ScreenCapture, tandis que la session réelle garde sa capacité."
requirements-completed: [LOBBY-01, LOBBY-02, LOBBY-03, LOBBY-04]
duration: 38min
completed: 2026-09-26
---

# Phase 02 Plan 02: Menus du salon privé

**Un Player normal crée un salon TLS, partage son invitation par copie explicite et reçoit des amis avec présences autoritaires, erreurs récupérables et menus accessibles.**

## Performance

- **Durée :** environ 38 minutes
- **Tâches :** 3/3
- **Commits :** `1bcc4e7` (tests RED), `52d1375` (règles réseau), `c229eda` (menus), `e2e491e` (intégration, accessibilité et preuve Player)

## Livré

- Accueil, création et rejoindre, adresse/port avancés, attente annulable, salon, perte d'hôte, confirmation de fermeture et accessibilité dans Campfire. La présence provient du snapshot réseau, sans avatar de démonstration en multijoueur ; le feu reste dans la scène.
- Focus et défilement au clavier avec Tab, Maj+Tab, Entrée, Espace et Échap ; caméra suspendue tant que le menu possède le focus. Préférences locales 100/125/150 %, contraste renforcé et mouvement réduit. Le salon desktop a deux régions et un pied visible ; la petite fenêtre défile jusqu'aux dernières actions.
- Transport durci : 5 échecs d'authentification par adresse sur 30 secondes avec cache borné à 64, sans quota des admissions réussies ; 20 commandes/s par pair avec burst de 40 ; attente et événements bornés ; fermeture des pairs en attente, retrait fiable lors de saturation, générations et retries sûrs. IPv4 et IPv6 sont éprouvés en loopback. Les surnoms respectent aussi la borne wire de 96 octets UTF-8.
- Deux vrais Players Mac ont exercé invalide → correction, annulation → retry, rejoindre, présence commune, fermeture hôte et réouverture. Le pilote vérifie l'identité des deux processus et ne confond pas son `onClick` avec un essai de clavier physique.

## Vérification

- RED UI avant implémentation : `artifacts/tests/20260926T043329Z-39807627/results.xml` (assertion de parcours, pas échec de compilation).
- PlayMode complet : 27/27 dans `artifacts/tests/20260926T050258Z-dbb1a1d1/results.xml`. Après les derniers raffinements : `LobbyMenuTests` 5/5 (`artifacts/tests/20260926T050557Z-42ed085e/results.xml`), `LobbyCapacityTests` 5/5 (`artifacts/tests/20260926T045240Z-f7879e4d/results.xml`), `LobbyProtocolTests` EditMode 5/5 (`artifacts/tests/20260926T050248Z-a07b5c4e/results.xml`). Le contrôle statique du diff ne signale aucun espace fautif.
- Build final : `artifacts/builds/20260926T050837Z-04923c85/macos/` (arm64, archive SHA-256 `46acedca33bfdf5a99b38f7ac96ef60ccda355118478eb60e87efc03f6160680`) et `windows/` (x64, archive SHA-256 `ed049e799919a96e50977f624f449335e6f924eed902da997a06adab6eb4686b`). Le Player Windows est construit mais pas exécuté sur un PC Windows.
- Scénario final deux Players TLS : `artifacts/multiplayer/20260926T050929Z-811b1d0e/result.json` (`passed: true`, PIDs distincts, certificat BouncyCastle 2.7.0, SslStream Mono). Captures expurgées sous `host-captures/` et `client-captures/` : accueil, attente, erreur, salon, 150 %/contraste/mouvement réduit, bas de panneau desktop et compact. `client-salon-bas.png` montre réellement le salon avant fermeture, avec Quitter/Accessibilité/Voir autour du feu.
- Revue clavier **native** du parent sur ce même build : `artifacts/multiplayer/20260926T050929Z-811b1d0e/root-native-keyboard.json`. Tab/Entrée ouvrent Rejoindre depuis l'accueil ; un code invalide affiche son erreur ; trois Tab défilent jusqu'à Retour dans le viewport ; Entrée revient à l'accueil. Le Player de cette revue a été arrêté.

La revue visuelle de l'agent et du parent a confirmé la hiérarchie, le salon à deux colonnes, le feu et l'absence de chevauchement apparent. Le contrôle clavier natif via CUA couvre le retour du formulaire ; les autres combinaisons restent couvertes par les tests automatisés. L'acceptation artistique du créateur, la recette Windows et la joignabilité LAN/Internet/NAT restent à établir.

## Décisions et écarts

1. **[Rule 1 — bug réseau]** La génération RSA synchrone gelait l'animation d'ouverture et retardait l'annulation. Elle est déportée hors du thread Unity, avec garde de génération avant l'admission (`52d1375`).
2. **[Rule 1 — bug réseau]** L'écoute IPv4 empêchait les invitations IPv6 pourtant acceptées par le parseur. L'écoute dual-stack et la connexion adaptée sont testées sur `::1` et `127.0.0.1` (`52d1375`).
3. **[Rule 1 — races et saturation]** Un ancien lecteur pouvait fermer le nouveau peer après retry ; des peers en attente ou des retraits pouvaient survivre à la fermeture/saturation. Les peers sont capturés et possédés jusqu'à leur fermeture, et les événements critiques nettoient toujours la présence (`52d1375`).
4. **[Rule 1 — entrée et rendu]** Un hôte perdait le Pump réseau quand sa fenêtre passait à l'arrière-plan, causant un timeout TLS du second Player. `Application.runInBackground` est activé pour le vrai mode multijoueur (`e2e491e`).
5. **[Rule 1 — preuve visuelle]** Une première capture QA montrait le code d'invitation ; elle a été supprimée et le champ est maintenant masqué avant capture. Le pilote synchronise la photo compacte avant la fermeture de l'hôte (`e2e491e`).
6. **[Rule 2 — scène]** La scène ne contenait plus l'instance du feu malgré son prefab. L'intégration la restaure sans remplacer les assets ni afficher de fausses présences (`e2e491e`).
7. **[Rule 3 — outil]** Le runner de tests interprétait une chaîne d'avertissement shader comme une compilation C# ratée malgré un XML valide. La détection distingue désormais une vraie erreur de compilation (`c229eda`).

## Stubs connus

- `LobbyMenu` affiche « Lancer la partie » désactivé avec explication permanente : le démarrage de partie relève de la phase 03 ; l'action ne prétend pas être prête.
- Les avatars réseau et la représentation des regards relèvent de `02-03` ; les avatars de démo sont masqués dans le parcours multijoueur actuel.

## Suite

`02-03` peut relier les vraies présences aux places/avatars et regards. La phase 02 reste partielle jusque-là. Aucun service cloud ou publication n'a été requis.

## Self-Check: PASSED

Les fichiers livrés et les quatre commits de tâches existent ; le scénario final utilise le dernier build après les corrections QA.
