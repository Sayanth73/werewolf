---
phase: 03-terminer-une-premi-re-partie-villageois-et-loups-garous
reviewed: 2026-09-26
source_commit: 6df2f52b2bf8a898f403dd8c6d5ff2fa3a0137de
current_code_commit: 577b1d9
depth: deep
files_reviewed: 4
files_reviewed_list:
  - Unity/Assets/Scripts/Multiplayer/SceneVoteInteraction.cs
  - Unity/Assets/Scripts/Camera/SeatedView.cs
  - Unity/Assets/Scripts/Multiplayer/LobbyMenu.cs
  - Unity/Assets/Scripts/Multiplayer/MultiplayerBootstrap.cs
status: clean
findings:
  blocker: 0
  warning: 0
  total: 0
historical_findings:
  blocker: 1
  warning: 4
  total: 5
current_disposition: historical_findings_closed_final_player_probes_passed
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# 03-07 — Revue du vote dans la scène, tranche T2

Revue initiale du code de production au commit gelé `6df2f52`, avec lecture des tests `3d35c84`, `c08c796`, `4964ee5`, du correctif de fixture `6d75601`, de la décision du créateur, du plan 03-07 et des contrats de scène. Aucun fichier source n'a été modifié et Unity n'a pas été lancé pour cette revue. Le frontmatter `status` et `findings` décrivent **l'état courant** ; `historical_findings` et les constats VS-01 à VS-06 ci-dessous conservent l'état T2 initial, sans décrire des bugs ouverts sur le code final.

## État courant du code aux commits `364a686` + `a955e76` + `577b1d9`

**Constats T2 VS-01, VS-02, VS-03, VS-05 et VS-06 fermés dans le code final.** Le clic recalcule le rayon et l'éligibilité lors de l'activation (`SceneVoteInteraction.cs:150–225`), le mode self permet le premier geste de retour, et les badges utilisent le canvas réel, la taille de texte mesurée, des plaques contrastées et des zones excluant toutes les têtes visibles (`SceneVoteInteraction.cs:390–600`). Le vieux rail d'urgence inconditionnel n'existe plus : chaque candidat passe désormais par `Fits`, qui vérifie limites du canvas, collisions avec HUD/badges/têtes et trajectoire du lien hors HUD (`:492–566`). `n/N`, pourcentage et marque de choix restent sur le même badge, conformément au [plugin 04 §5](../../../docs/reference-plugin/04-visibilite-chats-et-interactions.md), au [plugin 01 §4](../../../docs/reference-plugin/01-cycle-votes-et-victoire.md) et à la [décision du créateur](../../DECISION-VOTE-DANS-LA-SCENE.md). Le test de scène couvre le placement à douze places et 150 %, sans prouver toutes les orientations possibles.

**VS-04, matrice de preuve : fermée pour la validation technique locale.** Les XML complets vérifiés localement affichent [EditMode 69/69](../../../artifacts/tests/20260926T144450Z-80ac9e27/results.xml) et [PlayMode 78/78](../../../artifacts/tests/20260926T145503Z-e1566d9d/results.xml). Le pilote `GameEvidence.cs:556–628` injecte Tab/Espace via le système d'entrée dans des frames Player et contrôle cibles, défilement et retours à 960×540/150 % ; `GameEvidence.cs:275–302,417–445` compare les menus rendus d'un mort et d'un vivant, tandis que `tools/unity/game_probe.py:229–260` exige deux Players distincts, la convergence et l'absence de canaris privés dans les artefacts. Les sept scénarios du [run final](../../../artifacts/game/20260926T145741Z-995f5fc5/) ont chacun `passed: true` avec le même hash de build `cbb3bf5578c5418dc9d22c9d99279283d50eabaa9890ce6cf76275f30614a047`. Les deux scénarios de vote à six et douze indiquent `sceneRemoteConverged: true` ; le [vote à douze, 960×540/150 %](../../../artifacts/game/20260926T145910Z-d3a75b23/vote-scene-twelve/result.json) passe également sur ce build. La capture [`vote-scene-first-150.png`](../../../artifacts/game/20260926T145910Z-d3a75b23/vote-scene-twelve/host-captures/vote-scene-first-150.png) montre le badge lisible près de la bonne tête, sans couvrir le voisin ni traverser le HUD. Le scénario [permissions](../../../artifacts/game/20260926T145741Z-995f5fc5/permissions/result.json) atteste `privateBytesCorrect`, `privateBytesAbsent` et `deadBytesAbsent` vrais ; ce constat porte sur le protocole, pas sur une carte expurgée. Aucun essai physique humain ni approbation esthétique n'est présumé, conformément à [apple-design §§1,3,7,14–16](../../../../../.agents/skills/apple-design/SKILL.md).

