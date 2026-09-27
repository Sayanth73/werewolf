# Walking Skeleton — Loup-Garou 3D

**Phase :** 01 — Prendre place autour du feu  
**Date :** 2026-09-25  
**Statut :** contrat initial de phase ; plans 01-01 à 01-05 livrés localement, 01-06 ouvert. Les SUMMARY consignent les preuves et limites. La phase entière reste à vérifier. Les clauses initiales « aucune dépendance réseau/cycle » ci-dessous sont historiques : la reprise du 27 septembre raccorde la lumière à la période publique du jeu désormais existant, selon `../../DECISION-REPRISE-VILLAGE-2026-09-27.md`.

## Capacité traversant la pile

Le testeur lance un Player autonome, voit la place depuis un siège et oriente sa vue par la souris. La pile est **scène → entrée → rendu → Player**. API, base de données, authentification et déploiement web sont sans objet ; leur ajout trahirait le périmètre Unity.

## Décisions techniques

| Sujet | Contrat |
|---|---|
| Moteur | Unity 6000.3.17f1, Universal 3D, URP 17.3.0, Test Framework 1.6.0, UGUI 2.0.0. Input System officiel 1.20.0 résolu et verrouillé au plan 01-01. Aucun registre tiers. |
| Projet | `Unity/`, sérialisation texte et .meta visibles/versionnés ; `Library/`, `Temp/`, `Logs/`, `Obj/`, builds et captures exclus de Git. |
| Scène | `Unity/Assets/Scenes/Campfire.unity`, première scène du build. Une seule composition locale, aucune dépendance réseau. |
| Cibles | macOS Apple silicon arm64 Mono et Windows x64 Mono. Deux Build Profiles. Windows Mono Build Support installé ; licence et builds vérifiés au plan 01-01. Player Mac lancé, essai Windows réel encore attendu. Ne pas désinstaller d'éditeur. |
| Art | Sources éditables sous `art/blender/phase01/`, FBX/PNG uniquement sous `Unity/Assets/Art/Exports/`. Rig v02 source intact, 65 os dont 53 déformants et 12 contrôles ; nombre exporté mesuré, pas nécessairement identique. Generic, racine explicite, contraintes cuites. |
| Stockage | Sources existantes lourdes intactes. Avant production, inventaire tailles/SHA-256 et copie de travail nommée ; fichiers lourds non suivis conservés localement, jamais ajoutés globalement. Manifeste léger versionné avec chemin, hash, origine et rapport export ; ne pas prétendre que Git sauvegarde les sources ignorées. Aucune migration LFS ni envoi distant sans besoin établi et autorisation. |
| État | Configuration locale sérialisée ; pas de sauvegarde de partie. Identifiants de sièges 0…N-1 stables pour une configuration. Le changement d'effectif est un outil de test, pas une mécanique de partie. |
| Caméra | Pivot sous SeatAnchor, jamais sous Animator/os. Yaw continu, pitch borné ; avatar externe conservé, tête/cou bornés indépendamment. Corps de première personne séparé, même source, sans tête/torse proximal, expliqué au plan 03. |
| Lumière | Prévisualisation locale indépendante de l'heure réelle ; jour/nuit, aube/coucher continus, durée réglable. Aucun cycle de jeu. |
| Services | Aucun compte/service/achat/plugin nouveau. Auth, hébergement et voix non décidés pour les phases suivantes. |

## Arborescence et contrats publics à créer

- `Assets/Scripts/Runtime/` : composition initiale et rapport Player. Namespace `Werewolf.Phase01`, assembly `Werewolf.Runtime`.
- `Assets/Scripts/Camera/SeatedView.cs` : `ApplyLook(Vector2 delta)`, `SetInputCaptured(bool)`, `Yaw`, `Pitch`, `SeatAnchor`. Entrées injectables sans dépendre d'un périphérique dans les tests.
- `Assets/Scripts/Seating/SeatLayout.cs` : `Create(int count, float radius) -> SeatPose[]` ; `SeatPose` expose `Id`, `Position`, `Rotation`. Invalides refusés, orientation vers le centre.
- `Assets/Scripts/Seating/SeatRing.cs` : `Configure(int count)` ; `Seats` et `LocalSeat` exposés en lecture. Remplacement atomique du cercle, compte validé avant destruction.
- `Assets/Scripts/Camera/LocalBodyView.cs` : rend uniquement le corps local dédié ; aucune rotation du siège ou du personnage externe induite par un tour de caméra.
- `Assets/Scripts/Lighting/LightingPreview.cs` : `TransitionTo(LightMoment target, float seconds)`, `Tick(float deltaSeconds)`, `CurrentState` ; interruption à partir de l'état courant. `LightMoment` = Day/Night ; aube et coucher sont les transitions, pas des règles de jeu.
- `Assets/Scripts/Runtime/PreviewControls.cs` : F1 ouvre/ferme les réglages de test ; N=6…12, boutons Jour/Nuit et durée ; overlay absent à l'ouverture et des captures ordinaires. Input bloqué dans les overlays.
- `Assets/Editor/Phase01Build.cs` : `BuildMac` et `BuildWindows`, builds en dehors de Unity/Assets ; réussite contrôlée par BuildReport et existence des données.
- `Assets/Tests/EditMode/`, `Assets/Tests/PlayMode/` : assemblies explicitement configurées avec TestAssemblies ; tests runtime sans UnityEditor.

