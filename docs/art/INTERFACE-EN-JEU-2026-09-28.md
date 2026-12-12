> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Interface en jeu — intention du créateur et références Squeezie

Statut : discussion et mémorisation uniquement, 28 septembre 2026. Aucune autorisation d'implémenter cette refonte à ce stade. Ne pas transformer les points ouverts ci-dessous en choix approuvés. Cette note doit être relue avant toute future refonte du HUD.

## Intention prioritaire

Le créateur trouve les grandes fenêtres de la démo trop envahissantes. Pendant la partie, garder le village, le feu et les personnages comme vue principale. Informations et interactions ordinaires intégrées à la scène et à un fil discret en bas à gauche. Ne plus ouvrir automatiquement un grand panneau pour annoncer ou lire chaque événement. Les menus de salon/réglages hors de cette discussion ne sont pas supprimés par cette intention.

référence visuelle validée déjà lu : appliquer hiérarchie, retours lisibles, sobriété et typographie §15 à cette interface discrète. Le skill n'impose pas de grandes cartes/panneaux ; ne pas reproduire la police pixelisée de Minecraft. Aucun changement à la DA 3D par ce choix.

## Liste à conserver pour la future conception

1. **Fil en bas à gauche.** Regrouper annonces de phases, messages, votes/changements/annulations, décès et retours de pouvoirs selon les droits du destinataire. Un résultat Voyante reste strictement privé même s'il est présenté dans le même emplacement que les annonces publiques. Canaux et permissions distincts, pas de fusion réseau de tous les messages. Le nombre de lignes, la disparition et l'accès à l'historique restent à concevoir.
2. **Visée et clic dans la scène.** Conserver les interactions directes sur les personnages, sans fiche de vote ni confirmation supplémentaire. Clic même cible = annulation du vote ; autre cible = changement. Un repère discret indique son propre choix.
3. **Votes au-dessus des têtes.** Afficher le nombre de voix reçues par chaque cible avec son pseudo. Distinguer ce compteur du marqueur indiquant la personne pour laquelle JE vote. Le créateur demande explicitement de voir aussi les votes au-dessus de sa propre tête : besoin compris comme accès aux voix reçues par soi. En première personne, le mécanisme concret de lecture reste ouvert ; ne pas promettre qu'un simple label 3D hors champ résout le besoin ni imposer une caméra troisième personne sans discussion. Droits d'audience du scrutin inchangés.
4. **Maire / Capitaine identifiable.** Changement d'apparence visible lorsqu'un joueur obtient cette fonction, comme le skin distinct montré. Maire est le terme employé par le créateur ; Capitaine est celui de la référence. Fonction publique distincte du rôle secret. Forme exacte Unity (tenue, accessoire, autre signe) à proposer, pas encore validée. Le fonctionnement du vote du Capitaine reste celui du plugin, pas de voix double inventée.
5. **Carte personnelle en haut à droite.** Petit rappel illustré permanent de son propre rôle, pour le reconnaître sans ouvrir une grande fiche. Demande explicite d'adaptation Unity. Les captures montrent l'icône mais ne suffisent pas à établir si elle vient du jeu, d'un overlay de stream ou du montage. Ne pas présenter cet emplacement comme vérifié dans le code du plugin. Icône privée ; ne révèle pas le rôle à d'autres joueurs. Illustrations originales à créer ultérieurement, aucun nouveau rôle autorisé par les exemples Renard/etc.
6. **Annonce initiale du rôle.** Capture montrant « Tu es Sorcière / Tu gagnes avec le Village » superposé à la scène et repris dans le chat. Piste de présentation transitoire, pas un panneau modal. Taille/durée/forme à discuter ; le créateur n'a pas validé de copier le grand texte Minecraft.
7. **Sorcière : deux potions lisibles.** S'inspirer du petit sélecteur spécialisé, avec une potion de vie et une potion de mort clairement distinctes, disponibilité visible et identité de la victime annoncée en privé. Ne pas copier l'inventaire Minecraft. Conserver la décision antérieure : choisir Vie/Mort puis premier clic admissible active le pouvoir, sans seconde confirmation ; le clic de sélection de potion n'est pas recyclé comme ciblage. Possibilité de ne rien utiliser. La forme finale (petite fenêtre spécialisée ou commandes intégrées au HUD) demeure ouverte : les captures ne valent pas validation d'une maquette.
8. **Reconnaissance entre loups.** Les alliés loups ont un pseudo rouge et une apparence de loup pendant la nuit, pour les destinataires autorisés. Aucun skin, nom rouge ou animation de transformation ne doit révéler les rôles aux villageois endormis ou à la Petite Fille. Au retour du jour, apparence ordinaire selon référence. Nuance de source : le préfixe rouge entre loups n'est pas limité à la nuit dans le code étudié ; le skin de loup l'est. Ne pas transformer la remarque nocturne du créateur en demande de supprimer silencieusement cette reconnaissance diurne.
9. **Tableau de composition à droite.** Observé dans les captures : effectifs des rôles, distincts de la carte personnelle et des identités. Le plugin publie les effectifs de rôles encore vivants. Le créateur n'a pas encore demandé explicitement de conserver ce tableau ni sa place ; garder comme observation à discuter, pas comme exigence nouvelle approuvée.

