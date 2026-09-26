---
phase: 02-r-unir-ses-amis-dans-un-salon-priv
reviewed: 2026-09-26T05:52:00Z
depth: deep
files_reviewed: 15
files_reviewed_list:
  - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
  - Unity/Assets/Scripts/Multiplayer/TlsTransport.cs
  - Unity/Assets/Scripts/Multiplayer/SessionCertificate.cs
  - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyUiPreferences.cs
  - Unity/Assets/Scripts/Multiplayer/MultiplayerBootstrap.cs
  - Unity/Assets/Scripts/Multiplayer/MultiplayerEvidence.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyScenePresenter.cs
  - Unity/Assets/Scripts/Seating/SeatRing.cs
  - Unity/Assets/Scripts/Camera/ExternalGaze.cs
  - Unity/Assets/Tests/PlayMode/NetworkSeatsTests.cs
  - Unity/Assets/Tests/PlayMode/NetworkGazeTests.cs
  - tools/unity/multiplayer_probe.py
  - tools/unity/run_tests.py
findings:
  critical: 0
  warning: 0
  info: 0
  total: 0
status: passed
---

# Phase 02 : revue de code

**Portée :** plans 02-01 à 02-03, sources figées au commit `2a0a918`, puis vérification ciblée des correctifs `9083710`. Lecture statique des contrats, appelants et tests ; aucun test Unity, build ou scénario Player lancé pendant cette revue. Le `02-03-SUMMARY.md` final et ses résultats automatisés restent à consulter après leur production ; la revue ne les anticipe pas. Les captures `054342Z-2174214e` inspectées par l'orchestrateur montrent les deux orientations visibles ; la première capture vide a été écartée.

## Summary

Les trois constats de la revue 02-01/02-02 sont résolus : adresses non spécifiées refusées, code long résumé avec copie explicite, et pseudo Unicode saisissable. Dans `9083710`, l'orientation de la caméra est réappliquée après un changement de siège et testée sur le vrai quaternion de l'œil ; l'adresse IPv4 `.255` valide est acceptée. Le dernier écart de couverture est fermé par `5ce7f89` : le test TLS capture et compare les vrais os Head et Neck de l'autre avatar, avec son Animator désactivé. L'orchestrateur a lu cette assertion et le XML NetworkGaze `artifacts/tests/20260926T055253Z-8ddf4109/results.xml` : 5 tests, 5 réussis, 0 échec. Le SUMMARY 02-03 consigne les autres suites et le build final. La passe UI indépendante reste ouverte ; elle fera l'objet d'une vérification ciblée distincte.

## Narrative Findings (AI reviewer)

## Constat corrigé

### WR-01 — Contrôle des os de l'autre avatar [CLOSED]

**File:** `Unity/Assets/Tests/PlayMode/NetworkGazeTests.cs:35-48`

**Trigger:** `9083710` capture et compare correctement la rotation du `SeatInstance` local avant/après le regard distant, ce qui ferme l'ancienne tautologie. Mais les os de son avatar ne sont pas examinés : une régression qui applique le même regard aux têtes locale et distante laisserait le transform du siège intact et ferait passer le test. L'exigence « actualiser seulement l'avatar identifié » n'est donc pas couverte par cette assertion.

**Fix:** Capturer `Head.localRotation` et `Neck.localRotation` d'un autre avatar avant l'intention, puis vérifier qu'ils restent inchangés après l'interpolation du destinataire. Conserver l'assertion actuelle sur le siège comme contrôle distinct.

**Clôture par l’orchestrateur, 26 septembre 2026 :** `5ce7f89` contrôle Head et Neck du participant non ciblé avec un seuil de 0,1°, en plus du déplacement réel de la tête distante via TLS. Preuve XML 5/5 citée ci-dessus ; aucun runtime n'a changé dans ce dernier correctif de test. Les captures finales gauche/droite et la vue normale vers l'hôte de `artifacts/multiplayer/20260926T055125Z-fd3aee61/client-captures/` ont été inspectées : elles montrent bien l'avatar et ses deux directions. Aucun constat de code encore ouvert sur ce périmètre fonctionnel.

---

_Reviewed: 2026-09-26T05:52:00Z_  
_Reviewer: Codex (gsd-code-reviewer)_  
_Depth: deep_

## Après corrections UI

Les modifications bornées `4cd534f` puis `63fab6a` ont été contrôlées par la revue UI ciblée et le vérificateur de phase : erreurs/focus, copie transitoire, textes et couleurs corrigés ; aucun nouveau constat produit dans `02-VERIFICATION.md`. LobbyMenuTests final 10/10 et deux Players sur le build `20260926T061301Z-dcfd587a` sont référencés dans `02-UI-FIXES.md`. Cette note ne revendique pas une seconde revue profonde de tout le transport, resté inchangé.