Les interfaces nouvelles sont écrites avec les tests de leur tranche, avant leurs consommateurs. Aucun fichier de contrat isolé n'est une tranche utilisateur.

## Commandes contractuelles à réaliser au plan 01

Tous les outils Python utilisent la bibliothèque standard et un Python 3 existant ; pas de pip/npm/cargo. Le lanceur découvre son dépôt via son propre emplacement, passe une liste d'arguments au processus, accepte `UNITY_EDITOR` comme surcharge du chemin 6000.3.17f1 et refuse les chemins hors dépôt pour ses nettoyages. Fermer le projet dans l'éditeur avant batch ; verrou interprocessus, jamais tuer une session utilisateur.

| Commande depuis la racine | Contrat |
|---|---|
| `python3 tools/unity/run_tests.py --platform EditMode --filter SeatLayoutTests` | Exécute le filtre ; `--platform PlayMode` équivalent. Sans filtre, suite complète. Utilise `-batchmode -runTests`, jamais `-quit`. Uniquement EditMode peut employer `-nographics`. Répertoire unique sous `artifacts/tests/<run-id>/`, XML et log neufs. Exige exit=0, XML parsable, total>0, failed=0, tests attendus exécutés et pas tous skipped ; code non nul sinon. |
| `python3 tools/unity/run_tests.py --platform PlayMode --filter CampfireSmokeTests --expect-failure` | Exclusivement RED : exige test exécuté avec assertion métier échouée ; refuse import/compilation erronés, suite vide, réussite et crash. Sauve le même rapport que GREEN. |
| `python3 tools/unity/build.py --target macos` | Ou windows : utilise Phase01Build, crée `artifacts/builds/<id>/<target>/`, manifeste avec architecture, version, SHA-256 et BuildReport sans erreur. Archives macOS conservent structure .app et permissions ; Windows conserve exe, Data, UnityPlayer et autres dépendances générées. `--target all` réalise les deux séquentiellement. |
| `python3 tools/unity/build.py --verify-artifacts artifacts/release/phase01` | Contrôle manifeste, hashes et fichiers complets des deux paquets préparés au plan 06 ; ne prétend jamais valider le lancement. |
| `python3 tools/unity/smoke_player.py --target macos --build-dir <dossier>` | Lance le binaire réel .app avec rendu actif, fenêtre visible, depuis un dossier distinct ; attend le rapport runtime de scène et capture, ferme uniquement son processus ; log neuf et aucune erreur runtime. Ne remplace pas la recette souris/pavé tactile. |

`PlayerEvidence` (plan 01) écrit sous `Application.persistentDataPath/Phase01Evidence/<run-id>` un JSON de plateforme, architecture, build-id, scène et caméra active puis une capture après rendu. Les versions de recette acceptent `--qa-evidence` ; le plan 03 ajoute `--qa-count`, `--qa-yaw`, `--qa-pitch` et le plan 05 `--qa-moment` avec validation, sans HUD visible. Aucun chemin arbitraire de sortie fourni par l'utilisateur. Les captures de recette humaine peuvent aussi utiliser les outils OS. Ne pas automatiser le jugement esthétique par une simple présence de PNG.

## Dépendances et budget

| Plan | Besoin | Produit observable | Checkpoint | Coût de contexte estimé |
|---|---|---|---|---|
| 01 | Éditeur existant, recherche | Player Mac assis contrôlable, premier build Windows, test E2E RED/GREEN | Non ; auth seulement si erreur réelle | 45–50 %, scaffold généré inclus |
| 02 | Player et import URP 01 | Personnage actuel assis et retouche Blender visible dans Unity | Oui, assise après import et roundtrip | 40–50 % |
| 03 | Avatar et banc 02 | Vue corps/360° et exactement 6…12 occupants/bancs | Non | 45–50 % |
| 04 | Cercle 03 | Place pavée, maisons, auberge et profondeur | Non | 40–50 % |
| 05 | Village 04 | Jour/nuit, aube/coucher réglables | Non | 35–45 % |
| 06 | 01…05 | Paquets, preuves et verdict créateur sur art et plateformes | Oui, art puis Windows | 20–30 % hors attente |

