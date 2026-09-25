# Phase 1 : Prendre place autour du feu — Recherche

**Recherché :** 2026-09-25  
**Domaine :** scène Unity 3D autonome, pipeline Blender→Unity, builds de test Windows/macOS  
**Confiance :** ÉLEVÉE pour les API et le périmètre ; MOYENNE pour le résultat visuel, l'export réel du rig et les builds non encore exécutés.

## User Constraints (from CONTEXT.md)

Les blocs ci-dessous sont reproduits verbatim de `01-CONTEXT.md`. [VÉRIFIÉ : dépôt]

<decisions>
## Implementation Decisions

### Bases conservées

- **D-01:** Unity pour Windows et macOS, avec Steam comme destination ultérieure. La version précise du moteur reste à choisir pendant la planification.
- **D-02:** DA médiévale stylisée, expressive et détaillée, à partir de la première planche approuvée. Les essais procéduraux v01 et v02 rejetés ne sont plus la référence du personnage.
- **D-03:** Conserver le personnage actuel de `art/blender/personnage-rig-v02/` comme base et le préparer pour une pose assise naturelle. Le créateur souhaite poursuivre avec ce personnage ; il n'a pas approuvé un asset Unity final ni demandé de recommencer son apparence.
- **D-04:** De 6 à 12 participants, avec exactement autant de bancs individuels et de places que de participants. En phase 1, l'effectif est configuré localement pour les essais. Le nombre 24 était un exemple, pas une capacité demandée.
- **D-05:** Conserver les sources Blender modifiables et la provenance des modèles et textures. Aucun pack ni texture de banque dans le parcours retenu. Le GLB fourni est une exception autorisée pour le prototype : il reste identifié comme base importée, jamais comme un personnage intégralement modelé de zéro.

### Ambiance lumineuse au fil de la partie

- **D-06:** La lumière suit les moments du cycle de la partie : nuit sombre, aube au réveil et jour. Le choix ne porte pas sur une ambiance fixe de crépuscule ; aucun lien avec l'heure réelle de l'ordinateur n'est demandé.
- **D-07:** Le réveil est progressif, en quelques secondes : le ciel s'éclaircit et le soleil apparaît. La durée exacte se règle dans la scène.
- **D-08:** La nuit tombe aussi progressivement en quelques secondes : le soleil descend, le ciel s'assombrit et le feu prend davantage de présence.
- **D-09:** Le feu continue à éclairer doucement le cercle pendant la nuit ; le village reste très sombre autour. L'éclairage du décor ne décide pas ce que voient les joueurs endormis ni les permissions des rôles.

### Vue depuis le siège

- **D-10:** Première personne avec corps visible : en baissant les yeux, le joueur voit ses mains, ses genoux et ses chaussures, comme réellement assis sur le banc.
- **D-11:** Caméra libre à **360°** autour de la place assise, pour regarder tout le village. Le créateur a explicitement choisi cette liberté plutôt qu'une limite fondée sur l'amplitude naturelle du cou. Ne pas remplacer ce choix par une caméra limitée à la rotation de la tête. Le joueur conserve sa place fixe.
- **D-12:** Caméra stable, qui bouge quand le joueur regarde autour de lui. La respiration et les petites animations de l'avatar ne provoquent pas de balancement automatique de l'image.
- **D-13:** Aucun repère permanent au centre de l'écran pendant l'observation. Cette décision ne tranche pas les indicateurs contextuels des votes, pouvoirs et menus futurs.

### Village autour de la place

- **D-14:** Cercle de feu au cœur du village, sur une place entourée de maisons, avec une auberge et des ruelles laissant deviner un village plus grand.
- **D-15:** Place intime, encadrée par les maisons. La profondeur du village reste perceptible à travers les ruelles et les espaces entre les façades ; l'intimité de la place ne signifie pas un village minuscule.
- **D-16:** Sol de pavés anciens et irréguliers, avec un peu d'herbe entre les pierres et sur les bords.
- **D-17:** Maisons à colombages, avec poutres apparentes, enduit clair et soubassements en pierre.

