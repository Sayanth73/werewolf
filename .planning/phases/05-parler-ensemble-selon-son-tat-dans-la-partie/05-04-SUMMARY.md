---
phase: 05-parler-ensemble-selon-son-tat-dans-la-partie
plan: "04"
subsystem: desktop voice consent
tags: [unity, macos, avfoundation, privacy, packaging]
requires:
  - phase: 05-03
    provides: Public voice permissions and night silence
provides:
  - Injectable desktop microphone consent contract with cancellation tokens
  - Original arm64 AVFoundation bridge and reproducible local compiler
  - Mac Player with microphone usage description and verified native bundle
affects: [05-05, 05-08]
tech-stack:
  added: [AVFoundation via local Apple SDK]
  patterns: [user gesture only permission request, atomic native result polling, platform specific plugin import]
key-files:
  created:
    - Unity/Assets/Scripts/Multiplayer/VoicePermission.cs
    - Unity/Assets/Plugins/macOS/VoiceMicrophonePermission.mm
    - Unity/Assets/Plugins/macOS/WerewolfVoicePermission.bundle
    - Unity/Assets/Tests/EditMode/VoicePermissionTests.cs
    - tools/unity/build_voice_permission.py
  modified:
    - Unity/Assets/Editor/Phase01Build.cs
key-decisions:
  - "macOS status comes from AVFoundation 0/1/2/3; Windows remains UnknownDesktop without inferring denial from failed capture."
  - "The OS request exists only behind RequestAtUserGesture; native callbacks publish a token and status atomically for main thread polling."
  - "The Mac usage key is written into the finished app before archiving and validated with plutil."
requirements-completed: []
duration: 10min
completed: 2026-09-26
---

# Phase 05 Plan 04: Consentement vocal desktop et paquet Mac

**Un adaptateur de consentement injectable et un pont AVFoundation arm64 sont livrés dans un Player Mac signé dont la clé d’usage, le bundle et la signature ont été inspectés, sans démarrer de capture.**

## Référence et comportement conservé

`docs/REFERENCE-LOUPGAROU.md` et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6, 8, 10 ont été relus avant les tâches et la revue. La vue, l’identité et les droits de lecture/écriture du texte demeurent distincts (§§1–3), les choix et votes secrets ne produisent pas d’indice sonore (§§5, 8), et la mort conserve le participant et son canal textuel (§6). Le plugin n’implémente aucun vocal (§10). Ce plan applique l’adaptation Unity approuvée dans `05-CONTEXT.md` D-02/D-05 : le micro reste coupé jusqu’au geste explicite. Aucun script de visée/clic, vote, Sorcière ou canal textuel n’a changé. Vérification : diff limité à consentement natif, build et tests injectés ; aucun `Microphone.Start` ni `AVCaptureDeviceInput` dans les nouveaux fichiers.

## Tâches et preuves

| Étape | Commit | Preuve |
|---|---|---|
| Tâche 1 RED | `4da0132` | `artifacts/tests/20260926T210636Z-585c86d1/results.xml` : 5 tests exécutés, 4 échecs d’assertion attendus, compilation valide. |
| Tâche 1 GREEN | `b8902ff` | `artifacts/tests/20260926T210911Z-3aadf4f2/results.xml` : 5/5. `build_voice_permission.py --verify` : Mach-O arm64, 4 symboles C, AVFoundation/Foundation. |
| Tâche 2 RED | `a30c82b` | `artifacts/tests/20260926T211038Z-e888a7de/results.xml` : 7 exécutés, 1 échec ciblé sur le hook plist absent ; import Mac actif/Windows exclu déjà vérifié. |
| Tâche 2 GREEN | `29b07b1` | `artifacts/tests/20260926T211330Z-a00644dd/results.xml` : 7/7, y compris `plutil -lint` du plist de test. Build Mac `artifacts/builds/20260926T211347Z-dcc44593/macos` : `Succeeded`, arm64, archive SHA-256 `4a4e46c2a17f2d069aaa5e10c2dabb3e448be177566cefb16fe7711323deebbd`. `--verify-player` et `plutil -lint` réussis. |
| Revue RED | `c790623` | `artifacts/tests/20260926T211857Z-797dcd88/results.xml` : 8 exécutés, 2 échecs ciblés (timeout humain et token réutilisé). `--verify-player` refuse le paquet précédent : signature invalide après modification du plist. |
| Revue GREEN | `1039649` | `artifacts/tests/20260926T212030Z-97206869/results.xml` : 8/8. Build final `artifacts/builds/20260926T212112Z-bcd94f42/macos` : `Succeeded`, arm64, archive SHA-256 `8bc95f616e2050e72b24e495fd18b22eeb1d513715530abfc4a0d13419cadc25`. `plutil`, `--verify-player` et `codesign --verify --deep --strict` passent. |

