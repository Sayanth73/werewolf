---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
audited: 2026-09-26
source_commit: 824c1dd
status: SECURED
threats_total: 30
threats_closed: 30
threats_open: 0
unregistered_flags: 0
asvs_level: non_configure
block_on: non_configure
---

# Audit de sécurité — phase 03

**Portée.** Vérification des trente entrées `T-03-*` déclarées dans les six blocs `<threat_model>` de `03-01-PLAN.md` à `03-06-PLAN.md`, puis confrontation aux six SUMMARY, y compris `03-06-SUMMARY.md` (`024e575`). Aucun balayage général de vulnérabilités. `asvs_level` et `block_on` ne sont pas définis dans `.planning/config.json` ; aucun niveau ASVS n'est donc revendiqué.

**Verdict du registre : SECURED, 30/30 clos, `threats_open: 0`.** Les dispositions `accept` ci-dessous portent uniquement sur la conservation des dépendances existantes, pas sur un risque supplémentaire accepté par le créateur. Les mitigations sont constatées dans le code. Les XML et résultats Player cités donnent une preuve locale complémentaire, sans transformer un essai Mac/loopback en validation humaine, Windows exécuté ou Internet/NAT. L'hôte reste une frontière de confiance : ses secrets en mémoire et ses règles autoritaires ne protègent pas contre un hôte lui-même malveillant.

## Vérification par menace

