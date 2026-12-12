# Assise vivante — essai du 28 septembre 2026

## Intention autorisée

Après le HUD v05, le créateur demande si la position assise est judicieuse et souhaite supprimer l'impression de mannequins. Il autorise un premier essai autonome après la proposition : corriger les appuis, animer discrètement le corps et filmer dans le jeu. L'avis esthétique est encore ouvert.

## Référence et invariants

`docs/REFERENCE-LOUPGAROU.md` puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §5 : emplacement fixe, rotations libres, sélection dans la scène. §§1–2 : visibilité définie par destinataire. Cette animation est une adaptation Unity ; elle ne déplace ni siège ni caméra, ne décide pas du regard du joueur et ne dépend d'aucun rôle secret. Les masques d'avatars restent inchangés.

## Travail réalisé

- Source précédente conservée : `art/blender/phase01/character-seated.blend`. Nouvelle source modifiable : `art/blender/seated-life-v01/character-seated-life.blend`.
- Géométrie, textures et pondérations du personnage fourni conservées. Le personnage ne devient pas pour autant un asset intégralement créé à partir de zéro.
- Bassin reculé de21cm et relevé de8cm par rapport à la pose précédente, pour placer le corps sur l'assise. Pieds replacés par résolution géométrique de la chaîne jambe ; paumes orientées vers les cuisses.
- Séquence de36secondes en boucle : respiration discrète, glissement d'une main, inclinaison puis repos du buste. Courbes fermées, chevilles fixes. Les anciennes deux poses de l'Idle ne produisaient pas une animation continue durable ; l'import Unity n'activait pas la boucle.
- Lecture avec phase et vitesse légèrement différentes par identité, sans toucher au générateur aléatoire du jeu. Aucun déplacement de racine appliqué.
- Direction du regard existante conservée. Le film injecte des orientations de regard pour la démonstration uniquement ; le jeu ne choisit pas automatiquement des personnes à regarder.

## Vérifications

Deux tests PlayMode réussis : `artifacts/tests/20260928T095149Z-70650f5a/results.xml`. Ils échantillonnent le vrai clip importé et contrôlent le buste, les chevilles (tolérance1cm), la stabilité du siège et la désynchronisation déterministe. La mesure Blender des semelles au repos donne environ−3mm/+2mm autour du solz=0. Captures Blender de face, profil et trois-quarts inspectées ; la première passe de mains verticales a été corrigée avant intégration.

Le manifeste `artifacts/art/seated-life-v01/source-files.json` comprend les sources Unity non indexées, contrairement au hash standard de build limité aux fichiers suivis par Git.

## Limites de cette passe

Pas encore de clignements, de bouche articulée ni de gestes liés au vocal. La séquence reste un premier idle de36s, déphasé par personnage ; elle ne constitue pas un répertoire complet de comportements. Ne pas confondre tests de contact et validation artistique. Vérifier en vidéo dans le Player avant de retenir l'assise.

## Livraison locale

Build Mac `20260928T095720Z-2794a1c7`, archive SHA-256 `c23ae655331cbecfe0263095966c9ca9eeb86a89baacc6a673eb37e4c8dcfdc4`. Raccourci de démo HUD actualisé vers cette version qui conserve le HUD v05. Aucun build Windows de cette passe.

Le regard ralentit désormais à l’approche de sa cible (amortissement0,14s), sans changer les limites ni les informations réseau. Neuf tests filtrés Gaze passent : `artifacts/tests/20260928T095654Z-72796415/results.xml`, en plus des deux tests SeatedLife. Film final produit et captures inspectées dans `artifacts/art/seated-life-v01/player-final/personnage-vivant.mp4` ; 36s à24images/s, capture à pas temporel fixe puis lecture à vitesse normale, sans audio. La caméra de contrôle montre d’abord le corps de près puis le cercle ; elle ne remplace pas la caméra du jeu.

## Démo Windows autonome demandée ensuite

Build `20260928T111948Z-3455773a`, option reproductible `python3 tools/unity/build.py --target all --seated-demo`. Le symbole de compilation propre à ce build désactive le démarrage du salon et ouvre le village hors ligne avec six personnages, en journée. Les builds normaux conservent le menu multijoueur. Référence04 §5 : places fixes et rotation de caméra, sans simulation des règles dans cette démonstration artistique.

ZIP à transmettre : `artifacts/release/seated-demo-windows/Demo-personnages-assis-Windows.zip`. Tout extraire et lancer `WerewolfPhase01.exe`. F1 donne accès aux réglages existants6–12/jour–nuit ; Échap ouvre la pause. Compilation Mac et Windows réussie ; démarrage direct et capture vérifiés sur le Mac avec le même symbole, sans argument de mode aperçu. Windows doit encore être exécuté sur un PC. Aucun serveur ni compte requis. Les empreintes et le manifeste complet des sources sont dans le dossier de livraison.