### Choix à résoudre pendant la planification

Ces points sont des décisions techniques ou des réglages encore ouverts, pas de nouvelles préférences artistiques validées :

- Version Unity, rendu adapté aux plateformes, organisation du projet, formats d'export et préparation des matériaux.
- Dimensions, rayon du cercle à 6 et à 12, hauteur des yeux, champ de vision, sensibilité et amplitude verticale. Conserver les choix D-04 et D-10 à D-13 lors de ces réglages.
- Traduire le regard à 360° en une pose plausible de l'avatar, sans rotation impossible du cou, sans traverser le corps avec la caméra et sans perdre la stabilité de la vue. La synchronisation du regard entre joueurs est livrée en phase 2, conformément à SCENE-04.
- Préparer une pose assise confortable depuis le rig debout ; conserver l'apparence du personnage et examiner les déformations des vêtements. Ne pas assimiler l'existence du squelette à une animation prête pour le jeu.
- Sélectionner la version de maillage adaptée, vérifier les animations exportables et mesurer le coût réel de 6 à 12 avatars dans la scène. Aucun objectif de performance chiffré n'a encore été convenu.
- Définir la distribution de test et disposer de preuves de lancement sur Windows et macOS. Une compilation seule ne valide pas le lancement sur la plateforme cible.
- Déterminer le découpage des premiers éléments du décor : feu, banc, sol et façades proches avant enrichissement du reste du village. Les bâtiments précis, leurs dimensions et les plans finaux de placement restent à concevoir dans cette direction.

Aucune délégation générale des décisions produit n'a été exprimée : les réponses « ta reco » valident les options présentées dans leur contexte.
</decisions>

<deferred>
## Deferred Ideas

- Les villageois aux yeux fermés et le rendu de ce que voit un joueur endormi : piste évoquée, expressément laissée pour plus tard. Ne pas choisir implicitement écran noir, paupières visibles ou autre effet.
- Pilotage des éclairages par le cycle de jeu en phase 3 ; droits de vision et prévention des fuites d'informations selon les cinq rôles en phase 4.
- Regards synchronisés en phase 2 ; articulation indépendante des yeux, clignements et expressions faciales détaillées à développer ultérieurement.
- Autres rôles et accessoires, notamment le Chasseur et son fusil ; ils restent hors du premier jalon. Les transformations de loup-garou doivent respecter les observateurs autorisés.
- Finition complète du village, ressources audio finales et publication commerciale Steam après le premier jalon de tests.
</deferred>

<phase_requirements>
## Phase Requirements

| ID | Description vérifiée dans `REQUIREMENTS.md` | Appui de la recherche |
|---|---|---|
| PLAT-01 | Lancement autonome Windows sans Unity | Build Profile Windows x64, module cible, recette sur Windows réel. |
| PLAT-02 | Lancement autonome macOS sans Unity | Build Profile macOS Apple silicon, recette sur Mac. |
| SCENE-01 | Première personne assise fixe et regard libre | Pivot caméra indépendant du rig ; Input System ; vérification en Play Mode. |
| SCENE-03 | 6 à 12 bancs individuels et places, lisibles à 6 et 12 | Génération déterministe locale et captures visuelles depuis le siège. |
| ART-01 | Sources Blender modifiables et réexportables | Source `.blend` préservée, export FBX reproductible, essai de modification aller-retour. |
| ART-02 | Provenance et assets originaux, exception GLB tracée | Manifeste de provenance, textures séparées, aucun pack. |
</phase_requirements>

## Summary