Le bundle final est dans `WerewolfPhase01.app/Contents/PlugIns/WerewolfVoicePermission.bundle`. Son binaire exporte `ww_voice_authorization_status`, `ww_voice_request`, `ww_voice_poll` et `ww_voice_cancel`. Une lecture directe de `ww_voice_authorization_status` dans un processus de contrôle a renvoyé une valeur AVFoundation valide (3) sans appel de demande ; elle atteste la liaison native, pas la permission du Player ni un micro utilisable. Le test de l’importer confirme macOS actif, Windows désactivé. Le paquet Windows n’a pas été reconstruit dans ce plan ; la livraison des deux plateformes et la campagne complète appartiennent à 05-08. Le paquet `20260926T211347Z-dcc44593` est supersédé : sa signature était invalide malgré un plist syntaxiquement valide.

## Revue ciblée

- **ABI et concurrence :** C ABI stable ; le callback AVFoundation ne touche pas Unity, publie token/statut dans une valeur atomique, et le code managé ignore les résultats d’un token annulé. Les demandes simultanées sont coalescées. Après la revue, les tokens sont uniques au processus (`Interlocked`) ; le callback, le polling et l’annulation natifs font des comparaisons atomiques conditionnelles au token. Une ancienne annulation ou réponse ne peut écraser la nouvelle demande.
- **Confidentialité :** constructeur et `GetStatus()` ne sollicitent pas le système ; seule `RequestAtUserGesture()` appelle le backend. Le statut `Pending` attend la décision humaine sans timeout artificiel et s’annule explicitement à la fin de session ; le délai de 2 s concerne le démarrage de capture en 05-05. Le backend Windows retourne `UnknownDesktop`. Aucun test n’a appelé la demande native, ouvert de dialogue OS, enregistré d’audio ou activé `Microphone.Start`.
- **Paquet :** source `.mm` et script de compilation conservés ; contrôles `file`, `lipo`, `nm`, `otool`, `plutil`, `codesign` et présence dans le `.app` final. Le pipeline relit d’éventuels entitlements puis resigne ad hoc le Player après la modification du plist et avant archive/manifest. Le manifest inclut le bundle et son empreinte ; l’archive SHA-256 correspond au paquet signé.
- **Surface fonctionnelle :** aucune modification des règles, de la matrice vocale, de l’UI, du ciblage, du vote ou de la Sorcière. Pas d’effet sonore ajouté.

## Écarts et résolution

**[Règle 3 — blocage]** Le premier lien Objective-C++ manquait `-lc++` ; ajouté au compilateur local, puis `--verify` est passé.

**[Règle 1 — bug]** Le premier Player (`artifacts/builds/20260926T211200Z-40426ba8/macos`) contenait la clé et le bundle, mais la sérialisation du DTD par `XmlDocument` rendait `Info.plist` invalide pour `plutil`. Le hook supprime ce DTD facultatif avant sauvegarde ; test de régression et vérification native ajoutés. Le Player suivant, `20260926T211347Z-dcc44593`, passait alors `plutil`.

**[Règle 1 — bug de signature]** La revue a montré que `20260926T211347Z-dcc44593` échouait à `codesign --verify --deep --strict` : Unity avait signé avant que le hook ne change le plist. `build.py` resigne ad hoc après cette mutation, vérifie la signature puis archive ; `--verify-player` refuse dorénavant un paquet dont la signature est invalide. Le Player final est `20260926T212112Z-bcd94f42`.

**[Règle 1 — consentement humain]** Le timeout de 2 s interrompait un dialogue OS encore ouvert. Supprimé de `VoicePermission` ; test à faux temps avancé de 31 s suivi d’une réponse autorisée. `05-04-PLAN.md` et `05-TECHNICAL-NOTES.md` corrigés pour réserver ce seuil à la capture en 05-05.

**[Règle 1 — concurrence]** Le compteur par instance pouvait réutiliser le même token avec le backend natif global. Compteur statique `Interlocked` et état natif atomique unique : callback, annulation et polling ne modifient que la demande dont le token correspond. Test de deux instances partageant le backend et de réponse tardive.

## Limites et suite

`VoicePermission` est prêt à être consommé par la capture et le contrôle en 05-05 ; ce plan ne les raccorde pas. Aucun Player n’a déclenché de popup ou ouvert un microphone ; les états et annulations ont été simulés. L’inspection visuelle du contrôle vocal existant à 100 %, 150 % et 960×540 reste à 05-08, ainsi que les essais physiques Mac/Windows et à deux microphones. Les Players utilisateur PID 1402/15076 et les changements `art/` et `docs/art/` ont été préservés. VOICE-02 reste ouverte au suivi global jusqu’aux tranches suivantes.

## Self-Check: PASSED

Fichiers source, métadonnées, bundle et script présents ; commits initiaux et de revue retrouvés dans Git ; XML RED/GREEN non vides, build final `20260926T212112Z-bcd94f42`, plist, bundle, signature et empreinte d’archive revérifiés. Aucun fichier d’art n’a été indexé.
