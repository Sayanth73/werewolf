> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Démo — cinq rôles

**Livraison locale des cinq rôles — 26 septembre2026.** Les tests et parties pilotées passent ; les recettes humaines restent ouvertes.

- [Application Mac](../artifacts/builds/20260926T192211Z-59a9fb89/macos/WerewolfPhase01.app) — Apple silicon.
- [Archive Mac](../artifacts/builds/20260926T192211Z-59a9fb89/macos/WerewolfPhase01.tar.gz).
- [Paquet Windows](../artifacts/builds/20260926T192211Z-59a9fb89/windows/WerewolfPhase01.zip) — x64, à extraire avant lancement.

Les deux paquets proviennent de38856ba. Mac SHA256 `14e5d6ab7063e486aeb6d750915fea23e4c5c4efef7e1ec0e8e1fb17c1d106b9` ; Windows `641ce326cdebbaea0093593450dcce8b72546e22ed006375db46343c49973143`. Le manifeste et `source-provenance.json` du répertoire de build donnent leurs détails.

Le jeu permet de choisir les effectifs de Villageois, Loups-Garous, Voyante, Sorcière et Petite Fille dans un salon privé de6 à12 participants. Le preset « Cinq rôles » propose les cinq types ; une composition personnalisée peut omettre les rôles spéciaux. Seul l’hôte règle la composition et lance. Le total doit correspondre aux connectés, avec au moins un membre de chaque camp et au plus une Voyante, une Sorcière et une Petite Fille.

## Jouer

Créer un salon, transmettre l’invitation complète à ses amis puis rejoindre depuis leur exemplaire du jeu. Le lancement normal nécessite au moins six participants ; deux fenêtres seules ne suffisent pas. Les sessions QA des preuves ci-dessous sont des outils de vérification, pas des joueurs ajoutés automatiquement au salon normal.

Fermer la carte personnelle pour regarder autour du feu. Viser un personnage avec le repère central puis cliquer pour agir. Pendant un vote, cliquer une autre personne déplace la voix ; recliquer la même l’annule. Le compteur au-dessus de la tête indique voix, participants et pourcentage ; la marque personnelle identifie son choix. `Tab` et `Maj+Tab` parcourent les cibles admissibles ; `Entrée` ou `Espace` agit. Le chat, une carte ou un menu ouvert bloque le ciblage de scène.

- **Voyante :** pendant son tour, viser un autre vivant puis cliquer. Le résultat reste privé et consultable depuis son menu après la fin du tour. Sans choix avant expiration, aucune révélation.
- **Sorcière :** choisir Potion de vie ou Potion de mort dans la fenêtre, puis cliquer une fois sur une cible admissible. Le pouvoir part immédiatement, sans confirmation supplémentaire. Vie vise seulement la victime des loups, soi compris ; Mort vise un vivant admissible, soi compris. `Échap` avant ciblage revient au choix sans coût. Passer n’utilise aucune potion. Chaque potion sert une fois par partie, au plus une par nuit.
- **Petite Fille :** pendant le tour des loups, lire « Murmures » dans Discussion. Ce canal est anonyme et en lecture seule ; il ne donne ni vue des avatars ni bulletins de vote. Il ferme à la fin de l’accès autorisé.

La première nuit appelle Voyante, Loups, puis Sorcière lorsqu’ils sont présents et vivants. Le jour réunit les votes et la discussion ; les morts restent dans la partie avec leurs droits propres. Les loups ne gagnent pas à la seule parité numérique. Après le verdict, l’hôte peut retourner au salon et lancer une nouvelle partie.

Les réglages permettent d’agrandir le texte, de renforcer le contraste et de réduire les mouvements. Leur hiérarchie et leurs interactions suivent le skill Apple Design adapté à Unity. La lisibilité réelle et l’avis esthétique du créateur restent des essais distincts des tests automatiques.

## Référence de fonctionnement

[Cycle, votes et victoire, §§2–5](reference-plugin/01-cycle-votes-et-victoire.md), [fiches des trois rôles](reference-plugin/02-roles-village-et-liens.md), [visibilité et interactions, §§1–6](reference-plugin/04-visibilite-chats-et-interactions.md). Les choix de composition et corrections explicites d’anomalies du plugin sont consignés dans [04-CONTEXT](../.planning/phases/04-jouer-avec-les-cinq-r-les-et-leurs-permissions/04-CONTEXT.md). Le parcours de la Sorcière suit la [décision du créateur](../.planning/DECISION-SORCIERE-ACTION-DIRECTE.md).

## Périmètre

Le décor et les assets finaux restent différés ; le vocal intégré appartient à la phase05 suivante. L’invitation utilise un transport direct TLS : l’hôte doit être joignable. Un essai local ne prouve pas une connexion Internet/NAT. Construire un paquet Windows ne prouve pas son exécution sur un PC ; deux Players pilotés et des sessions TLS QA ne représentent pas six ou douze humains.

La [recette humaine04](../.planning/phases/04-jouer-avec-les-cinq-r-les-et-leurs-permissions/04-HUMAN-UAT.md) conserve les essais Mac/Windows, pouvoirs, lisibilité, rythme et avis esthétique à recueillir. Steam et les rôles supplémentaires sont hors de cette tranche.

## Vérifications de cette livraison

La campagne complète exécute **107 tests EditMode et103 PlayMode**, sans échec ni test ignoré, sur9483255. XML : `artifacts/tests/20260926T184437Z-0d80e43f/results.xml` et `20260926T184533Z-16974d64/results.xml`. Après le correctif du seul titre de résultat, les10 tests de menus sont rejoués (`20260926T185420Z-1d4f6c03`). Les corrections suivantes concernent uniquement le pilote QA.

Les quinze scénarios sur deux vrais Players Mac du run `artifacts/game/20260926T190511Z-eebd584e` passent : six/douze, permissions, menus, perte d’hôte, vote direct6/12, Voyante hôte/invité, Sorcière hôte/invité, Murmures normal/petite fenêtre, puis partie complète cinq rôles6/12. Les participants supplémentaires sont4 ou10 sessions TLS QA. Les scénarios accélérés utilisent une horloge injectée côté hôte ; un test TLS distinct conserve l’horloge réelle et le hasard cryptographique de production. Les images masquent les secrets avant écriture ; leur masquage ne remplace pas les assertions sur les données reçues.

Les10 parcours `GameFullNetworkTests` couvrent aussi Village, Loups, égalité par morts simultanées, parité sans victoire, succession, ressources restaurées et compositions extrêmes10/11 loups. La [vérification04](../.planning/phases/04-jouer-avec-les-cinq-r-les-et-leurs-permissions/04-VERIFICATION.md) relie les sept exigences aux tests, code et images. Son statut reste `human_needed`.

Le dernier correctif38856ba modifie uniquement le cadrage QA des captures. Sur ses paquets finaux192211Z-59a9fb89, les deux scénarios affectés cinq rôles6/12 sont rejoués à960×540 et100/125/150 % : `192331Z-40ef52ff` et `192353Z-57519d9e`, PASS. Les15 scénarios précédents gardent leur build exact190050Z-4c47fa9c ; ils ne sont pas annoncés comme15 nouvelles exécutions du dernier binaire. Les règles, l’interface de production et le transport sont inchangés entre ces deux builds.

![Choix des potions, secrets masqués](../artifacts/game/20260926T190511Z-eebd584e/witch-host/host-captures/witch-choice-100.png)

![Composition à douze, texte150 %, fenêtre960×540](../artifacts/game/20260926T192353Z-57519d9e/five-roles-twelve/host-captures/five-composition-bas-loups-150.png)