**Risque résiduel circonscrit :** le placement garde un `continue` si aucun rectangle sûr n'existe (`SceneVoteInteraction.cs:550–566`) ; aucune reproduction dans les tailles contractuelles testées. L'ancien WARNING « rail non borné » n'est plus applicable. Les orientations de caméra non capturées et le ressenti physique clavier/souris restent hors de cette preuve locale ; ils relèvent de la recette humaine, sans rouvrir les constats T2.

**Dernier ajustement de navigation, hors mécanique de vote : FERMÉ.** `577b1d9` donne aux boutons de navigation une largeur minimale mesurée sur leur libellé (`LobbyMenu.cs:717–729`). Dans la [capture lecture seule à 960×540/150 %](../../../artifacts/game/20260926T150508Z-523d4632/ui/host-captures/chat-lecture-seule-150.png), « Réglages » tient sur une ligne, les canaux restent limités aux droits de l'hôte mort et le vote demeure dans la scène. [LobbyMenu 10/10](../../../artifacts/tests/20260926T150420Z-05cf9586/results.xml) et [UI Player passée](../../../artifacts/game/20260926T150508Z-523d4632/ui/result.json) portent le build `52eba1412ab79283ab7116a1f9189f4bcb1c1bf0966d86178f84db168a63af07`. Les sept scénarios métier ci-dessus restent ceux du build précédent `cbb3bf…` ; la seule retouche entre les builds est cette largeur de navigation. Aucun constat technique de 03-07 n'est rouvert par ce delta.

## Journal historique T2 — repasse ciblée au commit `6d8224d`

Cette repasse lit le diff de production et les nouvelles assertions ; elle ne relance pas Unity. **Tout ce qui suit jusqu'à « Points vérifiés » décrit uniquement les commits T2 antérieurs, pas l'état courant `a955e76`.** Le bilan initial du frontmatter et les constats VS-01 à VS-05 sont conservés comme journal de la tranche gelée.

### Disposition finale des badges au commit `74ef2d7`

**VS-02 et VS-06 sont fermés pour le scénario T2 vérifié.** Les nouveaux `Text` sont désactivés dès leur création, ce qui supprime les faux badges à `(0,0)` dont l'ancre est hors champ (`SceneVoteInteraction.cs:361-367`). Le placement cherche d'abord près de la tête, puis sur le canvas dans ses bornes et sans collision ; un trait relie le badge compact déplacé à son ancre (`SceneVoteInteraction.cs:399-478`). Le test à douze places, échelle 150 %, exige maintenant que chaque cible votée dont la tête est visible et non occultée ait un badge actif, et contrôle tous les badges actifs contre le chevauchement et les limites du canvas (`GameDayNetworkTests.cs:268-317`). L'XML frais `artifacts/tests/20260926T130350Z-88d0030a/results.xml` est annoncé 2/2 par l'exécuteur ; cette repasse n'a pas relancé Unity.

**WARNING historique résolu — rail d'urgence T2 :** si la recherche sur le canvas ne trouvait aucune place, le rail final positionnait le badge selon son indice de siège sans vérifier `occupied` ni les bornes (`SceneVoteInteraction.cs:439-449` dans la version T2). Sur un canvas logique de largeur inférieure à `6 × 96 + 16 = 592` unités à 150 %, ce calcul pouvait pousser les dernières colonnes hors cadre ou superposer deux badges. Le code courant n'utilise plus ce rail et contrôle chaque emplacement avec `Fits` ; voir l'état courant ci-dessus.

