---
phase: 04-jouer-avec-les-cinq-r-les-et-leurs-permissions
plan: "04-01"
reviewed: 2026-09-26T12:21:57Z
depth: standard
source_commit: ae3d6dd67d374c47edca7db184ce2b2ebfd6d090
files_reviewed: 9
files_reviewed_list:
  - Unity/Assets/Scripts/Game/GameComposition.cs
  - Unity/Assets/Scripts/Game/GameRules.cs
  - Unity/Assets/Scripts/Game/GameState.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyProtocol.cs
  - Unity/Assets/Scripts/Multiplayer/LobbySession.cs
  - Unity/Assets/Scripts/Multiplayer/GameWire.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
  - Unity/Assets/Tests/EditMode/GameCompositionTests.cs
  - Unity/Assets/Tests/PlayMode/GameCompositionNetworkTests.cs
findings:
  critical: 1
  warning: 0
  info: 0
  total: 1
status: issues_found
---

# Revue 04-01 : composition du salon

## Résumé

Revue statique ciblée du commit `ae3d6dd` et du chemin composition → snapshot public → admission au lancement → attribution privée. La revue initiale a manqué une borne héritée du codec de partie ; l'analyse complémentaire du même chemin a démontré puis fait corriger le défaut ci-dessous. Ce constat ne vaut pas recette humaine Mac/Windows ni approbation esthétique.

## Narrative Findings (AI reviewer)

### BLOCKER-01 — Composition valide à plus de trois loups impossible à diffuser

**Fichier :** `Unity/Assets/Scripts/Multiplayer/GameWire.cs:106,156` avant correction.
**Déclencheur et impact :** une composition personnalisée de six participants avec cinq Loups et un Villageois passe `GameComposition.Issue` et `GameRules.TryStart`. Chaque Loup reçoit quatre partenaires dans `GameProjection.ForRecipient`, mais `GameWire.WriteView` rejetait toute liste dépassant deux. `LobbySession.BroadcastGameViews` levait alors une exception avant que les invités reçoivent leur vue privée. La limite de deux venait du preset de phase 3 et contredisait la nouvelle composition autorisée.
**Correction :** limiter les partenaires à `Seats.Count - 1` (maximum structurel 11), exiger une liste vide hors rôle Loup, des identifiants distincts, présents dans les sièges avec le même index et différents du destinataire ; appliquer les contrôles à l'écriture et à la lecture, sans changer le format réseau.
**Disposition :** corrigé ; le RED métier ciblé échoue sur `Invalid view` après admission, puis les vérifications ciblées passent : `GameStartTests` 18/18 et `GameCompositionNetworkTests` 4/4, dont une réception TLS de quatre partenaires par Loup invité et aucune liste pour le Villageois. Les charges malformées et la composition 12 places / 11 Loups sont également couvertes.

Les constats « aucun BLOCKER/WARNING » et « 0 constat » de la revue initiale ne s'appliquent plus à l'intégration complète du lancement personnalisé.

Les bornes 6–12 et 0–12, le maximum d’un exemplaire par rôle spécial, le membre du Village pouvant être un rôle spécial, et la présence d’au moins un Loup sont contrôlés dans `GameComposition.Issue` puis revérifiés dans `GameRules.TryStart`. Sous six participants, `Preset` garde des nombres sérialisables et le lancement reste refusé. Les presets suivent les changements d’effectif ; `Custom` conserve ses nombres et expose le motif d’invalidité. Le codec du snapshot rejette mode, nombres, longueur et motif incohérents. L’édition reste locale à l’hôte et se ferme après lancement ; `SupportedRoles` refuse les trois pouvoirs encore absents de ce plan. Le mapping rôle → joueur n’apparaît pas dans le snapshot public.

Le bandeau total/motif/CTA est désormais hors du viewport défilant, y compris à 150 % selon la structure UGUI et le test PlayMode ajouté. La reconstruction du menu restaure le focus par nom et occurrence, avec repli sur le premier contrôle autorisé. Ces points sont vérifiés statiquement ; je n’ai pas lancé Unity pendant la revue.

## Limites des preuves

L’exécuteur signale un RED métier dans son XML du 26 septembre à 12:05:35 UTC, puis un GREEN ciblé et 15/15 tests de lancement. Je n’ai ni produit ni relancé ces XML. L’inspection ne couvre que les régressions liées à la composition de 04-01 ; vote direct sur avatar, recette physique et autres plans de phase 4 restent hors périmètre.

_Reviewer: Codex (gsd-code-reviewer)_
