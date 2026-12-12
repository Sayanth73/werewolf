> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Village médiéval — ciel stylisé et continuité des ruelles

27 septembre 2026, nouvelle itération après le retour « ajoute de l'humain ». Les maisons restent serrées, mais leurs façades suivent maintenant des angles et des retraits différents ; les parcelles ont des profondeurs variables et partagent toujours leurs murs. Les trois ruelles et les commerces distincts sont conservés. La composition générale demeure quadrangulaire ; les écarts sont volontairement à l'échelle des propriétés.

Le sol v7 a été refusé car sa pose semblait encore trop parfaite. V8/v9 ont remplacé les rangées par des pierres polygonales ajustées ; v10 a ajouté un relief doux. Après le retour du créateur jugeant ces effets imperceptibles en v11, la passe de sol v13 ouvre de vrais passages de terre, ajoute des touffes en volume et accentue les bosses et creux hors du cercle. Elle comporte 6 271 pièces de pierre, 465 emplacements dégarnis et 62 touffes. La terre utilise une matière procédurale originale. La géométrie est originale et aléatoire, avec une graine et une version de générateur conservées. Le rendu reste stylisé et l'avis esthétique du créateur est attendu.

Auberge, forge, boulangerie, drapier, grange, étals, puits et traces de vie sont conservés. Les arbres sont surtout derrière les maisons. Les personnages et les mécaniques restent identiques. Les références servent à la densité et à l'organisation uniquement ; elles ne sont pas embarquées comme textures ou assets dans le jeu.

Direction et retours du créateur : `docs/art/VILLAGE-ITERATION-2026-09-27.md` et `docs/art/VILLAGE-BRIEF.md`. Le rendu reste une itération artistique à juger par le créateur ; matériaux et feu restent à polir.

La nouvelle passe ciel/fond conserve ce sol. Quatre façades supplémentaires prolongent les ruelles ; trois couches de collines continues et des massifs boisés remplacent les formes isolées au loin. Le ciel utilise des nuages originaux composés et ombrés, dans une palette plus mesurée.

## Ouvrir

- Aperçu local : `artifacts/release/village-preview/Ouvrir-le-village.command` (double-clic depuis le Finder). Il ouvre le Player ci-dessous avec `--qa-preview`.
- Jeu Mac avec salons habituels : `artifacts/builds/20260927T162457Z-cd43ceb8/macos/WerewolfPhase01.app`.
- Windows x64 : dossier complet `artifacts/builds/20260927T162457Z-cd43ceb8/windows/`. Build contrôlé ; exécution physique sur Windows non réalisée ici.

Dans l'aperçu : souris pour regarder, F1 pour les réglages, 6–12 places, Jour/Nuit, durée 2/5/10 secondes (5 par défaut), Tab/Shift-Tab pour naviguer, Entrée pour activer, Échap pour fermer/reprendre. Le changement de sens de lumière repart de l'état visible. En partie, la période publique du jeu commande directement l'éclairage ; F1 de prévisualisation est désactivé.

## Voir

Captures réelles du Player, aucune image de concept substituée : `artifacts/art/village-preview-v22/`.

- `macos-6-jour-feu.png`, `macos-6-nuit-feu.png` : même axe jour/nuit.
- `macos-6-jour-auberge.png` : porche, balcon, enseigne et façades.
- `macos-6-jour-ruelle.png` : débouché étroit du marché et maisons mitoyennes.
- `village-overview.png` : vue en hauteur prise par la sonde QA pour montrer les îlots. Cette caméra ne constitue pas une nouvelle vue jouable.
- `macos-12-jour-sol.png` : pavés, chaussures, cercle et corps local.
- 48 vues : 6/12 places × jour/coucher/nuit/aube × feu/opposé/ruelle/auberge/forge/sol.
- `dawn-6.mp4`, `dusk-6.mp4`, `dawn-12.mp4`, `dusk-12.mp4` : séquences de vrais rendus, avance déterministe du contrôleur, environ cinq secondes chacune.
- `settings-100.png`, `settings-150.png` : panneau F1 avec les styles `UiStyle` et la police système, inspectés à ces deux tailles.

## Sources et règles préservées

