---
phase: 02-r-unir-ses-amis-dans-un-salon-priv
status: SECURED
threats_total: 16
threats_closed: 16
threats_open: 0
asvs_level: null
block_on: open
audited_commit: 2a0a9189d61513b57b3f3413adea95df245c7f1c
audited_at: 2026-09-26
---

# Audit de sécurité — phase 02

Audit des seuls registres des plans 02-01, 02-02 et 02-03, sur les fichiers **commités** à `2a0a918`. Aucun build ni test Unity n'a été lancé par cet audit. Le niveau ASVS et `block_on` ne figurent pas dans `.planning/config.json` ; `block_on: open` exprime le seuil de ce rapport, non une valeur de configuration préexistante.

## Menaces vérifiées

| ID | Catégorie | Disposition | État | Preuve ou écart au commit audité |
|---|---|---|---|---|
| T-02-01 | Spoofing | mitigate | CLOSED | Pin SHA-256 du DER contrôlé dans `TlsTransport.cs:113-124`, secret CSPRNG 32 octets dans `LobbySession.cs:84-89`, comparaison constante et ID attribué par connexion dans `LobbySession.cs:271-284`. Tests faux pin/secret : `LobbyTransportTests.cs:315,350`. |
| T-02-02 | Tampering | mitigate | CLOSED | Taille vérifiée avant allocation, version/type/séquence dans `TlsTransport.cs:63-78` ; client `Snapshot` rejeté dans `LobbySession.cs:309-329`. Tests longueur et autorité : `LobbyTransportTests.cs:19,187`. |
| T-02-03 | Information disclosure | mitigate | CLOSED | `LobbySnapshot` ne porte que révision, hôte et présences (`LobbyProtocol.cs:20-33`) ; réponses et erreurs typées sans capacité (`LobbySession.cs:270-302`, `LobbyMenu.cs:277-287`) ; fichier d'invitation 0600 dans répertoire temporaire 0700 et suppression contextuelle (`multiplayer_probe.py:62-65`) ; pas de code en argv (`multiplayer_probe.py:66-75`) ; masquage UI avant les captures (`MultiplayerEvidence.cs:144-145,202-203,220-222`, `LobbyMenu.cs:290-299`). La menace T-02-15 couvre séparément le scan automatique des sorties. |
| T-02-04 | Denial of service | mitigate | CLOSED | Sémaphores 4, limite 16 sockets (`LobbySession.cs:34,230-238`), délais de connexion/TLS 5 s (`TlsTransport.cs:147-160`) et Hello 5 s (`LobbySession.cs:248-255`), files 64/256 KiB (`TlsTransport.cs:32-40`, `LobbySession.cs:222-228`), fermeture socket/flux (`TlsTransport.cs:81-98`) et heartbeat 10 s (`LobbySession.cs:388-400`). |
| T-02-05 | Elevation of privilege | accept | CLOSED | Risque accepté dans le registre du plan 02-01 et consigné ci-dessous : l'opérateur du salon ami est supposé fiable. |
| T-02-SC | Tampering | mitigate | CLOSED | Repli conditionnel après échec crypto Mono (`SessionCertificate.cs:32-54`), usage BouncyCastle 2.7.0 (`SessionCertificate.cs:56-86`). URL, version, archive et licence dans `Unity/Assets/Plugins/BouncyCastle/PROVENANCE.md` ; SHA-256 locaux DLL et licence concordent avec ce document. |
| T-02-06 | Spoofing/Tampering | mitigate | CLOSED | Identité générée à l'admission, capacité 12 et snapshots hôte (`LobbySession.cs:266-289`), séquence **d'enveloppe** vérifiée (`TlsTransport.cs:71-74`), suffixe des doublons dans `LobbyMenu.cs:475`. Admission concurrente testée dans `LobbyTransportTests.cs:87-125` ; répétition d'une séquence **d'intention** vérifiée séparément par `NetworkGazeTests.cs:125-132,166-171`. Aucun test dédié de falsification de séquence d'enveloppe n'est revendiqué. |
| T-02-07 | Denial of service | mitigate | CLOSED | Crédit 20/s, burst 40 appliqué à chaque frame invitée (`LobbySession.cs:315-316,402-410`) ; 5 échecs/30 s, cache 64 (`LobbySession.cs:412-439`) ; les admissions réussies ne sont pas comptées (`LobbySession.cs:278-289`). Pair honnête maintenu lors du flood dans `LobbyCapacityTests.cs:189-230`. |
| T-02-08 | Information disclosure | mitigate | CLOSED | Rich text désactivé pour les labels UI (`LobbyMenu.cs:526,549,565`) ; copie seulement via action hôte (`LobbyMenu.cs:300-305`) ; masquage avant capture (`MultiplayerEvidence.cs:144-145,202-203,220-222`) ; erreurs sans capacité (`LobbyMenu.cs:277-287`, `MultiplayerEvidence.cs:66-72`). |
| T-02-09 | Tampering | mitigate | CLOSED | Génération et annulation dans le cycle de vie (`LobbySession.cs:66-145,447-468`), refus de mise en file d'une génération ancienne (`LobbySession.cs:222-228`), fermeture conditionnée des anciens pairs (`LobbySession.cs:348-385`) ; annulation UI incrémente son opération (`LobbyMenu.cs:260-267`). Retry/hôte perdu testé dans `LobbyTransportTests.cs:278-313`. |
| T-02-10 | Repudiation | accept | CLOSED | Risque accepté dans le registre du plan 02-02 et consigné ci-dessous : diagnostic expurgé sans audit nominatif permanent. |
| T-02-11 | Spoofing | mitigate | CLOSED | `GazeIntent` ne contient aucun ID (`LobbyProtocol.cs:135-148`) ; le lecteur associe le message au `Member` du pair (`LobbySession.cs:309-324`) et la projection utilise `sender.Id` (`LobbySession.cs:200-208`). L'hôte local entre dans `AcceptGaze` (`LobbySession.cs:157-160`). Le test socket `ClientCannotForgeAnotherPlayersGazeView` (`NetworkGazeTests.cs:113-121,158-164`) vérifie le rejet d'une `GazeView` forgée par un client. |
| T-02-12 | Tampering/DoS | mitigate | CLOSED | Lecture stricte longueur/séquence/angles finis et bornés (`LobbyProtocol.cs:140-160`), séquence d'intention par membre (`LobbySession.cs:200-203`), cadence 10 Hz et dernier échantillon en attente (`LobbySession.cs:146-189`), budget 20/s et files bornées ci-dessus. Valeurs invalides et séquence d'intention périmée vérifiées dans `NetworkGazeTests.cs:49-56,125-132,166-171` ; suite 5/5 passée dans `artifacts/tests/20260926T054546Z-f190ff02/results.xml`. |
| T-02-13 | Information disclosure | mitigate | CLOSED | Vue de regard limitée à ID public, séquence et angles (`LobbyProtocol.cs:149-160`) ; envoi unitaire aux seuls membres admis autres que l'émetteur (`LobbySession.cs:206-208`) ; aucune donnée de rôle dans `LobbySnapshot` (`LobbyProtocol.cs:20-33`). Les permissions des phases suivantes ne sont pas revendiquées ici. |
| T-02-14 | Denial of service | mitigate | CLOSED | Snapshot appliqué si révision supérieure (`LobbySession.cs:355-359`), génération sur les callbacks réseau (`LobbySession.cs:222-228,348-385`), reconstruction de scène préparée avant remplacement (`SeatRing.cs:40-79`) et rig détaché avant destruction (`SeatRing.cs:74-84,94-99`). Abonnement au regard retiré à la destruction (`LobbyScenePresenter.cs:17-25`) ; état/revision vérifiés avant reconstruction (`LobbyScenePresenter.cs:40-57`). |
| T-02-15 | Information disclosure | mitigate | CLOSED | Invitation masquée avant les captures UI (`MultiplayerEvidence.cs:169-170,202-203,233-234,244-245,252-253` ; `LobbyMenu.cs:290-299`) ; fichier 0600 en répertoire temporaire supprimé à la sortie (`multiplayer_probe.py:180-183`) ; capacité connue recherchée dans les sorties du scénario capacité (`multiplayer_probe.py:184-189`) et des autres scénarios (`:246-252`) avant le résultat `passed`. Cette recherche d'octets détecte les fuites textuelles ; la protection visuelle des PNG repose sur le masquage du rendu avant `ScreenCapture` et sur l'inspection humaine des captures. |