| Constat initial | État au `6d8224d` | Preuve et limite |
|---|---|---|
| VS-01, rayon/clic | **Fermé dans le code** | `ActivateFocusedTarget` revalide la cible centrale par `ResolveCenter` au moment du clic, avec les droits du siège (`SceneVoteInteraction.cs:145-152,187-223`). La nouvelle fixture vise une épaule quand le centre est occulté et vérifie l'annulation du bulletin (`GameDayNetworkTests.cs:164-199`). |
| VS-02, badges | **Partiellement fermé** | Coordonnées locales du canvas réel et repli compact (`SceneVoteInteraction.cs:385-415`) éliminent le chevauchement forcé par défaut. Un repli peut encore masquer entièrement le compteur ; voir VS-06 ci-dessous. |
| VS-03, premier geste self | **Fermé dans le code** | `SetSceneTargeting(false)` ne jette plus le prochain delta ; test de retour dès `ApplyLook`, puis blocage de l'angle sortant (`SeatedViewTests.cs:64-82`). |
| VS-04, matrice de preuves | **Ouvert pour QA T3** | Les tests T2 ajoutent obstacle partiel, 199/200/201 ms et géométrie de badges. Deux Players Mac distincts, leurs compteurs convergents à six/douze places et les essais humains demeurent des preuves QA T3 ; cette absence ne bloque pas à elle seule la finition du code T2. |
| VS-05, contraste | **Fermé dans le code, contrôle visuel restant** | `MakeText` ajoute un `Outline` sombre (`SceneVoteInteraction.cs:297-313`). L'efficacité sur les fonds du Player reste à constater en QA visuelle, sans supposer l'approbation artistique du créateur. |

### VS-06 — WARNING historique T2 : le repli compact pouvait cacher un compteur voté

**Fichiers :** `Unity/Assets/Scripts/Multiplayer/SceneVoteInteraction.cs:350-415` ; `Unity/Assets/Tests/PlayMode/GameDayNetworkTests.cs:264-281`

**Problème :** si les huit positions autour d'une tête sont occupées même pour le badge compact, la ligne 410 fait `continue` après avoir désactivé tous les labels à la ligne 353. Une cible ayant des voix, voire le choix personnel, n'affiche alors plus aucun chiffre. Le test à douze places et 150 % n'exige que `shown.Length >= 2`, puis vérifie l'absence de chevauchement parmi ces seuls badges ; il passe donc même si dix des douze compteurs sont cachés. La recherche de place ne vérifie pas non plus que le rectangle retenu reste entièrement dans le canvas, ce qui peut couper un compteur près du bord.

**Correction :** garantir un emplacement visible pour chaque cible avec voix et pour le choix personnel, y compris au repli compact, et borner chaque rectangle dans le canvas. Dans le test dense, comparer les IDs attendus d'après `Ballots`/`OwnVote` aux badges effectivement actifs, puis contrôler chevauchement **et** limites pour tous ces badges. Si la géométrie ne peut pas montrer douze badges simultanément, fournir un regroupement ancré qui conserve tous les chiffres accessibles, sans disparition silencieuse.

## Constats prioritaires

### VS-01 — BLOCKER : le clic peut être refusé alors que le repère vise l'avatar

**Fichier :** `Unity/Assets/Scripts/Multiplayer/SceneVoteInteraction.cs:151-152,173-184,187-210`

**Problème :** `ResolveCenter` établit le focus par intersection du rayon central avec les bounds de l'avatar et teste l'occlusion au point touché. `ActivateFocusedTarget` passe ensuite par `EligibleVisible`, qui exige que le *centre* de ces bounds soit dans le cadre et non occulté. Un avatar partiellement dans le cadre ou derrière un obstacle partiel peut donc être affiché comme cible sous le repère, puis son clic est rejeté sans commande, bien que la partie touchée soit visible. La revalidation utilise une géométrie différente de celle montrée à l'utilisateur.

**Correction :** pour un clic central, recalculer le rayon au moment de l'activation et valider identité, droits et occlusion de son point d'intersection. Réserver le test de visibilité adapté aux cibles parcourues au clavier. Ajouter une fixture avec corps partiellement visible et centre occulté/hors cadre.

### VS-02 — WARNING : les compteurs peuvent se chevaucher et le calcul ignore la taille réelle du canvas

**Fichier :** `Unity/Assets/Scripts/Multiplayer/SceneVoteInteraction.cs:338-381`

**Problème :** `FirstOrDefault` renvoie `0` lorsqu'aucun des sept décalages ne libère une place. Le compteur est tout de même activé à cette position et ajouté à `occupied`, donc l'algorithme ne garantit pas la séparation des étiquettes dans un groupe serré de douze avatars. Le calcul des rectangles emploie toujours `1280×720`, tandis que les ancres suivent le viewport et le `CanvasScaler` peut produire une autre taille logique selon la résolution et le ratio ; il peut ainsi croire à tort que deux compteurs ne se recouvrent pas. Le badge à zéro ou celui du choix personnel peut devenir illisible, ce qui atteint le retour principal demandé par le créateur.

