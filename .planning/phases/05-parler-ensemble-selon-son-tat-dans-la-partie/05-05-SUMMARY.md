---
phase: 05-parler-ensemble-selon-son-tat-dans-la-partie
plan: "05"
subsystem: voice
tags: [unity, microphone, resampling, tls, consent, ugui]
requires:
  - phase: 05-04
    provides: Consentement AVFoundation injecté, codec et transport vocal autoritaire
provides:
  - Capture circulaire réelle à démarrage explicite, conversion mono 16 kHz et envoi IMA/TLS
  - Contrôleur de préférence locale, consentement, epoch, arrêt et purge
  - Bouton et statut micro dans le menu et la vue, avec raccourci M
affects: [05-06, 05-07, 05-08]
tech-stack:
  added: []
  patterns: [IVoiceInput injectable, FIR antirepliement continu, génération locale de purge]
key-files:
  created:
    - Unity/Assets/Scripts/Multiplayer/VoiceCapture.cs
    - Unity/Assets/Scripts/Multiplayer/VoiceController.cs
    - Unity/Assets/Tests/EditMode/VoiceCaptureTests.cs
    - Unity/Assets/Tests/PlayMode/VoiceCaptureLifecycleTests.cs
  modified:
    - Unity/Assets/Scripts/Multiplayer/MultiplayerBootstrap.cs
    - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
    - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
    - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
key-decisions:
  - "Le consentement Pending attend l'humain sans délai ; seules les 2 secondes sans progression de GetPosition arrêtent le démarrage."
  - "Le mute invalide les émissions locales en attente par génération et retire seulement les trames de l'auteur local."
patterns-established:
  - "Capturer et convertir sur le thread Unity, sans accès microphone dans les tests."
  - "Afficher actif seulement après droit autoritaire et progression effective du curseur."
requirements-completed: []
requirements-covered-partially: [VOICE-01, VOICE-02]
duration: 22min
completed: 2026-09-26
---

# Phase 05 Plan 05: Capture autorisée et contrôle du microphone

**Une capture Unity circulaire passe par filtre antirepliement, mono 16 kHz, blocs IMA 321 échantillons et TLS, uniquement après le geste d'activation et sous le droit vocal courant.**

## Performance

- **Début :** 2026-09-26T21:29:00Z environ
- **Fin :** 2026-09-26T21:51:00Z
- **Tâches :** 2/2
- **Fichiers du plan :** 12 fichiers source, tests et `.meta` ; aucun asset utilisateur touché

## Référence et comportement préservé

`docs/REFERENCE-LOUPGAROU.md` et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6, 8, 10 ont été relus avant les deux tâches et la revue. Vue, identité, droits de lecture/écriture textuels et voix restent séparés (§§1–3). Un mort conserve sa présence et son canal textuel (§6) ; l'action secrète ne produit aucun indice sonore ajouté (§8). Le plugin n'a pas de VOIP (§10) : la matrice de `05-CONTEXT.md` D-01 et le micro au geste D-02 sont des adaptations Unity. Aucun script de visée/clic, vote ou Sorcière n'a changé ; la décision `DECISION-SORCIERE-ACTION-DIRECTE.md` reste applicable. Vérification : diff limité aux surfaces vocales et à leur contrôle, suites ciblées de droits et d'interface vertes.

## Résultat et preuves

| Tâche | RED | GREEN / correction | Vérification |
|---|---|---|---|
| 1. Capture, codec et TLS | `e084bf5` | `1f920d4`, filtre `99dd580` | RED 2 échecs d'assertion attendus, XML `20260926T213016Z-89af76f4` ; EditMode 5/5 `20260926T214106Z-e9cb6549` ; PlayMode 3/3 `20260926T214119Z-f7e31244` |
| 2. Bouton et cycle Player | `735d20e` | `6908aac` | RED 1 échec d'assertion bouton absent, XML `20260926T213511Z-f6b4858e` ; PlayMode 3/3 `20260926T213910Z-532f4f70` |

Les tests PlayMode utilisent une source synthétique injectée. Ils traversent `VoiceCapture` → `VoiceCodec` → deux vrais `LobbySession` reliés par TLS → `VoicePlayback.Enqueue` → le vrai callback `AudioSource`, sans microphone ambiant. Une file TLS tenue par son verrou est purgée au mute ; un nouvel envoi reste possible après la purge. `VoicePermissionTests` 8/8 (`20260926T214002Z-e245a07a`), `VoicePermissionsTests` 2/2 (`20260926T214010Z-035e448d`) et `VoiceUiTests` 3/3 (`20260926T214016Z-9dd90bc7`) restent verts.