Sources originales : `art/blender/phase01/village-ground.blend`, `village-buildings.blend`, générateurs `tools/blender/build_village.py` et `tools/blender/village_ground.py`, palette `Unity/Assets/Art/Exports/Village/palette.json`. Aucun pack ni texture téléchargée. Les fichiers Blender lourds restent locaux et ignorés par Git ; leurs chemins et SHA-256 figurent dans `art/blender/phase01/provenance.json`. Les FBX et le générateur sont versionnés. Modèles regroupés par matériau, modifiables en Blender ; le générateur conserve les dimensions et placements.

Référence : `docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. La lumière publique et les décors ne modifient pas la visibilité privée, les sièges, le ciblage, les compteurs ou les pouvoirs. Le voile public historique reste seulement un secours lorsqu'aucun contrôleur lumineux n'existe. Les avatars interdits restent désactivés indépendamment de la luminosité.

Apple Design a été lu et appliqué au panneau d'aperçu : hiérarchie, polices système, focus clavier, surfaces communes, texte 100/150 % et transitions interruptibles. Les captures sont un contrôle de lisibilité, pas une approbation artistique.

## Génération et variantes

La génération est faite dans Blender puis intégrée dans le décor Unity. Elle ne redistribue pas le sol à chaque partie et ne touche pas aux sièges réseau. La variante courante est la graine `2709202611`, inscrite dans la provenance avec l'empreinte du générateur.

```sh
/Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup --disable-autoexec --python-exit-code 1 --python tools/blender/build_village.py -- --ground-seed 2709202611
```

Une autre graine produit d'autres tailles, contours, découpes, joints et couleurs. Les zones de passage, l'emplacement des bâtiments et le cercle restent cadrés. Les variantes précédentes et leurs versions du générateur sont conservées dans `artifacts/art/village-sources-v7/`, `village-sources-v8/`, `village-sources-v9/` et `village-sources-v10/`. Une graine reproduit la géométrie avec la même version du générateur ; changer l'algorithme peut changer le résultat.

## Vérifications v9 (historique)

- Export v9 : 439 896 triangles de sol, 437 724 de bâtiments/objets/végétation. 6 735 pièces, 1 021 découpes en deux fragments, 120 plages d'abrasion, 17 pierres absentes comblées et 37 petites touches de mousse. Ces chiffres décrivent le générateur, pas une validation esthétique.
- Pose sans indices de ligne/colonne : cellules partagées issues de points à distances variables, coins tronqués, encoches et petites inclinaisons. Les anciennes bandes parallèles et les reprises découpées en ovales ont été supprimées. Les grandes surfaces restent des matières stylisées ; une apparence photographique n'est pas recherchée.
- Cinq graines distinctes contrôlées sur la géométrie réellement générée, plus répétition de la graine finale : sommets sous zéro, aucune face supérieure inversée, même empreinte géométrique pour la même graine. Rapport `artifacts/art/paving-random-seeds-v9.json`. Les graines alternatives ont un audit géométrique, sans capture ni approbation visuelle revendiquée.
- Variante finale : sommet maximal −1,162 cm, maximum central −1,320 cm. Les dépressions restent localisées ; aucune géométrie interactive de sol n'a été ajoutée. Rapport `artifacts/art/village-layout-audit-v9.json`.
- Architecture conservée de v7 : 41 raccords mitoyens contrôlés sur les vraies arêtes, trois ruelles de 2,4 / 2,4 / 2 m, 35 arbres exclus des empreintes du bâti et du cercle. La construction conserve les contrôles de raccords, passages et enveloppes à chaque génération.
- SeatRingTests final : 1/1, `artifacts/tests/20260927T102537Z-06d6352f/`. Les contrôleurs de jeu, ciblage, données privées, réseau, caméra et UI n'ont pas changé. Les autres campagnes historiques ne sont pas annoncées comme de nouvelles exécutions.
- Deux vrais Players capturés successivement : v8 et v9, 48 vues et quatre séquences lumineuses chacun. Root a inspecté sol, forge, nuit à douze et UI100/150 finale ; relecteur indépendant a comparé v7/v8/v9 et inspecté quatre captures finales, sans défaut matériel gênant établi. Rendus fixes uniquement, pas mesure de fluidité ni avis humain.
- Source finale du sol rouverte et empreinte contrôlée dans Blender : `artifacts/art/village-v9-ground-reopen.log`. Source, graine et hashes sont dans `art/blender/phase01/provenance.json`.
- Builds Mac et Windows réussis ; SHA-256 source commun `67021f1739230a80d2c270589b76df0d6633f2785fb0ced7d5ebfe3a753c686a`. Windows compilé et paquet vérifié, sans exécution physique Windows. Le lanceur d’aperçu pointait sur v9 à cette étape.

Référence préservée et contrôle : chapitre04 §§1–2,5 pour la visibilité privée, les places fixes et la visée/clic ; aucun script métier ou collider de ciblage modifié, géométrie et SeatRing contrôlés. Apple Design §§14–17 : le décor reste sous les pieds, les silhouettes restent lisibles, styles système et texte100/150 inspectés sur les rendus réels.

Les vidéos utilisent une avance lumineuse déterministe, pas une mesure de performance temps réel. La vue en hauteur reste une sonde QA. 01-06, 05-08, la phase 6 et l'approbation esthétique restent ouverts. Les versions précédentes restent conservées comme historique.

## V10 — quelques centimètres de relief, demande du créateur

La même graine et les mêmes 6 735 pierres permettent de comparer uniquement le relief. Deux larges dépressions extérieures suivent les passages ; une dépression beaucoup plus douce se trouve entre feu et pieds. Les surfaces hautes mesurées s'étagent de −9,21 à −1,18 cm (8,03 cm d'amplitude), avec 5,40 cm d'affaissement supplémentaire maximal par rapport à v9. La zone des sièges reste stable. Le lit de joints a été affiné pour suivre les courbes sans recouvrir les pierres. Une première capture v10, avant correction de ce raccord, reste conservée dans `artifacts/art/village-preview-v10-first/`.

Contrôle sur les sources Blender rouvertes : même nombre et mêmes XY des sommets des pierres, feu inchangé dans un rayon de 1 m, différence maximale de 1,69 mm sur les sommets des pierres entre les rayons 2,1 et 4 m (faces basses comprises). Tous les sommets décoratifs du sol restent au-dessus de la terre sous-jacente et sous zéro : minimum −10,74 cm, maximum −1,18 cm. Rapport `artifacts/art/village-relief-audit-v10.json`. Le sol compte 458 616 triangles ; les bâtiments/objets gardent 437 724 triangles.

Le test existant SeatRingTests passe 1/1 sur la première passe v10 (`artifacts/tests/20260927T105726Z-8d155059/`) ; ensuite seuls le raccord du lit de joints et l'amplitude du petit creux central ont changé. Aucun script de jeu, collider, siège ou interface modifié. Cette vérification est ciblée ; les campagnes complètes historiques ne sont pas revendiquées comme rejouées.

Référence et vérification : `docs/REFERENCE-LOUPGAROU.md` puis chapitre04 §§1–2,5, préserver visibilité privée, places et visée/clic. Apple Design §§16–17 appliqués par des contrastes modérés et une inspection dans la vue assise ; les styles UI restent ceux du projet. Le relief est volontairement léger ; son appréciation artistique reste ouverte.

Livraison finale v10 : Mac `20260927T110017Z-6bfb51a8`, Windows `20260927T110138Z-0bc05582`, source commune `e5e6174980decd70f9990019804983ced5bd935b2e72d164ab2b7048760b1ba3`. 48 vues assises et quatre séquences lumineuses capturées dans le vrai Player Mac ; root a inspecté le sol jour6/nuit12, la forge et les panneaux100/150. Le relief reste discret depuis les sièges ; ce contrôle ne constitue pas une approbation esthétique. Windows construit et paquet vérifié, sans essai physique Windows.

## V11 — appliquer tous les conseils recherchés

À la demande explicite du créateur, cette passe conserve le relief doux v10 et applique les cinq axes documentés dans `docs/art/VILLAGE-ITERATION-2026-09-27.md` : usure liée aux usages, intégration terre/pierre, familles de pierres et réparations, contrastes et détails mesurés, jugement depuis les sièges. Les trois routes d'usure relient l'auberge, le marché et la boulangerie ; elles favorisent les pierres arrondies et les joints comblés. Trois réparations regroupent de petits fragments. La mousse se concentre hors des passages. Ces placements sont une adaptation artistique, pas une règle du plugin.

Le générateur produit 4 890 pierres anciennes, 1 848 arrondies et 78 de réparation, soit 6 816 pièces, avec 1 102 découpes, 6 816 raccords de terre au pied des pierres, 144 touches de mousse et 17 absences comblées. Les chanfreins sont moins hauts et les teintes plus proches ; un shader original `Werewolf/VillagePaving` ajoute des nuances discrètes à deux échelles, sans texture téléchargée. Sol : 504 278 triangles ; bâtiments/objets : 437 724. Ces chiffres décrivent le contenu et ne constituent pas un budget de performance validé.

Vérifications de cette passe :

- Source Blender rouverte : tous les sommets contrôlés sont finis, entre −10,7404 et −1,1391 cm, au-dessus de la terre sous-jacente à −12 cm. Rapports `artifacts/art/village-ground-audit-v11.json` et `village-layout-audit-v11.json`. Les sources v10 sont conservées ; la même graine avec le nouvel algorithme ne produit pas exactement les mêmes pierres.
- `SeatRingTests` : 1/1 PlayMode, `artifacts/tests/20260927T112213Z-4980f285/results.xml`. Aucun script métier, collider de ciblage, position de siège ou caméra changé. Les campagnes historiques complètes ne sont pas présentées comme rejouées.
- Vrai Player Mac : 48 vues, quatre transitions, une vue d'ensemble QA et panneaux100/150 dans `artifacts/art/village-preview-v11/`. Root a inspecté sol jour6, forge jour6, sol nuit12 et les deux panneaux ; aucun débordement de texte observé. Le shader est compilé et rendu dans le Player.
- Revue indépendante comparant trois vues v11 à v10 : aucun défaut géométrique gênant visible ; pierres arrondies, zones terreuses, joints enfouis et contours nocturnes moins insistants observables. Personnage prioritaire dans la vue forge. Le lien précis entre l'usure et les trajets reste difficile à lire sur ces cadrages. Quelques arêtes restent éclairées la nuit ; elles ne sont pas déclarées supprimées.

Référence conservée : `docs/REFERENCE-LOUPGAROU.md` puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5, visibilité privée, places fixes et visée/clic. Vérification par périmètre du diff et test des places ; les images seules ne vérifient ni les permissions ni le clic. Apple Design §§16–17 appliqués à la retenue des contrastes et à l'inspection dans le contexte du jeu ; les styles système et textes100/150 existants restent lisibles.

Livraison : Mac `20260927T111918Z-500a4869`, Windows `20260927T112148Z-dad2d2ac`. SHA-256 source commun `690f6046269336138a701c0908c8c8273b19c24948b15b055f0b6bd52e73008e`. Archives Mac `e117d52df73f402703493eba39b858721d3934ab488ba60dfe6cacd115a11649`, Windows `7632db403f13e808dbf8f806b49278ae037ab2285db5137184f17f12acda73b8`. Windows construit et paquet vérifié, sans exécution physique. Le lanceur pointe sur v11. Avis esthétique du créateur, performance finale,01-06 et05-08 toujours ouverts.

## V12 puis V13 — réponse au manque de changements visibles

Le créateur trouve v11 en progrès, mais ne perçoit ni herbe, ni vraie terre, ni usure liée aux passages et considère toujours le sol plat. V12 est une première passe conservée : terre dégarnie et herbe visibles, mais revue indépendante jugeant la terre trop uniforme et le relief encore faible. V13 corrige ces points : terre avec variations de couleur et de normale à plusieurs échelles, herbe plus large et claire, creux et bosses amplifiés hors des appuis, pavés légèrement inclinés/enfoncés. Le plafond global sous zéro a été supprimé dans l'espace libre ; il n'était pas une demande du créateur.

- Sol : 487 958 triangles, 6 271 pièces, 465 emplacements dégarnis, 62 touffes et 438 brins. Bâtiments : 437 724 triangles, architecture inchangée. Sources v11 et v12 archivées dans `artifacts/art/village-sources-v11/` et `village-sources-v12/`. Générateurs originaux `village_ground.py` et `village_grass.py`, mêmes coordonnées et graine2709202611 ; le changement d'algorithme modifie les détails de chaque pierre.
- Relief des surfaces hautes mesuré : −29,30 à +31,98 cm, réparti autour du cercle. Source Blender rouverte, sommets finis, pavage relevé uniquement entre les rayons4,515 et8,064m ; maximum de géométrie du pavage dans le cercle4,35m : −0,662cm. L'herbe est aussi hors de ce cercle. `artifacts/art/village-ground-audit-v13.json` et `village-layout-audit-v13.json`. Ce sont des contrôles géométriques, pas une preuve esthétique.
- `SeatRingTests` PlayMode final : 1/1, `artifacts/tests/20260927T131749Z-edddb85c/results.xml`. Aucun script métier, caméra, siège ou collider de ciblage modifié. Le diff de scène remplace seulement l'instance du décor importé.
- 48 captures finales, quatre transitions, vue d'ensemble QA et panneaux100/150 dans `artifacts/art/village-preview-v13/`. Root a inspecté forge et opposé de jour, sol nuit12 et les deux panneaux. Terre, touffes et relief local près du puits sont lisibles de jour ; la vue basse au centre reste beaucoup plus plane et les contours restent marqués la nuit. Aucun changement d'interface et aucun débordement observé. Pas de prétention à une validation esthétique ni à une nouvelle revue indépendante de v13.

Référence fonctionnelle : `docs/REFERENCE-LOUPGAROU.md` puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5. Conserver positions fixes, rotation, visibilité privée et visée/clic ; contrôles du périmètre et des places ci-dessus. Les captures seules ne testent pas la confidentialité. Apple Design §§16–17 : inspection réelle, avatars prioritaires et correction après rendu ; styles système100/150 conservés.

Paquets finaux : Mac `20260927T131622Z-c4b8ab99`, Windows `20260927T131712Z-316b7881`, SHA source commun `008848d0467bb7aa2f6e6ffc9e94cc87506e1211b34fea3a9db4343dd18d01d6`. Archives Mac `69e222655baa9b9d3b5dfca49c543207d7e1519c753f1f28b686c4b4c91a6eb9`, Windows `f1615ac2eebebc37ebef438ebf9de7074451ba997de4c0b31fc160fdd6cfc0f0`. Windows construit et vérifié comme paquet, sans essai sur PC. Le lanceur local pointait sur v13 à cette étape. Performance finale, avis esthétique,01-06 et05-08 restent ouverts.


## V14–V16 — ciel et fonds de ruelle

Nouvelle demande du créateur après v13 : ciel incompatible avec la DA et arrière-fond peu crédible. Quatre façades prolongent maintenant les axes de rue. Trois reliefs continus, aux valeurs progressivement éclaircies, et 81 couronnes boisées remplacent les anciennes collines sphériques et la couronne d'arbres isolés. Le sol et les premiers îlots conservent leur génération précédente. Sources Blender conservées et hashées dans `art/blender/phase01/provenance.json` ; archive préalable `artifacts/art/village-sources-v13/`.

Trois passes du ciel ont été capturées : v14 trop plat, v15 effet de disques empilés, v16 volumes réunis avec ombrage continu et silhouettes inégales. Nuages et étoiles restent fixes dans le monde ; seule la lumière publique change progressivement. Les nuages restent volontairement simples et leur appréciation artistique est ouverte.

Contrôles :

- Source Blender rouverte : six maillages de fond, sommets finis, relief le plus lointain à174m compatible avec le plan lointain180m et les sièges. Rapport `artifacts/art/village-backdrop-audit-v14.json`.
- Trois ruelles réservées conservées à2,4/2,4/2m ; marge minimale arbres/bâtiments1,098m. `artifacts/art/village-layout-audit-v14.json`. Bâtiments/fond461758triangles, sol487958 ; aucune mesure de performance finale revendiquée.
- 48 vues assises6/12, vue d'ensemble QA, deux panneaux100/150 et quatre transitions dans `artifacts/art/village-preview-v16/`. Root a inspecté ruelle/opposé de jour, ruelle à l'aube, feu de nuit12 et les deux panneaux. Les fins de rue ont désormais une façade lisible ; les collines restent discrètes et majoritairement masquées par les toits depuis les sièges. Pas de débordement de texte observé.
- `LightingTransitionTests` EditMode4/4 : `artifacts/tests/20260927T133446Z-e4c1122a/results.xml`. Filtre `Lighting` PlayMode2/2 (application du ciel et commandes d’aperçu) : `artifacts/tests/20260927T133643Z-108d2200/results.xml`.

Référence : `docs/REFERENCE-LOUPGAROU.md` puis chapitre04 §§1–2,5. Préserver visibilité privée indépendante du ciel, places fixes et visée/clic. Diff vérifié : ajout de décor et palette publique uniquement, aucun contrôleur de ciblage/rôle/réseau modifié. Les captures ne valent pas un nouvel essai de confidentialité. Apple Design §§14,16–17 : pas de déplacement imposé du ciel, contraste subordonné aux avatars, transitions conservées, contrôle réel100/150. Les fonds sont un décor pour la vue assise, pas une nouvelle zone de déplacement.

Livraison Mac/Windows : `artifacts/builds/20260927T133354Z-cbb512d1/`, source commune `aab0082a77967048f3eb363eaf7c7836621a950e00d87f42e7fb2fbe9f465b04`. Archives Mac `d601f84b3af445718239f81d4d83624d3cfd17f482e2d517f9ab4066e5f93418`, Windows `d08c56f67056052b85be786424a4c1f98371d0ecfa963374e0c5daaaeb8f0d34`. Le lanceur local pointe sur cette version. Windows compilé et paquet contrôlé, sans essai physique. Avis esthétique,01-06 et05-08 restent ouverts.


## Nuages v17 — sources Blender originales

Après le rejet du ciel v16 et la demande « réglons les nuages d’abord », quatre sculptures originales remplacent les volumes analytiques. Leurs normales et leur couverture sont exportées en atlas linéaire 2048² ; le shader les éclaire selon le soleil public. Sources modifiables : `art/blender/phase01/clouds-v17/cloud-groups.blend`, générateur `tools/blender/build_cloud_atlas.py`, documentation et audit dans le même dossier. La vignette Blender est une étude de volume ; les captures Player montrent les vraies couleurs du jeu. Aucun asset téléchargé, achat ni ray tracing temps réel.

La palette du ciel, le village, le sol et les contrôleurs de jeu restent ceux de v16. Référence `docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–2,5 : ciel public indépendant des droits de visibilité privée, des sièges et du ciblage. Vérification par périmètre du diff et tests lumineux. Apple Design §§14,16–17 : nuages statiques, contraste contenu, lecture des silhouettes et inspection en contexte ; panneau existant inspecté à 100/150 %, sans débordement observé.

