# Précisions de cadence avant les pouvoirs

Contrôle ciblé de l'orchestrateur, 26 septembre 2026, pendant 03-03. Le commit de référence reste `8af24d1be5ae912a33c4508a68acf2b10d46928d` ; aucun changement de version, de rôle ou d'architecture.

## Intervalle final avant l'aube

La boucle nocturne de [LGGame.java](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java) programme chaque reprise après 60 ticks. La vérification de la liste épuisée et l'appel de fin de nuit se trouvent dans cette reprise différée. Les 3 secondes nominales existent donc aussi après le dernier rôle, avant l'aube. `docs/reference-plugin/01-cycle-votes-et-victoire.md` §2 le décrivait ; le chemin abrégé de 03-CONTEXT et le plan 03-02 l'avaient omis.

Correction à livrer dans 03-03, puis à conserver en phase 4 : clôture de l'action nocturne → transition finale 3 s, tous endormis et pouvoirs fermés → résolution atomique de l'aube → préjour 2 s. L'annonce publique du changement de phase est permise ; les victimes en attente restent privées jusqu'à leur mort effective. Conserver l'horloge monotone et l'expiration des commandes avant Tick. Les preuves de 03-02 restent valables pour leur version, sans prétendre qu'elles éprouvaient cet intervalle supplémentaire.

Deux raccords de projection accompagnent cette transition : annoncer la cible collective retenue seulement aux loups autorisés dès clôture (voir FIVE-ROLE-RULES, vote des loups), sans maintenir le scrutin ni les regards privés ouverts ; rétablir la visibilité diurne à `PreDay`, qui est déjà le réveil après l'aube. Le changement d'enum ne doit ni effacer cette annonce avant lecture ni la diffuser à un autre rôle. En phase 4, l'annonce de cible aux loups ne constitue pas un accès aux choix ultérieurs de Sorcière.

## Fin des tours individuels

La [Voyante](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVoyante.java) termine son tour après une consultation réussie. La [Sorcière](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RSorciere.java) le termine après une potion validée ou son choix de passer ; le menu continue d'exister avec les deux potions épuisées, et la victime reste connue même si la potion de vie a déjà servi. Ces comportements étaient dans les fiches de référence, mais le contexte 04 précisait surtout les durées maximales et ressources. Ils y sont désormais explicites.

Deux adaptations d'agent, distinguées des faits source, sont précisées dans 04-CONTEXT et 04-PERMISSION-MATRIX : conserver le dernier résultat privé de Voyante pour qu'il reste lisible après fermeture du tour ; préserver échéance, consommations et effets lors d'une succession interrompant un pouvoir, sans recharger l'action au nouveau TurnId. Aucun pouvoir ni destinataire supplémentaire.

## Vérification attendue

- Juste avant l'aube, les victimes sont vivantes et leur rôle reste secret ; aucune commande ni regard d'un tour clos n'est accepté. Au terme de la transition, une seule résolution et un seul résultat éventuel.
- Succès/passer ferment immédiatement le tour individuel ; refus/annulation ne le ferment ni ne rallongent. La Sorcière sans ressource peut toujours passer.
- Le dernier résultat est consultable par la seule Voyante ; une reprise de succession ne recharge rien et conserve l'échéance, ou expire une fois avant toute nouvelle action.

Les plans 04 reprendront ces cas après mapping du code livré. Ce document ne déclare ni implémentation déjà vérifiée, ni recette humaine.