Les nombreuses sorties sérialisées/scaffold du plan 01 ne sont pas des sous-systèmes supplémentaires ; il demeure limité à une scène et une interaction. Si le coût réel excède le budget, retourner une proposition de découpage sans enlever d'obligation. Les plans 02…05 livrent chacun leurs imports/raccords dans la scène, jamais seulement des fichiers à brancher ultérieurement.

## Audit des quatre sources

| Source | ID / élément | Plans | Statut |
|---|---|---|---|
| GOAL | Ouvrir le Player Windows/Mac, observer assis le village et personnages | 01–06 | COVERED |
| REQ | PLAT-01 | 01, 06 | COVERED |
| REQ | PLAT-02 | 01, 06 | COVERED |
| REQ | SCENE-01 | 01, 03, 06 | COVERED |
| REQ | SCENE-03 | 03, 06 | COVERED |
| REQ | ART-01 | 02, 04, 06 | COVERED |
| REQ | ART-02 | 02, 04, 06 | COVERED |
| CONTEXT | D-01 moteur/cibles | 01, 06 | COVERED |
| CONTEXT | D-02 DA et références | 02, 04, 06 | COVERED |
| CONTEXT | D-03 personnage actuel assis | 02, 03 | COVERED |
| CONTEXT | D-04 6…12 bancs/places | 03, 06 | COVERED |
| CONTEXT | D-05 originalité, sources, provenance | 02, 04 | COVERED |
| CONTEXT | D-06 moments lumineux locaux | 05 | COVERED |
| CONTEXT | D-07 aube progressive | 05 | COVERED |
| CONTEXT | D-08 coucher progressif | 05 | COVERED |
| CONTEXT | D-09 feu doux, village sombre | 05, 06 | COVERED |
| CONTEXT | D-10 mains/genoux/chaussures | 03, 06 | COVERED |
| CONTEXT | D-11 360° place fixe | 03 | COVERED |
| CONTEXT | D-12 caméra stable | 03 | COVERED |
| CONTEXT | D-13 absence réticule | 01, 03 | COVERED |
| CONTEXT | D-14 auberge/ruelles/place | 04 | COVERED |
| CONTEXT | D-15 intimité et profondeur | 04, 06 | COVERED |
| CONTEXT | D-16 pavés/herbe | 04 | COVERED |
| CONTEXT | D-17 colombages/enduit/pierre | 04 | COVERED |
| RESEARCH | Pin moteur/packages officiels/lock et Input System | 01 | COVERED |
| RESEARCH | Windows Mono absent, licence, build puis lancement OS réel | 01, 06 | COVERED |
| RESEARCH | Copie rig, proxy mesuré, bake FBX Generic, textures/axes/poids | 02 | COVERED |
| RESEARCH | Pivot indépendant, tête bornée, continuité du corps | 03 | COVERED |
| RESEARCH | Layout déterministe N et rayons éprouvés | 03 | COVERED |
| RESEARCH | Lumière continue sans horloge/jeu, exposition nocturne | 05 | COVERED |
| RESEARCH | Edit/Play tests XML frais non vides sans -quit | 01, 03, 05, 06 | COVERED |
| RESEARCH | Mesures triangles/draw calls/mémoire/CPU/GPU à 6 et 12 | 06 | COVERED |
| RESEARCH | Sources lourdes, provenance, absence scripts Blender auto | 02, 04 | COVERED |

Exclusions explicites : réseau/SCENE-04 phase 2, cycle phase 3, rôles/permissions/sommeil phase 4, vocal, yeux indépendants, finitions finales et Steam. Aucune de ces exclusions n'est remplacée par une simulation de rôle.

## Risques restant à éprouver

Licence, module Windows, import Generic et proxy de 80 000 triangles vérifiés aux plans 01-01/02. Masquage local et caméra contrôlés par tests et vrais rendus au plan 01-03 ; souris/pavé tactile physiques et performance finale restent à éprouver. Art non approuvé au stade final ; matériel Windows à relever et Player à lancer sur ce PC. Un échec de build Windows sur Mac conduit à préparer ce même projet sur le PC accessible, sans annoncer PLAT-01 réussi. Si une dépendance nécessite une action humaine réelle, montrer l'erreur et un résultat concret avant de solliciter cette action.