| ID | Catégorie | Disposition | Statut | Preuve dans l'implémentation |
|---|---|---|---|---|
| T-03-01-1 | Spoofing/Elevation | mitigate | CLOSED | `LobbySession.cs:739-750,784-792` déduit l'acteur du `Member` TLS ; `GameRules.cs:35-46,74-89` applique les mêmes gardes à l'hôte local et aux invités ; `GameWire.cs:38-65` n'encode aucun ActorId et valide genre/longueur ; `TlsTransport.cs:78-85` vérifie version, type et séquence. |
| T-03-01-2 | Information disclosure | mitigate | CLOSED | `GameRules.cs:49-64` mélange rôles et sièges séparément ; `GameProjection.cs:9-21,66-78` produit la vue par destinataire, avec rôle propre/partenaires autorisés ; `LobbySession.cs:397-430` projette avant `GameWire.WriteView` et coupe les regards nocturnes via les droits. La révélation d'un rôle à la mort effective est voulue par `03-CONTEXT.md:35`. |
| T-03-01-3 | Tampering/Replay | mitigate | CLOSED | `GameRules.cs:35-46,69-85,124-126` lie Session/Game/Turn et maintient high-water et cache 256 par acteur avant effet ; `GameWire.cs:38-65` impose ID et séquence. |
| T-03-01-4 | Denial of service | mitigate | CLOSED | `LobbyProtocol.cs:146`, `TlsTransport.cs:42-47,78-85` bornent trame et file TLS ; `GameWire.cs:12,52-65,134-142` utilise UTF-8 strict et des tailles explicites ; `LobbySession.cs:631-636` borne les événements. |
| T-03-02-1 | Information disclosure | mitigate | CLOSED | `GameProjection.cs:15-21,27-61,66-78` garde les morts en attente hors DTO, réserve votes nocturnes et résultat loup à leurs destinataires ; `LobbySession.cs:397-430,596-612,810-850` filtre émissions/réceptions de regards et écarte les anciennes vues. `GameNightNetworkTests` et `GameProjectionTests` vérifient les audiences. |
| T-03-02-2 | Tampering/Replay | mitigate | CLOSED | `GameRules.cs:74-90,130-139` vérifie l'échéance de l'horloge hôte avant mutation et lie Session/Game/Turn/ID/Sequence ; `GameClock.cs` fournit l'horloge monotone de production ; aucune heure client dans `GameCommand`. |
| T-03-02-3 | Elevation | mitigate | CLOSED | `GameRules.cs:85-93` exige auteur vivant/connecté et loup pour Wolves ; `GameVoting.cs:26-37` revalide auteur et cible ; `GameProjection.cs:22-39,53-62` ne donne ni vote ni réveil individuel au Villageois. |
| T-03-02-4 | Denial of service | mitigate | CLOSED | `GameRules.cs:130-198` fait avancer les phases et résout les scrutins à échéance, sans accusé client ; `GameVoting.cs:43-46` raccourcit seulement si tous ont voté ; `GameFullNetworkTests` contient l'abstention totale répétée. |
| T-03-03-1 | Spoofing/Elevation | mitigate | CLOSED | `GameRules.cs:102-110` lie le départage au `CaptainId` vivant et à la cible encore vivante parmi les ex æquo ; `GameProjection.cs:37-40,58-62` n'offre l'action qu'au Capitaine. |
| T-03-03-2 | Tampering | mitigate | CLOSED | `GameVoting.cs:18-37,47-51,65-73` garde un bulletin par votant, filtre les cibles et retire entrées/sorties ; `GameRules.cs:175-192,301-326` résout dans l'autorité et révoque au départ/délai. |
| T-03-03-3 | Denial of service | mitigate | CLOSED | `GameRules.cs:171-192` résout élection/vote/départage à échéance et rejoint la nuit ; `GameVoting.cs:65-73` traite l'absence de bulletin sans quorum. |
| T-03-03-4 | Information disclosure | mitigate | CLOSED | `GameProjection.cs:22-57,66-78` ne publie les bulletins du jour qu'en phase publique et crée un DTO neuf ; `LobbyMenu.cs:749-780` lit la vue reçue ; aucun `GameState` n'entre dans `GameWire.WriteView`. |
| T-03-04-1 | Elevation | mitigate | CLOSED | `GameRules.cs:113-121` borne l'exception à l'ancien Capitaine connecté, à la succession et à 30 s ; `GameRules.cs:339-349` réserve le retour à l'hôte après `Result` ; `LobbySession.cs:336-390` utilise ces API pour le local et le distant. |
| T-03-04-2 | Replay | mitigate | CLOSED | `GameRules.cs:251-256,301-307` rend le décès idempotent ; `GameRules.cs:339-351,57` retire l'ancien état puis crée un nouveau GameId ; `LobbySession.cs:371-380,826-850` purge vues/permissions et rejette les anciens GameId ; `GameEndNetworkTests` couvre rematch et writer retenu. |
| T-03-04-3 | Information disclosure | mitigate | CLOSED | `GameRules.cs:301-335` signale le changement de droits avant décès/déconnexion ; `LobbySession.cs:397-430,771-779` recalcule les destinataires et garde la projection sous writer ; `GameProjection.cs:11-21` sépare sièges historiques et état connecté. |
| T-03-04-4 | Tampering | mitigate | CLOSED | `GameRules.cs:215-228,238-248,283-296,322-328` calcule le résultat après décès/résolution, y compris départage ; `LobbySession.cs:953-966` distingue interruption hôte et verdict déjà reçu ; `GameEndTests` et `GameEndNetworkTests` couvrent nul, victoire et fermeture. |
| T-03-05-1 | Information disclosure | mitigate | CLOSED | `GameChat.cs:42-63,164-178` calcule les droits et projette les canaux lisibles ; `LobbySession.cs:153-161,176-258,285-309` révoque et purge, filtre avant bytes puis revérifie sous writer ; aucune émission vers les exclus (`GameChatNetworkTests`). |
| T-03-05-2 | Spoofing | mitigate | CLOSED | `GameChat.cs:10-27,122-160` ne donne pas de champ auteur à la commande et prend l'auteur en paramètre autoritaire ; `LobbySession.cs:129-142,746-750` passe `member.Id` issu de la connexion. |
| T-03-05-3 | Tampering | mitigate | CLOSED | `GameChat.cs:92-116` normalise NFC, compte les éléments Unicode, borne UTF-8 à 4096 et refuse contrôles/markup ; `GameChatWire.cs:12,38-61,108-137` revalide sur le wire ; `LobbyMenu.cs:903,935,953` désactive `supportRichText` sur les textes UGUI. |
| T-03-05-4 | Denial of service/Replay | mitigate | CLOSED | `GameChat.cs:77-87,122-164` déduplique avant effet, limite 5 messages/5 s, cache 256 et garde 100/canal ; `GameChat.cs:164-178` borne 100/vue ; `GameChatWire.cs:84-137` limite pages de 6 et trame ; `LobbySession.cs:240-280` coalesce par pair/canal. |
| T-03-06-1 | Information disclosure | mitigate | CLOSED | `GameEvidence.cs:119-125,190-212,285-301,314-360` inspecte les payloads en mémoire jusqu'après verdict/fermeture sans les écrire ; `GameEvidence.cs:382-412` masque la carte avant capture ; `tools/unity/game_probe.py:24-45,190-205` refuse canaries/invitation dans artefacts et logs. Les PNG sont une preuve visuelle distincte, revue dans `03-EVIDENCE-REVIEW.md` ; un scan lexical seul ne prouve pas les pixels. |
| T-03-06-2 | Elevation | mitigate | CLOSED | `GameEvidence.cs:47-55,99-103` exige `--qa-game` et utilise les mêmes `LobbySession`/menus ; `MultiplayerBootstrap.cs:68-72` borne les préférences QA au démarrage ; aucune trame admin dans `TlsTransport.cs:14` ; `GameFullNetworkTests` sépare un test horloge/CSPRNG de production. |
| T-03-06-3 | Repudiation | mitigate | CLOSED | `tools/unity/game_probe.py:64-80,145-174,211-220,253-259` vérifie archive/fichiers exécutés et enregistre RunID dossier, hash, deux PIDs distincts, clock injectée et sessions QA ; `tools/unity/run_tests.py:32-76` exige XML frais et >0 tests. Le run Player final `artifacts/game/20260926T115228Z-6e7ecb10` a cinq scénarios `passed: true` avec PIDs distincts et le SHA Mac `b476c997440ee6b67b438e1e098303951f8761268e0b93ee9035462107f0dc56` ; les XML ciblés finaux sont `20260926T114811Z-0fb443eb` (4/4) et `20260926T115058Z-e0ba064a` (9/9). |
| T-03-06-4 | Denial of service | mitigate | CLOSED | `tools/unity/game_probe.py:145-174,225-233` borne lancement/attente et termine les Players ; `tools/unity/run_tests.py:44-50` et `tools/unity/build.py:83-90` utilisent un verrou Unity unique et des timeouts ; `GameEvidence.cs:88-90` libère les sessions QA. Les scénarios utilisent loopback, sans publication. |

