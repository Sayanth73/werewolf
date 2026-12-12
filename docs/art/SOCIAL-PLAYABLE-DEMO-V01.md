# Essai social jouable — 28 septembre 2026

Demande : incarner un participant, tourner sur place (pas de marche), parler dans son micro et essayer les gestes pendant une conversation scénarisée de cinq personnages.

## Référence et périmètre

`docs/REFERENCE-LOUPGAROU.md` puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md`, §§1–2,5,8 : places fixes ; visibilité, communication et informations privées restent distinctes. Cette adaptation Unity est une démo sociale hors ligne, sans attribution de rôles ni vote, sans modification des permissions des vraies parties. Aucun nouveau menu ; les maquettes HUD restent inchangées.

## Usage

Ouvrir `WerewolfPhase01.app` du ZIP `artifacts/release/social-playable-v01-mac/Essai-jouable-Loup-Garou-Mac.zip` (Mac Apple Silicon).

- Souris : regarder autour de soi ; le corps accompagne le regard.
- P : pointer dans la direction du regard.
- Y / N : geste oui / non.
- M : couper ou réactiver le micro.
- Échap : libérer la souris ; clic dans le jeu : reprendre le contrôle.
- Cmd+Q : quitter.

Le micro par défaut anime la bouche de l'avatar local par amplitude. Aucun enregistrement, envoi réseau ou retour audio. Les cinq autres avatars utilisent six répliques françaises préparées, une toutes les 5,5 secondes, boucle de 33 secondes. Ils regardent et font des gestes ; ils ne comprennent pas la parole du joueur. Même modèle réutilisé pour cet essai. Les mouvements gardent chaque participant à sa place.

## Réalisation et vérifications

Build Mac arm64 `20260928T212429Z-e6e9e6b3`, option `--social-playable` séparée de l'ancien film automatique et du jeu normal.

Correction du cumul des hauteurs : le ViewPivot de la scène était déjà à 1,48 m et recevait en plus 1,63 m sur sa caméra. La démo place maintenant le pivot à 1,63 m et la caméra à zéro dans ce pivot.

Test PlayMode `SocialPlayableTests.PlayerOwnsEyeLevelViewAcrossConversationTurns` passé : hauteur des yeux, place fixe, caméra non remplacée pendant un changement d'interlocuteur, joueur exclu des voix scénarisées et absence de geste lorsque le pointeur est libéré. Résultats `artifacts/tests/20260928T212413Z-291471d1/results.xml`.

Player réel inspecté : vue à hauteur des personnages, touche P déclenchant le bras visible en première personne. Journal `artifacts/art/social-playable-v01/player-final.log` : `SOCIAL_DEMO_MIC_READY` et `SOCIAL_PLAYER_GESTURE=Point`. L'initialisation du micro est confirmée ; la qualité avec la voix réelle du créateur reste à essayer. Les gestes Y/N sont câblés mais pas vérifiés manuellement dans cette passe. Aucun résultat ne vaut approbation esthétique.