## Risques acceptés

| ID | Décision déjà autorisée | Portée |
|---|---|---|
| T-02-05 | Plan 02-01 : hôte ami explicitement digne de confiance. | Aucune résistance à l'opérateur hôte revendiquée. |
| T-02-10 | Plan 02-02 : diagnostic technique expurgé suffisant pour ce prototype privé. | Aucun audit nominatif permanent. |

## Drapeaux et limites des preuves

Les SUMMARY 02-01 et 02-02 ne comportent pas de section `## Threat Flags` ; aucun drapeau non enregistré n'en est tiré. `02-03-SUMMARY.md` n'existe pas encore au commit audité : incorporer ses éventuels drapeaux lors de sa livraison. Les tests 02-03 cités ont déjà produit un XML passant ; ils n'ont pas été relancés par cet audit. Le scénario Player `artifacts/multiplayer/20260926T054342Z-2174214e/result.json` est passant et ses deux captures de regard ont été inspectées par l'orchestrateur. Le rattachement de ces preuves à la suite et au build finaux reste à consigner dans le SUMMARY 02-03 ; la fermeture des menaces ci-dessus repose sur les mitigations présentes dans le code commité.

**Verdict : SECURED — 16/16 menaces fermées, 0 ouverte.**

## Rattachement final des preuves 02-03

L'orchestrateur a consulté `02-03-SUMMARY.md` livré au commit `e35f791` : il ne signale aucune nouvelle surface hors registre. Le runtime final `9083710` est empaqueté dans `artifacts/builds/20260926T055025Z-be5f458b` ; `5ce7f89` ne modifie que le test de non-interférence des os. Les scénarios TLS `20260926T055110Z-3538615b`, menu `20260926T055114Z-5166556e`, scène `20260926T055125Z-fd3aee61` et capacité `20260926T055133Z-47b70180`, sous `artifacts/multiplayer/`, passent sur ce build. Les trois captures de scène finales ont été inspectées directement par l'orchestrateur. Le test socket NetworkGaze est à 5/5 dans `artifacts/tests/20260926T055253Z-8ddf4109/results.xml`. Cette liaison documentaire n'étend pas l'audit aux permissions de phase 3 ni à la future correction UI.