**Recommandation principale :** figer le nouveau projet sur l'éditeur **Unity 6000.3.17f1**, déjà présent sur la machine, avec le modèle **Universal 3D/URP**, Input System et Unity Test Framework. L'inventaire local de cet éditeur confirme `MacStandaloneSupport`, URP **17.3.0** et Test Framework **1.6.0** dans les packages intégrés ; Input System n'y est **pas** intégré et devra être résolu lors de la création du projet. `6000.5.0f1` est aussi installé, mais sans PlaybackEngine ; il n'apporte ici aucun avantage établi. Vérifier le numéro exact dans `ProjectSettings/ProjectVersion.txt` dès la création et conserver le lock des packages. [VÉRIFIÉ : inventaire local transmis par l'orchestrateur ; CITÉ : [Unity URP](https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/universal-render-pipeline/introduction/installing-and-configuring-urp/creating-a-urp-project)] [RECOMMANDATION]

Le rig Blender a **65 os, dont 53 de déformation et 12 de commande** ; la tête/cou bougent déjà, les yeux ne bougent pas séparément et les épaules du gilet peuvent s'étirer. Le modèle source a 867 355 sommets et une version allégée est conservée. Il faut produire une *copie de travail* assise, une variante de jeu mesurée et des clips FBX où l'effet des contraintes est cuit dans les os déformants ; ce résultat doit être contrôlé dans Unity, car l'export n'est pas encore validé. [VÉRIFIÉ : `art/blender/personnage-rig-v02/README.md` ; CITÉ : [API FBX Blender](https://docs.blender.org/api/main/bpy.ops.export_scene.html)]

La phase valide une **scène autonome** et son flux de création. Aucun salon, réseau, règle, chat, vocal ou Steam n'est nécessaire ici. La visibilité liée aux rôles et la synchronisation du regard arrivent plus tard. [VÉRIFIÉ : `01-CONTEXT.md`, `REQUIREMENTS.md`, `ROADMAP.md`]

## Architectural Responsibility Map

| Capacité | Tier principal | Secondaire | Responsabilité |
|---|---|---|---|
| Caméra, entrée, bancs, lumière | Client Unity local | — | Prototype déterministe dans un Player autonome. [RECOMMANDATION] |
| Personnage, décor et textures | Sources Blender | Import Unity | Sources révisables et exports de jeu séparés. [VÉRIFIÉ : parcours du dépôt] |
| Build Windows/macOS | Unity Editor et modules | OS cible | Compiler puis lancer et observer sur chaque plateforme. [CITÉ : [Unity builds](https://docs.unity.com/en-us/engine/6000.3/manual/building-and-publishing/building-introduction)] |

## Project Constraints (from AGENTS.md)

- GSD interactif, une étape à la fois ; aucun code Unity, lancement d'implémentation ou installation sans demande de phase. [VÉRIFIÉ : `AGENTS.md`]
- Unity Windows/macOS ; Steam ultérieur. Cinq rôles et 41 exigences déjà approuvés ; ne pas redemander lumière, vue assise, village. [VÉRIFIÉ : `AGENTS.md`]
- DA médiévale stylisée, sources Blender conservées, aucun pack ni texture de banque ; apparence publique neutre quant aux rôles. [VÉRIFIÉ : `AGENTS.md`]
- Le GLB fourni demeure une base importée autorisée, non un modèle créé entièrement de zéro ni un asset final approuvé ; repartir du rig v02 et préserver ses versions sources. [VÉRIFIÉ : `AGENTS.md`]
- Recherche ciblée ; planification Astra high ; pas de multiplication d'agents. [VÉRIFIÉ : `AGENTS.md`]

## Standard Stack

| Élément | Pin / version | Usage | État |
|---|---|---|---|
| Unity Editor | **6000.3.17f1** | Projet et builds | Installé selon inventaire orchestrateur ; recommandation de pin exact. [VÉRIFIÉ : inventaire orchestrateur] |
| Universal Render Pipeline | **17.3.0** intégré à 6000.3.17f1 ; figer la résolution effective dans `Packages/manifest.json`/`packages-lock.json` | Rendu stylisé Windows/macOS | Package présent localement ; le template URP est documenté. [VÉRIFIÉ : `package.json` local transmis par l'orchestrateur ; CITÉ : [Unity URP](https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/universal-render-pipeline/introduction/installing-and-configuring-urp/creating-a-urp-project)] |
| `com.unity.inputsystem` | **1.20.0** annoncée pour 6000.3 ; résolution effective à confirmer | Souris/clavier et actions de regard | Package officiel, **non intégré** à l'éditeur installé ; l'ajouter au projet pendant l'exécution. [VÉRIFIÉ : inventaire local ; CITÉ : [Unity Input System](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-safe/com-unity-inputsystem)] |
| Unity Test Framework | **1.6.0** intégrée à 6000.3.17f1 ; figer la résolution effective dans le lock | Tests Edit/Play | Package présent localement. [VÉRIFIÉ : `package.json` local transmis par l'orchestrateur ; CITÉ : [Unity testing](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/test-framework-introduction)] |
| Unity UI (`com.unity.ugui`) | **2.0.0** intégrée à 6000.3.17f1 | Éventuels contrôles locaux de prévisualisation | Pas de besoin d'un plugin d'interface supplémentaire pour cette phase. [VÉRIFIÉ : `package.json` local transmis par l'orchestrateur ; RECOMMANDATION] |
| Blender + export FBX natif | Version Blender du fichier source à relever au premier ouvrant | Auteur des assets et clips | Pas de plugin tiers nécessaire. [CITÉ : [API FBX Blender](https://docs.blender.org/api/main/bpy.ops.export_scene.html)] |

**Légitimité des packages :** seuls des packages `com.unity.*` documentés par Unity et le FBX natif Blender sont recommandés. Aucun package npm/PyPI ni plugin payant à installer. Leur disponibilité *dans le projet créé* reste à confirmer via Package Manager et lock ; le contrôle `slopcheck` ne s'applique pas à ce registre Unity. [CITÉ : sources officielles ci-dessus]

## Architecture Patterns

```text
Input System → orientation caméra (yaw 360°, pitch borné) → rendu première personne
                                ↘ projection de regard naturelle du rig (bornée)
Configuration locale 6…12 → disposition des places → bancs et avatars de démonstration
Prévisualisation jour/aube/nuit → soleil + ciel + ambiance + feu → rendu URP
Sources Blender → FBX/PNG exportés → import Unity → prefabs/scène → profils Mac/Windows
```

**Découpage recommandé :** `Assets/Scenes`, `Assets/Scripts/Camera`, `Assets/Scripts/Seating`, `Assets/Scripts/Lighting`, `Assets/Art/Exports`, `Assets/Prefabs`, `Assets/Tests/{EditMode,PlayMode}`, `Assets/Settings/BuildProfiles`. Les `.blend` et la provenance restent sous `art/blender/` ; seules les données exportées nécessaires au jeu entrent dans `Assets`. [RECOMMANDATION ; VÉRIFIÉ : `docs/art/ASSET-WORKFLOW.md`]

**Caméra et pose.** Fixer l'origine de la caméra au siège, hors de la chaîne animée : l'idle et le souffle ne déplacent donc pas son transform. Stocker un yaw de vue sans borne et un pitch limité pour éviter de voir à travers le torse. Montrer mains, genoux et chaussures en baissant les yeux, en réglant near clip, masque/visibilité de la tête locale et pose. Pour la représentation externe, répartir un angle *borné* entre tête, cou et éventuellement haut du corps. Au-delà de cette amplitude naturelle, **la caméra peut continuer à tourner sans imposer un yaw de 360° au cou ou au corps assis**. Prototyper le masquage de la tête locale et les solutions de continuité visuelle du corps ; vérifier depuis la vue du joueur et depuis une vue externe. Aucun pivot complet du corps sur le banc n'est présumé. [RECOMMANDATION ; VÉRIFIÉ : D-10 à D-12 et limites du rig v02]

**Lumière.** Des états locaux jour, aube, nuit pilotent progressivement le soleil directionnel, le ciel/ambiance, le feu ponctuel et une exposition URP réglée avec prudence. Un simple lerp vers la nuit ne garantit pas la « vraie nuit » : vérifier le résultat depuis le siège, notamment les façades sombres et la lisibilité douce du cercle. Aucun lien au cycle de partie en phase 1. [RECOMMANDATION ; CITÉ : [Unity lighting](https://docs.unity.com/en-us/engine/6000.3/manual/lighting-overview/lighting-light-sources/components/lighting)] ; VÉRIFIÉ : D-06 à D-09]

**Bancs.** Une fonction locale reçoit le nombre 6…12 et instancie exactement ce nombre de bancs individuels avec points de siège sur un cercle ; choisir le rayon par essai visuel à 6 et 12. Ne pas figer les dimensions du décor avant ces vues. [RECOMMANDATION ; VÉRIFIÉ : SCENE-03]

**Export.** Dupliquer la source Blender, poser et corriger la version assise, choisir le maillage allégé après contrôle de silhouette, appliquer une échelle/axes conventionnels et produire un FBX avec os déformants et clips cuits. Paramètres candidats : `use_armature_deform_only=True`, `add_leaf_bones=False`, `bake_anim=True`; inspecter le résultat car des parents non déformants peuvent rester nécessaires et les paramètres réels dépendent de la hiérarchie. Préserver les textures en fichiers séparés, reconstruire les matériaux URP et vérifier UV, normales, transparence, orientation et échelle dans Unity. `Generic` avec racine explicite est le premier import à essayer pour ce rig sur mesure ; passer `Humanoid` seulement si une raison de retargeting et une correspondance d'avatar validée apparaissent. [CITÉ : [Blender FBX](https://docs.blender.org/api/main/bpy.ops.export_scene.html), [Unity Generic Rig](https://docs.unity.com/en-us/engine/6000.0/manual/assets-and-media/asset-types/models/importing/fbximporter-rig), [Unity Model Import](https://docs.unity.com/en-us/engine/6000.6/manual/assets-and-media/asset-types/models/importing/importing-model-files)] [RECOMMANDATION]

## Don't Hand-Roll

| Besoin | Employer | Motif |
|---|---|---|
| Entrées souris/clavier et remappage futur | Input System Unity | Flux d'actions officiel. [CITÉ : [Unity Input](https://docs.unity.com/en-us/engine/6000.0/manual/input/introduction)] |
| Rendu multiplateforme et post-traitement courant | URP et ses réglages/Volumes | Pipeline officiel prêt pour nouveau projet. [CITÉ : [Unity URP](https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/universal-render-pipeline/introduction/installing-and-configuring-urp/creating-a-urp-project)] |
| Tests d'assemblage et de scène | Unity Test Framework | Edit et Play Mode intégrés. [CITÉ : [Unity testing](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/test-framework-introduction)] |
| Animation exportable | Bake FBX Blender | Les contraintes et contrôles Blender doivent être convertis en transformations d'os exportées. [CITÉ : [Blender FBX](https://docs.blender.org/api/main/bpy.ops.export_scene.html)] [RECOMMANDATION] |

## Common Pitfalls

| Risque | Signe | Vérification prescrite |
|---|---|---|
| Import direct de `.blend` ou confiance dans un FBX visuellement non contrôlé | Textures perdues, scale/axes, os ou clips inattendus | FBX + textures séparées ; comparaison pose et frames clés Blender/Unity. [CITÉ : [Unity Model Import](https://docs.unity.com/en-us/engine/6000.6/manual/assets-and-media/asset-types/models/importing/importing-model-files)] |
| Confondre cible/IK Blender et rig runtime | Tête fixe, mains déplacées, clips vides | Bake des mouvements, inspection hiérarchie et déformations en Unity. [RECOMMANDATION ; VÉRIFIÉ : rig v02] |
| Importer le maillage source à 867 355 sommets sur 12 avatars sans mesurer | Temps d'import et coût GPU/skin élevés | Utiliser la variante allégée candidate ; mesurer triangles réellement importés, draw calls, mémoire et fréquence sur Mac puis Windows ; **~80 k triangles est une hypothèse de proxy, pas une cible validée ni une mesure actuelle**. [VÉRIFIÉ : rig v02 ; ASSUMÉ : proxy ~80 k] |
| Parent caméra sous la tête animée | Image oscillante et traversée du visage | Pivot indépendant, test d'idle et regard vertical. [RECOMMANDATION ; VÉRIFIÉ : D-12] |
| Ciel/ambiance trop clairs à minuit | Village encore lumineux | Captures jour/aube/nuit, contrôle d'exposition et d'ambiance. [RECOMMANDATION ; VÉRIFIÉ : D-09] |
| Se contenter du succès du build | Player absent, quarantined, architecture erronée, défaut graphique Windows | Lancement sur OS cible par un testeur ; conserver captures et logs. [RECOMMANDATION ; VÉRIFIÉ : PLAT-01/02] |

## Code Examples

Ces extraits sont des **patrons de plan**, non du code déjà présent. [RECOMMANDATION]

```csharp
// Angle de vue local indépendant du squelette ; appliquer yaw au pivot et pitch à la caméra.
viewYaw += lookDelta.x * sensitivity;
viewPitch = Mathf.Clamp(viewPitch - lookDelta.y * sensitivity, minPitch, maxPitch);
cameraPivot.localRotation = Quaternion.Euler(0f, viewYaw, 0f);
cameraTransform.localRotation = Quaternion.Euler(viewPitch, 0f, 0f);
// La pose d'avatar externe dérive ensuite d'une version bornée de ce regard.
```

```python
# Source API : https://docs.blender.org/api/main/bpy.ops.export_scene.html
bpy.ops.export_scene.fbx(filepath=export_path,
    use_selection=True, object_types={'ARMATURE', 'MESH'},
    use_armature_deform_only=True, add_leaf_bones=False,
    bake_anim=True, axis_forward='-Z', axis_up='Y', embed_textures=False)
```

## Environment Availability

| Dépendance | État constaté | À confirmer avant exécution |
|---|---|---|
| Mac Apple M5, arm64, macOS 26.5.1, 16 Go et 177 Go libres | Inventaire transmis par l'orchestrateur. [VÉRIFIÉ : inventaire orchestrateur] | Capacité effective après imports et caches Unity. |
| Unity Hub, Editor 6000.3.17f1 et 6000.5.0f1 | Installés ; **6000.3.17f1 a `MacStandaloneSupport` mais pas `WindowsStandaloneSupport` ; 6000.5.0f1 n'a aucun PlaybackEngine**. [VÉRIFIÉ : inspection locale orchestrateur] | Ajouter seulement le module Windows Mono à 6000.3 pendant l'exécution autorisée ; ne pas choisir 6000.5 pour les builds actuels. |
| Module Windows Mono pour 6000.3.17f1 | Listé dans `modules.json`, taille annoncée **382 687 220 octets** ; **non installé**. [VÉRIFIÉ : inspection locale orchestrateur] | Ajout du module et premier build Windows lors de l'exécution ; licence Unity active **non vérifiée**. |
| Blender | Sources `.blend` existantes, aucune exécution dans cette recherche. [VÉRIFIÉ : dépôt] | Version binaire et possibilité d'ouvrir/exporter ces sources. |
| Windows x64 de recette | **PC Windows de test accessible, confirmé par l'utilisateur**. [VÉRIFIÉ : confirmation utilisateur transmise par l'orchestrateur] | Préciser méthode de transfert et conserver preuve du lancement sur ce PC. |

**Build recommandé :** deux Build Profiles versionnés ; macOS Apple silicon sur le Mac disponible, Windows x64 après ajout du **Windows Mono Build Support** listé mais absent. Mono est le choix initial pour ces builds de test : Unity le documente sur ces deux plateformes et l'itération est plus rapide ; IL2CPP reste envisageable plus tard, mais Windows IL2CPP exige des outils C++/SDK Windows à ne pas supposer disponibles sur ce Mac. La licence Unity active et la réussite du build sont à constater pendant l'exécution. Si l'objectif s'étend aux Mac Intel, décider alors d'un build Universal et d'un test Intel. [VÉRIFIÉ : inventaire local orchestrateur ; CITÉ : [Unity backends](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/compilation-and-code-reload/script-compilation/backends/intro), [Windows requirements](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/windows/requirements-and-compatibility), [Unity Build Profiles](https://docs.unity.com/en-us/engine/6000.3/manual/building-and-publishing/build-settings/build-profiles), [macOS build](https://docs.unity.com/en-us/engine/6000.5/manual/platform-specific/apple-mac/macos-delivery/macos-building)] [RECOMMANDATION]

## Validation Architecture

**Cadre :** Unity Test Framework inclus ; aucun projet Unity/test n'existe encore. Les commandes s'appliqueront **après** la création du projet dans une phase d'exécution autorisée. `-runTests -batchmode -testPlatform EditMode|PlayMode -testResults …` est documenté ; ne pas ajouter `-quit`, que la référence de Unity indique incompatible avec les tests en cours. Lire le XML et le log, pas seulement le code de sortie. [VÉRIFIÉ : dépôt ; CITÉ : [Unity CLI tests](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/test-framework-introduction/reference-command-line)]

| Exigence | Contrôle automatisé significatif | Contrôle visuel/humain |
|---|---|---|
| SCENE-01 | Play Mode : position caméra constante après idle ; yaw cumulatif >360° ; pitch limité ; mouvement du regard sans translation du siège. | Corps visible en baissant les yeux, pas de découpe visage/corps, pas de réticule permanent, sensation de stabilité. |
| SCENE-03 | Edit Mode : pour chaque entier 6…12, exactement N bancs et N points distincts ; Play Mode : configuration réelle à 6/12. | Captures depuis siège à 6 et 12 : chaque personnage/place repérable, place intime et ruelles lisibles. |
| D-06…D-09 | Play Mode : transitions atteignent jour/aube/nuit, monotones aux points principaux et sans valeurs hors bornes. | Captures des trois états et du passage ; nuit réellement sombre, feu doux, aucun saut de ciel/exposition. |
| ART-01/02 | Contrôle des exports et manifeste de provenance ; modification témoin d'une source puis réexport observé. | Comparer silhouette, pose assise, UV, matériaux, vêtements et regard aux rendus Blender/concepts approuvés. |
| PLAT-01/02 | Build report sans erreur par profil ; archive complète des fichiers de Player. | Lancer **sur le PC Windows x64 accessible** puis **sur le Mac Apple silicon**, avec l'éditeur Unity fermé et sans dépendance à celui-ci ; contrôler entrée, scène, 6/12 et captures/logs de chaque OS. Nul besoin de désinstaller Unity sur le Mac de développement. |

**Wave 0 :** créer assemblies tests Edit/Play, scène de validation minimale et emplacement des résultats XML/logs. La commande type est `Unity -batchmode -projectPath <projet> -runTests -testPlatform EditMode -testResults <résultats.xml> -logFile <journal.log>` ; répéter avec `PlayMode`. Le binaire exact vient de l'installation 6000.3.17f1 constatée à ce moment. [CITÉ : [Unity CLI tests](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/test-framework-introduction/reference-command-line)]

## Security Domain

La phase ne traite ni authentification, session, permission de rôle, réseau ni données secrètes. Le domaine pertinent est **la provenance et l'intégrité des assets** : conserver l'origine du GLB fourni, ne pas intégrer de pack/texture externe, et éviter l'exécution automatique de scripts Blender fournis avec un fichier. Les contrôles ASVS V2/V3/V4/V6 ne s'appliquent pas à cette scène locale ; V5 se limite ici à borner les entrées de configuration (6…12) et les angles caméra. Ces qualifications concernent **cette phase**, pas le futur jeu multijoueur. [VÉRIFIÉ : `AGENTS.md`, `01-CONTEXT.md`, `art/blender/personnage-rig-v02/README.md` ; RECOMMANDATION]

## Assumptions Log

| # | Hypothèse | Impact si fausse |
|---|---|---|
| A1 | Un proxy d'environ 80 k triangles pourrait suffire au personnage assis. [ASSUMÉ] | Silhouette dégradée ou performance mal évaluée : choisir après mesures et revue visuelle, jamais comme exigence imposée. |
| A2 | Un build Windows x64 Mono réussira sur ce Mac après ajout du module identifié. [ASSUMÉ] | Vérifier par un vrai build ; si échec, produire sur le PC Windows ou adapter le poste de build. |
| A3 | Le rig Generic accepte un export déformant réduit sans anomalie. [ASSUMÉ] | Adapter hiérarchie/paramètres après aller-retour Blender→Unity. |

## Open Questions

1. **Activation et builds :** licence active non vérifiée ; `MacStandaloneSupport` présent et `WindowsStandaloneSupport` absent sur 6000.3.17f1. Ajouter le module Windows Mono identifié pendant l'exécution, puis faire les premiers builds et essais.
2. **Recette Windows :** PC accessible confirmé ; définir transfert et collecter les preuves de lancement. Une compilation Mac ne vaut pas lancement Windows.
3. **Mesh et animations :** triangulation, clips assis/idle/regard et matériaux exportés demandent un vrai essai Unity ; le rig actuel prouve des mouvements Blender, pas leur qualité en jeu.
4. **Stockage :** source rig v02 ≈657 Mo selon `du` local. Garder `.blend` et provenance versionnés selon la règle du dépôt ; décider Git LFS ou dépôt d'assets seulement avec un inventaire global et une contrainte d'hébergement avérée. Ne pas dupliquer les `.blend` lourds dans `Assets/`, ni versionner `Library/` ou les builds de test. [VÉRIFIÉ : `du`, parcours du dépôt ; RECOMMANDATION]

## Sources

Sources officielles consultées le 2026-09-25 :

1. [Unity 6000.3 — Creating a URP project](https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/universal-render-pipeline/introduction/installing-and-configuring-urp/creating-a-urp-project).
2. [Unity 6000.3 — Input System package](https://docs.unity.com/en-us/engine/6000.3/manual/packages-list/packages-all/pack-safe/com-unity-inputsystem).
3. [Unity — Generic Rig import settings](https://docs.unity.com/en-us/engine/6000.0/manual/assets-and-media/asset-types/models/importing/fbximporter-rig).
4. [Blender — FBX exporter API](https://docs.blender.org/api/main/bpy.ops.export_scene.html).
5. [Unity — Importing a model](https://docs.unity.com/en-us/engine/6000.6/manual/assets-and-media/asset-types/models/importing/importing-model-files).
6. [Unity 6000.3 — Build Profiles](https://docs.unity.com/en-us/engine/6000.3/manual/building-and-publishing/build-settings/build-profiles).
7. [Unity 6000.3 — Scripting backends](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/compilation-and-code-reload/script-compilation/backends/intro) et [Windows requirements](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/windows/requirements-and-compatibility).
8. [Unity 6000.5 — macOS build](https://docs.unity.com/en-us/engine/6000.5/manual/platform-specific/apple-mac/macos-delivery/macos-building).
9. [Unity 6000.3 — Test Framework CLI](https://docs.unity.com/en-us/engine/6000.3/manual/scripting/test-framework-introduction/reference-command-line).

**État des sources :** les pages Unity consultées portaient des mises à jour récentes dans leurs résultats, mais certaines pages d'import sont publiées sous d'autres versions 6000.x ; leurs réglages précis devront être revérifiés dans l'Inspector de l'éditeur pin avant de les automatiser. [VÉRIFIÉ : pages officielles]

## Metadata

- **Stack :** ÉLEVÉE pour les packages intégrés URP 17.3.0, UTF 1.6.0 et UGUI 2.0.0 ; MOYENNE pour Input System 1.20.0 et la résolution effective dans un projet encore inexistant.
- **Architecture :** MOYENNE ; caméra et découpage sont des recommandations à valider en prototype.
- **Export et plateformes :** MOYENNE ; procédures officielles connues, résultat local et Windows pas encore observés.
- **Valable jusqu'au :** 2026-10-25 pour les choix de plan ; relire les notes de version si le projet démarre plus tard.
