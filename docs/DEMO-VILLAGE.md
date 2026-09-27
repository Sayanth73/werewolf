# Village médiéval — première version dans le jeu

27 septembre 2026. Place pavée, 18 bâtiments à colombages dont une auberge avec porche et balcon, deux axes de ruelles avec bâtiments décalés, arbres et tour lointaine. Le personnage, son rig, les bancs, les places et les pouvoirs existants sont conservés. Cette livraison est une première mise en place du décor ; matériaux, variété architecturale, végétation et feu demandent encore une passe artistique. Elle ne revendique pas la fidélité de finition de l'image de concept ni l'approbation esthétique du créateur.

## Ouvrir

- Aperçu local : `artifacts/release/village-preview/Ouvrir-le-village.command` (double-clic depuis le Finder). Il ouvre le Player ci-dessous avec `--qa-preview`.
- Jeu Mac avec salons habituels : `artifacts/builds/20260927T080137Z-3949ea12/macos/WerewolfPhase01.app`.
- Windows x64 : dossier complet `artifacts/builds/20260927T080238Z-c7115479/windows/`. Build contrôlé ; exécution physique sur Windows non réalisée ici.

Dans l'aperçu : souris pour regarder, F1 pour les réglages, 6–12 places, Jour/Nuit, durée 2/5/10 secondes (5 par défaut), Tab/Shift-Tab pour naviguer, Entrée pour activer, Échap pour fermer/reprendre. Le changement de sens de lumière repart de l'état visible. En partie, la période publique du jeu commande directement l'éclairage ; F1 de prévisualisation est désactivé.

## Voir

Captures réelles du Player, aucune image de concept substituée : `artifacts/art/village-preview-v2/`.

- `macos-6-jour-feu.png`, `macos-6-nuit-feu.png` : même axe jour/nuit.
- `macos-6-jour-auberge.png` : porche, balcon, enseigne et façades.
- `macos-6-jour-ruelle.png` : plusieurs plans de bâtiments.
- `macos-12-jour-sol.png` : pavés, chaussures, cercle et corps local.
- 40 vues : 6/12 places × jour/coucher/nuit/aube × feu/opposé/ruelle/auberge/sol.
- `dawn-6.mp4`, `dusk-6.mp4`, `dawn-12.mp4`, `dusk-12.mp4` : séquences de vrais rendus, avance déterministe du contrôleur, environ cinq secondes chacune.
- `settings-100.png`, `settings-150.png` : panneau F1 avec les styles `UiStyle` et la police système, inspectés à ces deux tailles.

## Sources et règles préservées

Sources originales : `art/blender/phase01/village-ground.blend`, `village-buildings.blend`, générateur `tools/blender/build_village.py`, palette `Unity/Assets/Art/Exports/Village/palette.json`. Aucun pack ni texture téléchargée. Les fichiers Blender lourds restent locaux et ignorés par Git ; leurs chemins et SHA-256 figurent dans `art/blender/phase01/provenance.json`. Les FBX et le générateur sont versionnés. Modèles regroupés par matériau, modifiables en Blender ; le générateur conserve les dimensions et placements.

Référence : `docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. La lumière publique et les décors ne modifient pas la visibilité privée, les sièges, le ciblage, les compteurs ou les pouvoirs. Le voile public historique reste seulement un secours lorsqu'aucun contrôleur lumineux n'existe. Les avatars interdits restent désactivés indépendamment de la luminosité.

Apple Design a été lu et appliqué au panneau d'aperçu : hiérarchie, polices système, focus clavier, surfaces communes, texte 100/150 % et transitions interruptibles. Les captures sont un contrôle de lisibilité, pas une approbation artistique.

## Vérifications

- Lumière EditMode : 4/4, `artifacts/tests/20260927T073952Z-fc1cd5fd/` (interruption, valeurs invalides, instantané, nettoyage du ciel en éditeur).
- Raccord aux périodes/permissions : 8/8, `artifacts/tests/20260927T075529Z-aca85864/`, avant les seuls réglages artistiques finaux.
- Cercle dans la scène finale : 1/1, `artifacts/tests/20260927T080359Z-04181849/`.
- Lumières réelles et commandes F1 finales : 2/2, `artifacts/tests/20260927T080415Z-a05c07cd/`.
- Player final contrôlé par l'interface native : F1 ouvre les réglages, Tab atteint Jour/Nuit, Entrée active la transition et Échap referme le panneau. L'essai est une interaction pilotée, pas une recette physique du créateur.
- Source bâtiments rouverte dans Blender et hash vérifié : `artifacts/art/village-reopen-verify.log` ; rapports `ground-export.json`, `buildings-export.json` et `village-build.json`.
- Les deux paquets ont le SHA-256 source `69c4e98e603c2c6e3dbd51d2b3b9fe75ed25cb6730104bd186086694b82ab04d`. Manifestes et sommes des archives conservés dans chaque dossier de build.

Les tests ne constituent pas une partie entre personnes, un essai microphone ou une recette Windows. 01-06, 05-08 et la phase 6 restent ouverts.