## Potion de vie : réponse vérifiée, pas une nouvelle règle

Référence `docs/REFERENCE-LOUPGAROU.md` → `docs/reference-plugin/02-roles-village-et-liens.md`, section « Sorcière — RSorciere » : la potion sauve la victime de l'attaque ordinaire des loups pendant la nuit, avant la résolution de sa mort. Ce n'est pas la résurrection libre d'un joueur déjà mort. Elle n'annule pas une mise à mort de l'Assassin ou une autre cause indépendante. Si plusieurs causes affectent une même personne, ne pas assimiler le retrait d'une attaque des loups à l'annulation de toutes les causes.

Deux potions indépendantes, chacune consommable une fois ; une seule potion utilisée par tour dans le plugin. Mort : tout vivant, soi compris. Le comportement technique de secours DONT_DIE est une anomalie/cas limite documenté : cible affichée sans attaque LOUP_GAROU à retirer, consommation possible sans sauvetage. Ne pas le transformer en capacité générale de résurrection. Les variantes du jeu de société et extensions ne sont pas établies par cette analyse ; la réponse ci-dessus porte sur le plugin retenu. Assassin reste hors des cinq rôles du premier jalon.

## Traçabilité et vérifications futures

- `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–4 : annonces, chats, résultat privé, carte privée, apparence Capitaine, reconnaissance des loups par destinataire. Vérifier deux audiences simultanées pour toute information secrète.
- Même chapitre §5 : visée/clic, annulation/changement, compteur des cibles et auditoires des votes. Vérifier vote sur autre joueur ET lecture de ses propres voix reçues depuis la vraie caméra assise.
- `docs/reference-plugin/01-cycle-votes-et-victoire.md` §§1,4 : attribution, élection/succession du Capitaine ; aucun changement de règles par la refonte.
- Chapitre02 « Sorcière » et `.planning/DECISION-SORCIERE-ACTION-DIRECTE.md` : ressources, cible Vie, Mort, absence de confirmation supplémentaire. Vérifier potion épuisée, renoncement, cible incorrecte, aucune victime et clic unique.
- Revue visuelle future référence visuelle validée 100/150 %, glyphes français, contraste jour/nuit, scène non obstruée. Cette note ne constitue pas cette revue ni une implémentation.

## Captures fournies dans la conversation

1. 09:04:04 : scène complète, chat bas gauche, compteurs, chevron sur cible, retour de vote bas centre, carte Renard haut droit, composition à droite.
2. 09:04:34 : personnage portant une tenue sombre et un chapeau, identifié comme maire par le créateur.
3. 09:05:05 : « 1 vote » au-dessus du pseudo mY_Gotaga.
4. 09:05:49 : sélecteur Sorcière « Kameto est ciblé », potion de vie et croix de renoncement ; la potion de mort n'est pas clairement visible sur cet extrait, ne pas en déduire sa disponibilité.
5. 09:09:01 : petite carte illustrée haut droit (identité précise non nécessaire à la décision).
6. 09:10:00 : attribution Sorcière, camp Village, description des deux potions dans le chat.
7. 09:10:40 : vue nocturne de loup, allié au pseudo rouge et skin loup, compteur et marqueur de choix.

Les images sont des références de disposition/comportement, pas des assets à intégrer. Leur contenu est visible dans la conversation ; leurs chemins temporaires fournis n'étaient plus lisibles lors de la tentative d'archivage. Cette description est conservée dans le dépôt, mais ne prétend pas constituer une sauvegarde des sept PNG. Les webcams, commandes YouTube et mascottes de stream ne font pas partie du HUD demandé.

## Suite de discussion — maquettes supplémentaires autorisées

Le créateur apprécie la première maquette et confirme le fil en bas **à gauche**, comprenant votes, changements et annulations. Il demande un champ unique avec commandes de destinataires : `/loup message` et `/couple message`. Adaptation Unity explicite de la saisie, pas des droits du plugin04 §3 ; le plugin emploie notamment `!` pour les amoureux. Un canal interdit ne doit jamais provoquer l'envoi public du message privé. L'espionnage Petite Fille reste une projection anonyme autorisée, pas une suppression implicite de ce rôle par l'expression « chat privé des loups ».

Demande suivante : continuer tous les états par maquettes avant la suite. Autorise des propositions visuelles d'attribution, Sorcière, nuit des loups, maire/chat et composition ; n'autorise pas encore leur implémentation Unity. `/couple` et le badge amoureux sont prospectifs, hors des cinq rôles intégrés. La liste des rôles en vie est présentée comme option pour discussion, pas comme placement définitivement approuvé.
