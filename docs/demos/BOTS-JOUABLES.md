# Démo Mac jouable avec bots — 30 septembre 2026

Demande : essayer les sons existants pendant une partie contrôlée par le créateur, dans les situations maire/loup/sorcière. Aucune modification des sons, des volumes par défaut ou des règles de pouvoir dans cette passe.

Références : `docs/REFERENCE-LOUPGAROU.md`, `reference-plugin/01-cycle-votes-et-victoire.md` §4 (le maire est une fonction élue et départage, sans double voix), `02-roles-village-et-liens.md` §Sorcière, `03-roles-loups-et-solitaires.md` §Loups, `04-visibilite-chats-et-interactions.md` §§1–5,8. Potion puis clic direct selon `.planning/DECISION-SORCIERE-ACTION-DIRECTE.md`. Les bots sont une adaptation de démonstration Unity, pas une mécanique du plugin.

Application distincte de démonstration : lancement direct en scénario loup, trois choix dans le menu pour relancer. Le créateur contrôle son avatar et ses actions ; les cinq autres participants sont des scripts locaux. Aucun ami, Steam ou service externe requis. Écoute TCP limitée à127.0.0.1 sur port éphémère, mêmes sessions et projections autorisées que le jeu.

Contrôles : souris pour regarder, visée/clic pour voter ou cibler, P pour pointer du doigt, Échap pour le menu ; trois boutons pour repartir comme maire/loup/sorcière. Un maire doit être élu dans le scénario dédié. Les scénarios et résultats ne constituent pas une validation de parties Internet.

## Livraison et vérifications

Application Mac arm64 : `artifacts/builds/20260930T082055Z-77b3d2d7/macos/WerewolfPhase01.app` ; archive voisine `WerewolfPhase01.tar.gz`, SHA-256 `c6207493d7f551640ff0a34120aa0a228181d91f01f58976f7f7f3beaadec3f9`. Build réussi, signature locale et bundle contrôlés. Sources de cette passe dans `bot-demo-source-manifest.json`.

- Test PlayMode loopback : 1/1 passé, `artifacts/tests/20260930T082029Z-abdf856f/results.xml`.
- Trois parties automatisées dans ce Player : `artifacts/bot-demo-20260930/{wolf,witch,mayor}/report.json`. Chacune atteint Result avec six participants ; rôle vérifié, vote de loup / potion de vie / élection du maire observés. Les contrôles QA accélèrent uniquement leur horloge et simulent les actions locales ; le lancement normal conserve les délais et laisse les décisions au joueur.
- Contrôle graphique à vitesse normale : menu déroulant avec trois boutons, redémarrage Sorcière → Loup par clic, retour à Scène et nuit visible. Captures automatisées accélérées utiles pour le HUD mais non représentatives des transitions lumineuses complètes.
- Audio : ressources et scripts audio identiques au paquet précédent, empreintes vérifiées dans `audio-unchanged.json`. Aucun réglage de volume modifié.

## Utilisation

Ouvrir l’application : départ automatique en loup, cinq bots locaux. Échap → Menu, descendre jusqu’à « Démo avec bots · nouvelle partie » pour choisir un scénario, puis « Scène » pour revenir au jeu. Raccourcis F6 maire, F7 loup, F8 sorcière (Fn peut être nécessaire sur Mac). Une sélection recommence une partie complète, pas un changement de rôle en cours. Le maire est élu après la première nuit.

Les bots votent, utilisent leurs pouvoirs, tournent le regard, font quelques gestes et envoient des messages textuels. Ils n’ont pas de voix synthétique et ne représentent pas une IA conversationnelle. Les sons du jeu sont présents ; cette démo n’évalue pas le mix avec plusieurs microphones humains. Aucun Steam requis, aucune recette Internet ou Windows revendiquée. Avis sonore et essai humain restent ouverts.

## Correction caméra — 30 septembre, après essai du créateur

Cause : StandingDemo.SetEyeHeight ajoutait 1,63 m à la caméra enfant d’un ViewPivot déjà élevé à 1,48 m : vue à 3,11 m. La hauteur debout est maintenant portée par ViewPivot et la caméra enfant reste à zéro, comme dans la démo sociale en première personne. Référence plugin04 §5 : rotation sur place et ciblage conservés ; hauteur exacte = adaptation Unity.

Nouveau paquet à utiliser : `artifacts/builds/20260930T083058Z-7ecbe1b3/macos/WerewolfPhase01.app`, archive voisine SHA256 `4f268ce7b2ae87dd1305f2c0c42af344fdf07e2ddeee483cc6b8cf814dfd165d`. Test StandingEyeHeightTests passé (1/1) : rotation et trois reconfigurations, aucune accumulation de hauteur. Preuve : `artifacts/tests/20260930T083020Z-e470e432/results.xml`. Player loup complet passé et capture de hauteur inspectée : `artifacts/bot-demo-eye-fix/`. Pas de modification audio.
