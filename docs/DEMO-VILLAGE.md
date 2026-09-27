# Village médiéval — itération « vie interrompue »

27 septembre 2026, deuxième implantation après le retour du créateur. La couronne de maisons répétées est remplacée par une auberge à plusieurs volumes et terrasse, une forge, une boulangerie avec four, une maison de drapier, une grange et sa charrette, deux étals et un puits. Les petites maisons restent en retrait. Pains, outils, vaisselle, caisses, sacs et quelques produits tombés suggèrent une activité interrompue, sans PNJ. Le personnage et les mécaniques sont conservés. Le ciel comporte maintenant des masses nuageuses, un horizon boisé, une lune et des étoiles discrètes. Il reste stylisé, sans météo dynamique.

Direction et retour utilisateur : `docs/art/VILLAGE-ITERATION-2026-09-27.md`. Cette livraison propose une nouvelle itération jouable ; elle ne suppose pas l'approbation artistique du créateur. Les matériaux, la végétation et le feu restent des éléments à polir.

## Ouvrir

- Aperçu local : `artifacts/release/village-preview/Ouvrir-le-village.command` (double-clic depuis le Finder). Il ouvre le Player ci-dessous avec `--qa-preview`.
- Jeu Mac avec salons habituels : `artifacts/builds/20260927T083441Z-f05df062/macos/WerewolfPhase01.app`.
- Windows x64 : dossier complet `artifacts/builds/20260927T083551Z-ccf9f4b0/windows/`. Build contrôlé ; exécution physique sur Windows non réalisée ici.

Dans l'aperçu : souris pour regarder, F1 pour les réglages, 6–12 places, Jour/Nuit, durée 2/5/10 secondes (5 par défaut), Tab/Shift-Tab pour naviguer, Entrée pour activer, Échap pour fermer/reprendre. Le changement de sens de lumière repart de l'état visible. En partie, la période publique du jeu commande directement l'éclairage ; F1 de prévisualisation est désactivé.

## Voir

Captures réelles du Player, aucune image de concept substituée : `artifacts/art/village-preview-v4/`.

- `macos-6-jour-feu.png`, `macos-6-nuit-feu.png` : même axe jour/nuit.
- `macos-6-jour-auberge.png` : porche, balcon, enseigne et façades.
- `macos-6-jour-ruelle.png` : plusieurs plans de bâtiments.
- `macos-12-jour-sol.png` : pavés, chaussures, cercle et corps local.
- 48 vues : 6/12 places × jour/coucher/nuit/aube × feu/opposé/ruelle/auberge/forge/sol.
- `dawn-6.mp4`, `dusk-6.mp4`, `dawn-12.mp4`, `dusk-12.mp4` : séquences de vrais rendus, avance déterministe du contrôleur, environ cinq secondes chacune.
- `settings-100.png`, `settings-150.png` : panneau F1 avec les styles `UiStyle` et la police système, inspectés à ces deux tailles.

## Sources et règles préservées

Sources originales : `art/blender/phase01/village-ground.blend`, `village-buildings.blend`, générateur `tools/blender/build_village.py`, palette `Unity/Assets/Art/Exports/Village/palette.json`. Aucun pack ni texture téléchargée. Les fichiers Blender lourds restent locaux et ignorés par Git ; leurs chemins et SHA-256 figurent dans `art/blender/phase01/provenance.json`. Les FBX et le générateur sont versionnés. Modèles regroupés par matériau, modifiables en Blender ; le générateur conserve les dimensions et placements.

Référence : `docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. La lumière publique et les décors ne modifient pas la visibilité privée, les sièges, le ciblage, les compteurs ou les pouvoirs. Le voile public historique reste seulement un secours lorsqu'aucun contrôleur lumineux n'existe. Les avatars interdits restent désactivés indépendamment de la luminosité.

Apple Design a été lu et appliqué au panneau d'aperçu : hiérarchie, polices système, focus clavier, surfaces communes, texte 100/150 % et transitions interruptibles. Les captures sont un contrôle de lisibilité, pas une approbation artistique.

## Vérifications de cette itération

- Génération Blender : 437 052 triangles de sol et 159 988 de bâtiments/objets/végétation (contre 257 706 pour ce second ensemble auparavant). Sources et FBX hashés dans `art/blender/phase01/provenance.json`.
- Plantation : 42 arbres acceptés après contrôle d'une enveloppe englobant toutes les feuilles, distance minimale de 2,885 m à l'empreinte élargie des bâtiments/auvents/murets. Empreinte bâtie la plus proche à 8,281 m du centre, au-delà de la réserve de 6 m. Rapport `artifacts/art/village-layout-audit.json`. Les contrôles portent sur ces volumes conservateurs, pas sur une simulation physique.
- Présentation des rôles/périodes : 8/8, `artifacts/tests/20260927T083154Z-9e8fc23d/`, sur l'implantation v3 avant les seules finitions de géométrie/ciel et l'ajout d'un angle QA.
- Lumières et commandes d'aperçu : 2/2 sur les sources finales, `artifacts/tests/20260927T083638Z-7e896ae2/`.
- Build Metal et Windows : succès sans erreur de shader sur les paquets ci-dessus. Le premier candidat avait échoué sur le nom réservé HLSL `point` ; correction en `samplePosition`, candidat rejeté et reconstruit.
- Revue des premières captures : trous entre les tuiles des croupes corrigés par interpolation correcte des bords et fond de toiture continu. Root et relecteur indépendant ont inspecté la correction dans les vues v4 auberge, feu, forge et nuit à douze. Aucun nouveau défaut bloquant visible établi sur ces vues.
- Root a également inspecté l'aube et les panneaux 100/150 % : libellés français et boutons lisibles, hiérarchie et police système conservées. Les vidéos enregistrent le contrôleur sur 61 images par transition ; ce n'est pas une mesure de performance en temps réel.
- Source bâtiments rouverte dans Blender, empreinte vérifiée : `artifacts/art/village-v4-reopen-verify.log`.
- Les deux paquets ont le SHA-256 source `df26f000c2bafe0749808c442e94cbe56c62c5ecd713a212a98355246e07cf76`. Manifestes et sommes des archives dans chaque dossier de build.

Les tests ne constituent pas une partie entre personnes, un essai microphone, une mesure GPU ou une recette physique Windows. 01-06, 05-08 et la phase 6 restent ouverts. Les preuves et paquets de la première implantation demeurent dans `village-preview-v2` et les SUMMARY historiques.