- Atlas : quatre groupes séparés, marges supérieures à 40 pixels, normales unitaires à la tolérance de quantification ; `art/blender/phase01/clouds-v17/atlas-audit.json`.
- Tests : 4/4 EditMode `artifacts/tests/20260927T135739Z-904a9bfe/results.xml` (avant dernière correction des formes), puis 2/2 PlayMode `artifacts/tests/20260927T140830Z-20939fbe/results.xml` sur la version finale.
- Builds Mac/Windows `20260927T140655Z-7acb4b8e`, empreinte source commune vérifiée `a10de48581df9fdc88474f407fe954823cdbd8b1cdbac497162884a4bd130c86`.
- 51 captures et quatre séquences dans `artifacts/art/village-preview-v17/`. Inspection directe des axes feu/ruelle/opposé de jour, feu de nuit, aube et réglages 100/150 %. Le relief des nuages est visible et leur couleur s'assombrit la nuit ; les formes restent sculpturales et statiques. Pas d'approbation esthétique présumée, ni de nouveau budget de performance mesuré.
- Windows compilé et empaqueté, sans exécution physique ici. 01-06, 05-08 et recette humaine restent ouverts.


## V18 — nuages en mouvement

Dérive continue des six groupes, vitesses 0,093 à 0,180 degré/seconde. Formes et palette v17 conservées, soleil et étoiles indépendants. Aucun redémarrage à chaque changement jour/nuit. Référence plugin04 §§1–2,5 : ciel public sans changement de visibilité privée, sièges ni ciblage ; diff limité au shader et à la sonde QA.

