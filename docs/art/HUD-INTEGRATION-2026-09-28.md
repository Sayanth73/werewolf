# HUD discret — intégration dans Unity

Autorisation : `.planning/DECISION-HUD-DISCRET-2026-09-28.md`.

## Traduction des maquettes

Les grandes fenêtres automatiques d'attribution, de révélation Voyante et de Sorcière sont remplacées par la scène avec ses indications. Échap conserve l'accès volontaire au menu de partie et aux réglages. Le résultat final reste un écran de synthèse.

- Carte personnelle et annonce brève, phase/minuteur, potions Vie/Mort/Passer.
- Fil bas gauche : conversation, attribution, morts, capitaine, vision privée, victime des loups, votes/changements/annulations.
- Saisie avec `T` ou `/` ; Entrée envoie, Échap referme. Hors saisie, Entrée conserve la sélection clavier d'un avatar.
- `/loup`, `/village`, `/morts` respectent les permissions serveur. `/couple` est reconnu mais refusé explicitement en l'absence de couple ; aucune retombée publique. Le couple n'est pas implémenté.
- Noms et nombres de votes au-dessus des personnages ; rappel de ses propres voix en première personne. Le format visuel « N votes » remplace le format technique `n/N · %`, conformément à la maquette ; les bulletins restent inchangés.
- Reconnaissance des loups par pseudo rouge, avec tête de loup la nuit ; maire avec manteau et chaîne. Les apparences sont locales au destinataire autorisé.

## Références et confidentialité

`docs/REFERENCE-LOUPGAROU.md` → `04-visibilite-chats-et-interactions.md` §§1–5 : droits de voir/lire/écrire séparés, loups reconnus par leurs alliés, Capitaine public, retours de vote aux spectateurs autorisés. `02-roles-village-et-liens.md`, Voyante et Sorcière : résultat privé ; vie sur victime des loups ; une potion par tour ; ciblage direct selon la décision utilisateur. Le HUD consomme uniquement les projections `GameView` et les pages de chat déjà autorisées. Les murmures de la Petite Fille restent anonymes.

Apple Design appliqué aux surfaces et à la typographie (§§12,14,15) : police système centralisée existante, hiérarchie, surfaces légères, contraste fort optionnel, tailles proportionnelles. Les contrôles bloquent le recyclage du geste de choix en clic sur un personnage.

## Sources visuelles

Maquettes : `docs/art/concepts/hud-v01/` et `hud-v02/`. Les quatre images v02 sont conservées séparément. Les PNG générés ne sont pas importés comme faux écrans de jeu.

Accessoires originaux : `tools/blender/build_role_accessories.py`, sources modifiables `art/blender/role-accessories-v01/{wolf-head,mayor-mantle}.blend`. Export de maillages indexés dans `Unity/Assets/Resources/RoleAccessories/`. Première proposition d'apparence, pas un asset final approuvé. Le personnage GLB d'origine et les animations existantes sont conservés.

## Vérification en cours

Première compilation et 135 tests EditMode passés. Première passe PlayMode : 140/144 ; quatre attentes de l'ancien parcours modifiées, à rejouer. Première série de captures réelles Sorcière/village dans `artifacts/art/hud-v01/witch` : pouvoir activé et partie poursuivie. Revue ayant entraîné des corrections : noms trop bas, chat trop espacé à 150 %, barre de phase trop large. Les captures v01 documentent cette itération et ne sont pas les preuves finales.