**Correction :** convertir les points projetés dans le rectangle réel du canvas avant de tester les collisions. Représenter explicitement l'absence de position libre et utiliser un repli compact/une autre direction qui conserve le chiffre et le marqueur personnel lisibles. Vérifier une scène à douze places et échelle 150 % avec assertion géométrique.

### VS-03 — WARNING : le premier geste de remontée après le vote sur soi est perdu

**Fichier :** `Unity/Assets/Scripts/Camera/SeatedView.cs:30-35,67-74`

**Problème :** quand la permission de viser soi-même cesse alors que `Pitch > maxPitch`, `SetSceneTargeting(false)` active `suppressNextLook`. `Update` jette ensuite entièrement le premier delta du pointeur. Une impulsion souris d'une image pour remonter la caméra ne fait rien ; le joueur doit effectuer un second geste. Le contrat 03-VOTE-SCENE-PATTERNS § « Soi » exige de conserver l'angle sans saut puis de permettre le retour dès le prochain geste.

**Correction :** ne supprimer le premier delta que lors de la recapture du pointeur. À la sortie du mode self, laisser `SetOrientation` traiter immédiatement les deltas qui ramènent le pitch vers la plage normale, en bloquant seulement ceux qui l'augmentent.

### VS-04 — WARNING : les tests actuels ne couvrent qu'une fraction du parcours revendiqué

**Fichier :** `Unity/Assets/Tests/PlayMode/GameDayNetworkTests.cs:19-60,65-205`

**Problème :** la classe `SceneVoteInteractionTests` contient deux cas de vote par caméra (six et douze places), tous deux sur le client hôte. Le helper injecte un événement souris puis appelle directement `LobbyMenu.Update` par `SendMessage`, ce qui caractérise le routeur, mais ne valide pas l'ordre réel des `Update` Unity ni le clic dans deux Players. Aucun cas de cette classe ne vérifie les bornes 199/200/201 ms, le pending/ACK retardé, le parcours clavier, l'occlusion partielle, la perte de focus/recapture ou la convergence des compteurs sur deux clients graphiques. Les autres fixtures conservent des assertions réseau utiles, sans constituer cette matrice. Ne pas présenter les deux cas ou leurs XML comme validation complète du plan 03-07.

**Correction :** ajouter les tests ciblés sur les chemins non couverts et exécuter la preuve demandée sur deux Players Mac distincts à six puis douze participants, avec captures des compteurs convergents et des exclusions de données nocturnes. Consigner séparément les validations automatiques et les essais humains encore requis.

### VS-05 — WARNING : le mode contraste renforcé ne protège pas les textes de la scène

**Fichier :** `Unity/Assets/Scripts/Multiplayer/SceneVoteInteraction.cs:283-295,318-320,343-351`

**Problème :** repère, retour de choix et compteurs sont des `Text` directement superposés à l'image 3D, sans fond ni contour. Le réglage `HighContrast` les rend blancs, y compris quand un feu, un ciel ou un avatar clair passe derrière. Le chiffre et le marqueur personnel peuvent alors perdre leur lisibilité dans le mode censé l'améliorer ; les réglages d'accessibilité du menu n'assurent pas le même contraste dans cette nouvelle interface.

**Correction :** donner aux badges et au détail un support ou contour contrasté qui reste lisible sur les fonds clairs et sombres, puis vérifier les trois échelles de texte et le mode contraste renforcé sur la scène réelle.

## Points vérifiés sans constat supplémentaire

Le clic de recapture est neutralisé par `CaptureFrame` et `sceneEnteredFrame`; menu, carte et champ de chat bloquent l'entrée de scène. Le délai local emploie bien `> .200` et ne répète pas une pression maintenue. Les compteurs sont tirés de `GameView.Ballots`, avec `OwnVote` distinct ; le départage conserve les bulletins et le dénominateur public, tandis que la succession diurne n'invente pas de compteur. Les vues sans `CanObserveVote` masquent les étiquettes, et la succession nocturne garde son sélecteur nominatif exceptionnel. Ces lectures statiques ne remplacent pas la preuve multi Player ou l'appréciation artistique du créateur.
