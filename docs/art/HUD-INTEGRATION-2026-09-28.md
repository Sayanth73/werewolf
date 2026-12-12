> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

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

référence visuelle validée appliqué aux surfaces et à la typographie (§§12,14,15) : police système centralisée existante, hiérarchie, surfaces légères, contraste fort optionnel, tailles proportionnelles. Les contrôles bloquent le recyclage du geste de choix en clic sur un personnage.

## Sources visuelles

Maquettes : `docs/art/concepts/hud-v01/` et `hud-v02/`. Les quatre images v02 sont conservées séparément. Les PNG générés ne sont pas importés comme faux écrans de jeu.

Accessoires originaux : `tools/blender/build_role_accessories.py`, sources modifiables `art/blender/role-accessories-v01/{wolf-head,mayor-mantle}.blend`. Export de maillages indexés dans `Unity/Assets/Resources/RoleAccessories/`. Première proposition d'apparence, pas un asset final approuvé. Le personnage GLB d'origine et les animations existantes sont conservés.

## Vérification finale locale

Trois itérations dans de vrais Players : v01 révèle des noms trop bas, un chat trop espacé et une barre de phase trop large ; v02 corrige ces points ; v03 réduit le sélecteur Sorcière, renforce le texte du chat sur le pavage clair et affine la tête de loup. Captures finales : `artifacts/art/hud-v03/`.

- Trois parcours Player terminés : Sorcière, Loup-Garou, Voyante ; six sessions TLS locales chacun. Vote, changement/annulation, potion directe, résultat privé, commande `/loup` et retour à la scène éprouvés.
- Revue réelle par root : jour/nuit à 1280×720, texte 100/150 %, vote à 960×540 et 150 %. Les glyphes français et les informations principales restent lisibles. À 150 %, pendant le choix de potion, l'aide secondaire de saisie peut être tronquée ; `T` reste visible et utilisable. Ce point reste à polir.
- EditMode : 138/138 (`20260928T081214Z-337dac37`), dont les commandes privées interdites et l'absence de repli public. PlayMode initial après refonte : 144/144 (`20260928T081324Z-8797fa67`). Sorcière après correction du focus clavier : 2/2 (`20260928T082202Z-56e57418`). Les derniers résultats sont consignés dans `docs/DEMO-HUD.md`.
- Builds Mac arm64 et Windows x64 : `20260928T083530Z-654be410`. Le Player Mac est exécuté ; Windows seulement compilé et empaqueté.

Le choix nocturne de succession utilise désormais un petit sélecteur des noms publics, sans réveiller les avatars : référence01 « Capitaine », référence04 §2. Les règles de succession et la visibilité sont couvertes par les tests existants ; ce nouveau sélecteur n'a pas de capture dédiée dans les trois parcours ci-dessus.

Les cartes utilisent des pictogrammes originaux simples, pas encore les illustrations détaillées des maquettes. Les apparences du maire et du loup sont des prototypes. `/couple` et le tableau de composition demeurent hors de cette livraison. L'approbation esthétique, les essais humains Windows/microphones/Internet et la clôture des phases01-06/05-08/06 ne sont pas déduits de ces tests locaux.