## Risques acceptés consignés

| ID | Risque accepté par le plan | Vérification |
|---|---|---|
| T-03-01-SC | Dépendances existantes inchangées | `git diff ea06087..824c1dd -- Unity/Packages/manifest.json Unity/Packages/packages-lock.json Unity/Assets/Plugins/BouncyCastle` vide sur les six plans ; TLS Mono/BouncyCastle existant dans `SessionCertificate.cs:32-86`, provenance dans `Unity/Assets/Plugins/BouncyCastle/PROVENANCE.md`. |
| T-03-02-SC | Même risque | Même vérification ; aucun package ajouté au plan 02. |
| T-03-03-SC | Même risque | Même vérification ; aucun package ajouté au plan 03. |
| T-03-04-SC | Même risque | Même vérification ; aucun package ajouté au plan 04. |
| T-03-05-SC | Même risque | Même vérification ; aucun package ajouté au plan 05. |
| T-03-06-SC | Même risque | Même vérification ; aucun package ajouté au plan 06. |

## Threat Flags et limites de preuve

Les SUMMARY 03-01 à 03-05 ne déclarent aucune section `## Threat Flags`. `03-06-SUMMARY.md` déclare deux marqueurs dans « Menaces et stubs » : `diagnostic-frame-observer` se rattache à **T-03-06-1** (payloads en mémoire et sorties expurgées) et **T-03-06-2** (activation QA explicite) ; `qa-private-files` se rattache à **T-03-06-1** (invitation/captures, permissions, masque et suppression) et **T-03-06-4** (nettoyage). Ces surfaces sont donc enregistrées, sans `unregistered_flag`. Les déviations du SUMMARY décrivent la première capture rejetée, puis le masque avant écriture, l'observation tardive des octets et la vérification du binaire ; les contrôles corrigés sont ceux vérifiés aux lignes de code de la table. `03-EVIDENCE-REVIEW.md` est clean à `824c1dd`. Les tests Editor et Players Mac sont locaux ; le Player Windows a été construit mais n'est pas exécuté ici, les microphones, le réseau distant et les recettes humaines restent à faire.