La capture choisit un périphérique disponible, demande 48 kHz lorsque la fréquence est libre, puis lit fréquence, canaux et taille réels du clip. `GetPosition` doit progresser en moins de 2 s au démarrage et pendant une capture active ; les lectures `GetData` sont bornées et adressées en frames autour du tampon d'une seconde. Un tour complet manqué abandonne l'ancien contenu et la lecture peut reprendre sur des samples frais. Le downmix, le FIR de 31 coefficients et la phase de resampling persistent entre les `Tick`; un test 12 kHz→16 kHz contrôle la suppression d'alias. Mute, changement de périphérique, changement d'epoch, déconnexion, accueil et fermeture arrêtent la capture, libèrent son `AudioClip` natif et purgent les envois locaux, sans couper la réception. La préférence reste active pendant un canal nocturne fermé et peut reprendre à l'ouverture ; elle repart coupée à une nouvelle session.

Le `LobbyMenu` est propriétaire du bouton « Activer/Couper le micro » et de l'état textuel. Le contrôle reprend `UiStyle`, les hauteurs de 44/48 px et la mise à l'échelle des préférences ; son geste bloque l'entrée de scène jusqu'au relâchement. La vue expose le même état et le raccourci M. « Micro actif » exige permission admissible, droit d'émission et progression du curseur. `UnknownDesktop` Windows ne se transforme pas en faux diagnostic de refus ; macOS conserve Denied/Restricted distincts.

## Déviations du plan

**[Règle 2 — purge locale indispensable]** `LobbySession` et `TlsPeer` n'exposaient aucune purge limitée à l'auteur local. Ajout de `PurgeLocalVoiceSend()` et `PurgeVoice(Guid)` avec génération vérifiée au drain, afin qu'un mute n'efface ni la réception ni les trames des autres auteurs. Vérification : test PlayMode sous writer retenu, 3/3 ; commit `1f920d4`. Une écriture TLS déjà commencée ne peut être rappelée ; le récepteur et l'autorité continuent de filtrer époque et droits.

**[Règle 2 — antirepliement]** L'intégration par fenêtre seule laissait une réjection insuffisante des fréquences au-dessus de 8 kHz. FIR Hamming continu ajouté avant décimation ; test synthétique à 12 kHz et suite capture 5/5 ; commit `99dd580`.

**[Règle 1 — libération et curseur bloqué]** La revue a relevé que `Microphone.End` ne détruisait pas l'`AudioClip` possédé, et qu'un curseur figé après activation laissait la capture active sans borne. `UnityVoiceInput` libère désormais le clip au Stop, au redémarrage et après échec de démarrage ; `VoiceCapture` arrête après 2 s sans progression réelle, tout en autorisant une reprise fraîche après un long retard et un tour de tampon manqué. RED `b278874` (2 assertions échouées), GREEN `fba56c6` ; EditMode 7/7, XML `20260926T214628Z-5a73795c`. Le test de libération emploie `AudioClip.Create` synthétique et des appels natifs injectés : aucun `Microphone.Start` ni dialogue système.

**[Règle 1 — complétions tardives et cycle]** La demande de permission en attente est invalidée au mute, au changement de périphérique ou d'epoch ; sa complétion tardive ne relance pas le micro sans nouveau geste explicite. Les tests de cycle vérifient aussi l'arrêt sur `HostClosed` même si `Result` reste affiché, le reset à un nouvel `SessionId`, et la préférence conservée durant une nuit silencieuse puis reprise fraîche au jour. GREEN `fba56c6` ; PlayMode Lifecycle 7/7, XML `20260926T215043Z-6bb8d1df` ; VoiceUi 3/3, XML `20260926T215058Z-38c642c9`.

## Limites et suite

Aucun test n'a demandé la permission native, ouvert un microphone réel, vérifié la qualité acoustique, construit un paquet ou recueilli l'avis esthétique du créateur. L'inspection du vrai Player à 100 %, 150 % et 960×540/150 %, y compris focus et interactions, demeure en 05-08 ; les réglages audio complets sont en 05-06. Les essais matériels Mac/Windows et à deux microphones restent des recettes humaines. Aucun indice de permission n'est déduit du résultat des tests synthétiques.

## Self-Check: PASSED

Les quatre nouveaux fichiers source/test et leurs `.meta` existent, les commits `e084bf5`, `1f920d4`, `735d20e`, `6908aac`, `99dd580`, `b278874` et `fba56c6` sont présents et `git diff --check 96407d3..HEAD` est propre. Aucun stub bloquant ni nouvelle surface de menace hors du modèle du plan n'a été trouvé. VOICE-01/02 sont couvertes partiellement ici ; leur clôture globale attend 05-08.

Prêt pour 05-06. L'orchestrateur seul actualise STATE, ROADMAP et REQUIREMENTS.