Captures réelles `artifacts/art/village-preview-v18/cloud-Day.mp4` et `cloud-Night.mp4` : 121 images à 10 Hz, horodatages de 0 à 12,008/12,009 secondes, intervalle maximal 109 ms ; vidéos à vitesse réelle. Comparaison des images 0 et 120 : dérive visible sur les toits fixes ; lune immobile. Première prise interrompue, seconde complète. Shader compilé Mac/Windows ; aucun nouveau test de règles nécessaire pour cette modification artistique. Source du Player capturé : `a2a8727f41aeccd1a9e5a27f882ec46c4c388b31fa3ebecc7a52d272e57fa3c5`, build `20260927T144125Z-fc7b0343`. Pas d'essai Windows physique ni d'approbation artistique présumée.

**Clarification du créateur : Apple Design s'applique aux interfaces et écritures uniquement. Il ne guide ni ce ciel ni le game design ou la DA 3D.** Règle corrigée dans `AGENTS.md` ; les anciennes mentions historiques trop larges sont remplacées par cette consigne. 01-06/05-08 restent ouverts.

Paquets finaux Mac/Windows `20260927T144625Z-663bf920`, source `d58c8bbf70720ac65d9f7208c85b9c86adda9c67e4c3e674c98b3c6ca01eb64a` vérifiée. Seul delta après capture : `Application.runInBackground = true` dans la sonde QA pour fiabiliser les futures captures. Shader identique à la version capturée.


