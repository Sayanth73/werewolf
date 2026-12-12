# Audio v02 — 30 septembre 2026

Le créateur autorise la prise en charge autonome de la liste sonore proposée. Cette passe reste une création originale synthétisée, sans pack téléchargé ni dépense. Une réussite technique ne constitue pas une approbation sonore.

## Référence et comportement conservé

`docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–5,8,10 : visibilité et retours privés, sélection secrète inaudible aux voisins. Les effets s'appuient sur la projection reçue par le client, jamais sur les rôles des autres. `01-cycle-votes-et-victoire.md` : retours sur les événements existants, sans modifier délais, votes, pouvoirs ou gagnants. Les voix et leur routage restent indépendants de ces effets.

## Périmètre

- Ambiance feu/vent/jour/nuit, détails espacés et musique laissant des silences.
- Retours personnels du vote, tours et pouvoirs ; annonces publiques et conclusion de partie.
- Retours locaux des menus, du vocal et des messages admissibles, avec limitation des répétitions.
- Petits pas issus du compteur de contacts de `StandingMotion`, froissement lors des gestes reçus. Sources spatialisées discrètes, jamais la nuit. Consommer les contacts cachés pour ne pas les rejouer au réveil ; arrêter un son devenu interdit.
- Quatre volumes persistants : voix, musique, ambiance, effets. Notifications facultatives. Migration : l'ambiance reprend l'ancien volume effets au premier chargement.

## Interface

Conserver la composition du panneau existant et les maquettes HUD validées ; décision `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`. Aucun changement de HUD de vote, carte ou potion. Les nouveaux réglages se trouvent dans Accessibilité. Contrôle graphique prévu à100/150%, avec captures du Player via `--qa-audio --qa-report <path>`.

## Vérification et livraison

35 WAV originaux générés : `art/audio/README.md` et `asset-report.json`. Aperçu MP3 de42s (montage hors Player). Zéro échantillon écrêté mesuré ; cela ne prouve pas la qualité perçue ni l'absence de répétition audible.

17/17 tests PlayMode exécutés et réussis : `artifacts/tests/20260930T073245Z-a3633b6a/results.xml` (7 audio/foley et10 menus). Le wrapper `run_tests.py` termine avec1 car il compare littéralement le filtre composé avec `|` ; inspection directe du XML :17 exécutés,17 Passed,0 skipped,0 failed, Unity exit0. Aucun échec C# ; ce défaut de comptage du wrapper n'est pas un échec des tests.

Couverture : vote personnel et changements/annulation, déduplication par révision, résultats privés, avertissement seulement si action possible, décès révélés, victoire personnelle/défaite/égalité, indépendance des volumes, silence musical, exclusion du foley nocturne/morts/cachés. Les tests menus vérifient aussi clavier/défilement/texte150%.

Ne pas confondre existence des assets, tests des événements et écoute artistique. Une notification d'invitation Steam native relève de Steam ; ne pas promettre un événement audio dans notre jeu s'il n'est pas exposé. Les rôles hors jalon n'ont pas de pouvoirs inventés pour cette passe.

## Détails de mixage et limites

Feu spatialisé à80% sur le transform `CampfireVfx` lorsqu'il est présent ; fond de vent/insectes/oiseaux non directionnel. Musique :72s à niveau normal, fondu8s, silence16s, retour8s ; baisse à30% pendant la voix détectée. Bruit de décor espacé de20–40s, indépendant des rôles. Chat : notifications pour nouveaux messages Loups/Morts admissibles uniquement, pas pour les annonces publiques ni les pages historiques ; maximum une toutes les0,8s. Les Murmures restent sans notification ajoutée. L'option Notifications coupe les sons sociaux/micro/canal ; le volume Effets coupe aussi les retours de gameplay.

Les bruits des personnages sont volontairement silencieux toute la nuit, y compris pour les loups éveillés. Les invités Steam utilisent les notifications natives de Steam. Pas de nouveau rôle, pas de changement du routage vocal ni de preuve d'une recette Internet entre amis. L'écoute avec plusieurs vrais micros reste à faire.

## Paquets finaux et inspection

Paquets : `artifacts/builds/20260930T073606Z-1d219895/macos/WerewolfPhase01.tar.gz` et `artifacts/builds/20260930T073606Z-1d219895/windows/WerewolfPhase01.zip`, compilés et archives vérifiées. SHA256 Mac `c14011a6851a81da0ace053a45a7c8d12d74cca0ccaa5323df3298f89407f410`, Windows `6293543790d105a6598ae7b5a474852cf1f346eca822de4a39e8292456aa62cd`.

Player Mac exécuté, terminé avec0, sans exception dans le journal. Captures inspectées `artifacts/audio-v02/final/audio-settings-100.png` et `audio-settings-150.png`. Le premier passage avait révélé des boutons tronqués ; largeur corrigée et nouvelles captures inspectées. Les17 tests précèdent cette dernière correction de largeur purement graphique ; le build final et les captures contrôlent cette correction. Les contrôles restent dans le panneau existant ; le HUD validé n'est pas redessiné. Windows compilé, non exécuté. Aucun test de plusieurs micros humains ni approbation artistique.