## Feu v19 — essai animé

Flammes originales en séquence Blender, quatre systèmes de particules, bûches moins brillantes et lumière doucement variable. Deux passes Player ; finale Mac/Windows `20260927T151417Z-1e917e97`, source `dafe607b`. Captures `artifacts/art/village-preview-v19-final/`, vidéos jour/nuit de 20 secondes (201 images à 10 Hz, horodatages réels), trois angles QA exploitables et vue assise contrôlés (la quatrième vue QA est masquée par un banc/avatar). Plus aucun ancien cône visible, quatre systèmes, aucun collider ; 2/2 tests lumière verts sur la première passe. Référence plugin04 §§1–2,5 : visibilité privée et clic préservés, effet public sans dépendance aux rôles. Apple Design ne concerne pas cet effet. Voir `docs/art/FIRE-V19.md`. Pierres et formes des bûches encore simples, base lumineuse forte ; avis esthétique ouvert, Windows non essayé physiquement,01-06/05-08 ouverts.


## Foyer v20 — référence jqarlsson

V19 rejeté, reprise du foyer complet après accord du créateur : cinq bûches originales Blender inclinées et espacées, pierres adoucies, charbon, fissures incandescentes, double déformation des flammes et lumière relevée/adoucie. Première passe trop fermée corrigée après capture. Builds Mac/Windows `20260927T153639Z-d3918804`, source `a5e1cac92391738bf1f66b83d8e4c2b19a2128da8f855e305e2eb37ed2900c9c`, captures `village-preview-v20-final`. Référence plugin04 §§1–2,5 : effet public sans collider, siège/permissions/ciblage conservés. Deux tests lumière passent sur la première passe (`20260927T153504Z-101af22d`), puis corrections visuelles uniquement. Apple Design hors périmètre 3D. Voir `docs/art/FIRE-V20.md`. Pas d'équivalence artistique à la référence ni d'approbation présumée ; les ombres ponctuelles animées de la référence restent absentes. Windows non exécuté physiquement,01-06/05-08 ouverts.

## Feu v21 — réduction demandée

V20 rejeté car trop haut et trop grand. Hauteur des flammes approximativement divisée par deux, montée et largeur réduites. Builds `20260927T161937Z-ab26ecdb`, vidéos réelles dans `village-preview-v21`. Détails et référence plugin04 §§1–2,5 dans `docs/art/FIRE-V21.md`. Aucun changement des interactions ; validation esthétique ouverte.

## Feu v22 — lumière vivante

Petites flammes v21 conservées ; position, intensité et portée de la lampe varient désormais de manière irrégulière et continue. Builds `20260927T162457Z-cd43ceb8`, vidéo réelle dans `village-preview-v22`. Variation sur les pavés confirmée par comparaison temporelle, voir `docs/art/FIRE-V22.md`. Référence plugin04 §§1–2,5 : effet public sans modification des règles/permissions/ciblage. Ombres ponctuelles encore absentes, avis artistique ouvert.
