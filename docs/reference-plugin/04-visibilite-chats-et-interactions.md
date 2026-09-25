# 04 — Visibilité, chats et interactions

Référence : [leomelki/LoupGarou, commit 8af24d1be5ae912a33c4508a68acf2b10d46928d](https://github.com/leomelki/LoupGarou/tree/8af24d1be5ae912a33c4508a68acf2b10d46928d). Analyse statique du code ; le plugin et son resource pack n'ont pas été exécutés. Les faits ci-dessous décrivent cette version précise. Les anomalies déduites du code sont séparées des règles à reprendre. Le vocal principal est une demande pour le jeu Unity, pas une fonction constatée du plugin.

## 1. Trois informations distinctes

Le plugin traite séparément :

- **Les avatars visibles** : `showView()` montre les joueurs vivants au destinataire ; `hideView()` les masque et applique un effet d'aveuglement. Réveiller Alice ne réveille pas Bob : Alice peut voir Bob sans que Bob voie Alice.
- **Les identités et signes de reconnaissance** : la liste des joueurs et les préfixes sont transmis séparément. `hideView()` réintroduit les informations des vivants dans la liste de joueurs après leur masquage : cacher les avatars n'est donc pas anonymiser les participants.
- **Le droit de communiquer** : chaque joueur possède un canal d'écriture courant, mais peut aussi être abonné à d'autres canaux en lecture seule. L'état de visibilité ne commande pas automatiquement ces abonnements.

Sources : [affichage et masquage des avatars](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L155-L220), [abonnements et écriture](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L314-L345).

`showView()` laisse un bref aveuglement de 20 ticks après le changement ; `hideView()` applique 999 999 ticks. Ce sont des moyens techniques Minecraft pour représenter l'ouverture et la fermeture de la vue, pas une spécification d'animation Unity.

## 2. Matrice de visibilité par phase et acteur

« Tous les vivants » signifie les avatars des autres vivants ; cela ne révèle pas automatiquement leurs rôles. Les participants morts restent dans la partie. Le mode administrateur Minecraft `SPECTATOR` est un cas différent.

| Phase / acteur | Ce qu'il voit | Ce que les autres voient de lui | Communication normale |
|---|---|---|---|
| Salle d'attente, joueur admis | Les autres joueurs admis | Avatar visible aux autres admis | Chat commun |
| Journée, joueur vivant | Tous les vivants | Visible aux autres | Chat commun |
| Journée, joueur mort | Tous les vivants | Mort masqué aux autres participants | Écrit aux morts, lit aussi le commun |
| Début de nuit, participant vivant ordinaire | Les autres vivants sont masqués | Invisible pour les destinataires endormis | Aucun canal normal d'écriture |
| Début de nuit, participant mort | Les vivants sont également masqués | Reste masqué | Chat des morts conservé |
| Tour individuel d'un rôle réveillé | Généralement tous les vivants | Les dormeurs ne se réveillent pas pour le voir | Aucun chat spécial créé par ce seul réveil |
| Tour collectif des Loups-Garous | Tous les vivants, pas seulement les loups | Visible aux autres loups réveillés | Chat des loups |
| Tour collectif des Vampires | Tous les vivants | Visible aux autres vampires réveillés | Chat des vampires |
| Nuit de repos des Vampires | Pas de réveil collectif vampire | Reste soumis au masquage nocturne | Pas de chat vampire ouvert par ce tour sauté |
| Petite Fille pendant le tour des loups | Reste sans réveil visuel spécifique | Reste masquée aux dormeurs ; les loups voient les vivants, dont elle, sans marque spéciale | Lecture des loups sous pseudonymes |
| Médium pendant la nuit | Aucun réveil visuel propre à son pouvoir | Reste soumis à la visibilité de la phase | Dialogue avec les morts |
| Prêtre pendant son choix | Les morts admissibles à sa résurrection ; les vivants sont masqués par son traitement spécifique | Les autres restent dans leur propre état de visibilité | Pas de canal de discussion dédié |
| Bouffon mort, pendant sa vengeance nocturne | Tous les vivants | Reste mort et masqué | Son pouvoir ne remplace pas le chat des morts |
| Lever du jour | Tous les participants reçoivent le rétablissement de la vue sur les vivants | Les morts restent masqués | Le commun est réattribué au démarrage effectif du jour |

Sources : [entrée dans la partie](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L194-L246), [début de nuit et succession des rôles](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L480-L526), [lever et démarrage du jour](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L705-L740), [loups](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarou.java#L88-L111), [vampires et repos](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVampire.java#L80-L119), [prêtre](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPretre.java#L118-L150), [bouffon](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RBouffon.java#L85-L122).

Les rôles individuels inspectés ouvrent généralement la vue au début de leur action puis la ferment après le choix ou l'expiration : Assassin, Corbeau, Chasseur de Vampires, Chien-Loup, Cupidon, Détective, Dictateur, Enfant Sauvage, Garde, Grand Méchant Loup, Loup-Garou Blanc, Loup-Garou Noir, Pirate, Pronostiqueur, Pyromane, Sorcière, Survivant et Voyante. Cela inclut les rôles qui ouvrent simplement un menu de décision. Exemple complet : [Voyante, choix et expiration](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVoyante.java#L49-L72).

Le Chasseur déclenche son choix lors du traitement de sa mort et ne fait pas lui-même `showView()` : sa visibilité dépend de l'état déjà installé par la phase. Il ne faut donc pas déduire de son nom de méthode `onNightTurn` qu'il dispose d'un réveil nocturne autonome. [Chasseur](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChasseur.java#L58-L115).

## 3. Canaux textuels et droits

Le chat Minecraft normal est intercepté et annulé après routage. Le joueur ne choisit pas librement un canal global : le moteur affecte son canal courant. Un canal sans droit d'écriture (`LGNoChat`) ignore silencieusement le message. Un `joinChat(..., true)` ajoute seulement la réception, sans remplacer le canal où le joueur écrit. [Interception](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/listeners/ChatListener.java#L10-L18), [canal muet](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/chat/LGNoChat.java#L5-L17), [diffusion et format par destinataire](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/chat/LGChat.java#L11-L34).

| Canal | Qui écrit | Qui lit | Identification affichée | Fenêtre normale |
|---|---|---|---|---|
| Commun (`dayChat`) | Joueurs admis avant partie ; vivants pendant le jour | Vivants et morts abonnés en lecture seule | Vrai pseudo, jaune | Attente et jour |
| Morts (`spectatorChat`) | Morts ; Médium connecté au canal | Morts et Médium connecté | Vrai pseudo gris des morts ; auteur Médium affiché comme « Médium » | Morts : jour et nuit. Médium : nuit |
| Loups | Membres de la liste collective `RLoupGarou` | Ces membres ; Petite Fille admissible en lecture seule | Vrai pseudo rouge pour les loups ; pseudonyme de loup pour la Petite Fille | Tour collectif des loups |
| Vampires | Membres de `RVampire` | Ces membres | Vrai pseudo violet | Tour collectif vampire effectivement joué |
| Amoureux | Chaque membre du couple en préfixant son message par `!` | Lui-même et son partenaire uniquement | Cœur et vrai pseudo de l'auteur | Aucun test jour/nuit dans ce gestionnaire |
| Aucun (`LGNoChat`) | Message ignoré | Rien via ce canal | Aucun | Nuit ordinaire, hors exception |

Les messages du moteur (annonce du rôle appelé, compte à rebours, morts, votes, résultats privés de pouvoirs) ne sont pas soumis au même canal que la conversation : `sendMessage` et `broadcastMessage` peuvent atteindre directement leurs destinataires. Les endormis reçoivent donc toujours les annonces de progression. [Diffusion système](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L105-L120), [annonce des tours](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L510-L523).

### Loups, Vampires et conversions

Le canal des loups rassemble les membres de l'instance collective, y compris les loups spécialisés qui la rejoignent ; ce n'est pas un chat distinct par variante. Le Noir rattache aussi les infectés au groupe au lever du jour. Le type effectif sert au réveil visuel, tandis que la liste du rôle collectif sert à l'admission au chat : ces deux critères sont distincts dans le code. [Adhésion et infection](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarouNoir.java#L169-L201), [loups collectifs](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarou.java#L88-L111).

Les convertis vampires rejoignent la liste vampire ; leurs anciens pouvoirs sont rendus inactifs par `isRoleActive()`. Une conversion impose le repos du collectif la nuit suivante. Pendant ce repos, la fonction qui ouvrirait leur chat n'est pas appelée. [Conversion et repos](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVampire.java#L167-L175), [activité du rôle](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L284-L293).

### Petite Fille

Lors du passage au tour des loups, une Petite Fille non infectée par les loups et dont le rôle est actif s'abonne au canal en lecture seule. Elle ne voit pas les vrais noms des auteurs dans ces messages, mais l'un de neuf pseudonymes, choisi d'après l'index du loup dans la liste : Glouton, Méchant, Burlesque, Peureux, Malingre, Gentil, Tueur, Énervé, Docteur. Aucun appel à `showView()` n'est présent dans ce rôle. Elle n'est pas ajoutée aux spectateurs du vote des loups : lire leur conversation ne signifie pas recevoir les annonces privées de leurs votes. [Petite Fille](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPetiteFille.java#L53-L72), [destinataires du vote des loups](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarou.java#L95-L103).

### Médium

Au début de la nuit, le Médium rejoint le canal des morts. Il reçoit leurs vrais noms, mais ses propres messages apparaissent avec le nom du rôle « Médium » à tous les destinataires du canal. Le Médium infecté par les loups peut être temporairement déplacé vers le chat des loups puis rejoindre les morts après leur tour. Le gestionnaire de début de nuit ne teste pas `isRoleActive()`, contrairement à ceux de fin du tour des loups et de pré-début de journée : voir les anomalies ci-dessous. [Médium complet](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RMedium.java#L53-L95).

### Amoureux

Cupidon informe chaque amoureux du vrai nom **et du rôle** de son partenaire. Le préfixe `!` envoie un message directement aux deux membres du couple ; Cupidon ne le reçoit pas automatiquement. Cette interception précède le chat normal et fonctionne même si le canal normal est muet. Elle ne vérifie ni le jour, ni la nuit, ni `isDead()`, ni `isRoleActive()`. Si le gestionnaire Cupidon est installé mais que l'auteur n'a pas de partenaire, `!` produit une erreur au lieu d'un message public. [Création du couple](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCupidon.java#L120-L134), [messages privés](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCupidon.java#L254-L266).

## 4. Apparence, pseudos et secret des rôles

| Information | Diffusion constatée |
|---|---|
| Rôle personnel | Titre et description privés lors de l'attribution ; objet personnel dans la main secondaire |
| Apparence ordinaire | Skin commun de villageois ; skin distinct pour le Capitaine |
| Reconnaissance des loups | Préfixe rouge entre membres du groupe, sans condition jour/nuit ; skin de loup entre ces membres pendant la nuit |
| Reconnaissance des vampires | Préfixe violet entre membres, sans condition jour/nuit ; le code d'un éventuel skin vampire est commenté |
| Couple | Cœur visible au partenaire, à soi-même et au joueur dont le rôle est Cupidon |
| Composition des rôles | Tableau du nombre de vivants par rôle affiché à tous les participants ; il ne donne pas directement l'association nom–rôle |
| Mort | Annonce publique du nom, du rôle, et des marqueurs infecté/vampire lorsqu'ils sont présents |
| Infection | Les loups reçoivent le nom de l'infecté ; les autres seulement une annonce anonyme |
| Conversion vampire | Les vampires reçoivent le nom du converti ; les autres une annonce anonyme |

Sources : [attribution personnelle](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/Role.java#L95-L109), [skins communs](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L803-L811), [signes des loups](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarou.java#L157-L194), [vampires](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVampire.java#L180-L219), [cœur](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCupidon.java#L268-L272), [tableau des rôles](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L393-L420), [révélation à la mort](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L529-L569).

Les préfixes et skins sont calculés **pour chaque destinataire** dans les paquets de liste de joueurs et d'équipes. L'objet de rôle en main secondaire est remplacé par de l'air dans les paquets destinés aux autres joueurs. Cacher le rôle ne consiste donc pas seulement à masquer une carte à l'écran. [Personnalisation des paquets](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/MainLg.java#L137-L208).

Les retours de pouvoirs restent privés sauf appel explicite à une diffusion : la Voyante reçoit le rôle inspecté ; le Détective reçoit une comparaison de camps. Ce sont des informations autorisées, distinctes de la simple visibilité d'un avatar. [Voyante](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVoyante.java#L53-L63), [Détective](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RDetective.java#L83-L107).

## 5. Sélection et retours des votes

Le joueur est placé sur un emplacement tiré au sort parmi les points configurés. Sa vitesse est mise à zéro ; les déplacements effectifs sont annulés pendant la partie. Les rotations sans déplacement restent possibles. La source n'impose pas elle-même une géométrie de place ou de feu : elle utilise les points de la carte. [Placement](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L301-L321), [blocage des déplacements](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/listeners/CancelListener.java#L24-L33).

Contrôle exact de base :

1. Un rôle ou un vote installe une fonction de choix et éventuellement des joueurs interdits.
2. Une animation de bras `ARM_SWING` déclenche le choix : c'est le geste de frappe/clic gauche Minecraft, pas une interaction vocale ni un clic obligatoire sur une interface.
3. Plus de 200 ms doivent s'être écoulées depuis la tentative précédente.
4. Si le joueur regarde vers le bas avec un angle vertical supérieur à 60°, la cible est lui-même, sauf s'il est interdit. Le rôle peut encore refuser ce choix.
5. Sinon, le code avance de 50 pas d'une unité dans la direction du joueur et cherche le premier joueur proche : distance horizontale au carré inférieure à 0,35, écart vertical inférieur à 2. Les morts sont exclus sauf `canSelectDead` ; les joueurs interdits sont exclus.
6. Aucun test explicite des murs, de l'avatar actuellement visible ou du rôle de la cible n'existe dans ce calcul. Les règles du pouvoir s'appliquent ensuite. Une absence de cible transmet `null` ; les gestionnaires de vote l'ignorent.

Sources : [installation et fin du choix](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L141-L153), [calcul de cible](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L265-L281), [délai entre choix](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L357-L364), [animation déclenchante](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/listeners/VoteListener.java#L11-L20).

Pour les votes, sélectionner à nouveau la même personne annule le vote ; sélectionner une autre personne le change. Les destinataires autorisés reçoivent l'identité du votant et de sa cible, ainsi que les changements et annulations. Le compteur au-dessus d'une cible montre le nombre de voix, le nombre de participants et le pourcentage arrondi. Un indicateur personnel marque la cible choisie. Les votes du village sont visibles aux participants de la partie, morts compris ; les votes des loups et vampires sont réservés à leur groupe. Les participants au vote et ses spectateurs sont des listes séparées. [Votes et messages](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L216-L289), [compteur](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L299-L348), [votes publics](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L814-L871).

Les menus de pouvoirs sont des inventaires Minecraft ; certains mettent un objet d'annulation dans le neuvième emplacement et ramènent la sélection de la barre au premier emplacement pour éviter un clic accidentel. Le Prêtre autorise explicitement la sélection des morts après validation de son menu. Ces contrôles demandent une traduction d'interface pour Unity, même si les décisions offertes restent identiques. [Prêtre, menu et cible](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPretre.java#L162-L216).

## 6. Mort, résurrection, spectateur et déconnexion

À la mort, le joueur reçoit l'invisibilité, est masqué aux autres, est retiré des listes de rôles et du vote courant, puis reçoit le canal des morts comme canal d'écriture et le canal de jour en lecture seule. Son rôle est publiquement annoncé. Il reste dans `inGame` et reçoit les annonces générales. Il n'est pas basculé en mode Minecraft `SPECTATOR`. [Traitement de mort](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L529-L569).

Un joueur qui arrive déjà en mode `SPECTATOR` refuse l'adhésion à la partie. Le code étudié ne lui attribue donc pas automatiquement les droits du chat des morts. Il faut distinguer « joueur éliminé » et « observateur externe » dans le futur jeu. [Refus d'entrée spectateur](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L127-L139).

La résurrection par le Prêtre remet le joueur vivant, efface son cache, lui attribue Villageois, retire l'invisibilité et le casque, le réinscrit au chat du jour et le montre aux autres. Le changement de canal retire son accès normal au chat des morts. [Résurrection](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPretre.java#L237-L271).

À la déconnexion : quitter le canal courant ; si le joueur possède un rôle et est vivant, appliquer immédiatement une mort pour déconnexion ; le retirer de `inGame` ; arrêter un éventuel compte à rebours de lancement ; retirer son objet du cache de joueurs. Aucun délai de grâce ni restauration de session n'est implémenté dans ce chemin. Une tentative de rejoindre une partie déjà commencée est refusée par `tryToJoin`. [Déconnexion](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/listeners/JoinListener.java#L73-L85), [admission et arrêt du compte à rebours](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L194-L270).

À la fin de partie, tous sont temporairement affectés au chat des spectateurs, puis les joueurs en ligne reçoivent un nouvel objet de joueur et rejoignent la partie courante. Ce n'est pas un salon d'après-partie durable spécifié par le code. [Fin et réinscription](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L617-L648).

## 7. Anomalies et limites à décider explicitement

Ces points résultent du chemin de code ; ils ne constituent pas une recommandation de les reproduire.

| Point | Comportement déduit et conséquence |
|---|---|
| Écoute Petite Fille non retirée | `joinChat(..., true)` laisse le canal d'écriture inchangé. `leaveChat()` ne retire que ce canal courant ; il ne retire pas l'abonnement de lecture au canal des loups. La Petite Fille peut donc rester abonnée après le tour, voire après sa mort ou un changement de rôle. Les loups n'écrivent normalement que pendant leur tour, mais la fuite peut affecter les nuits suivantes. |
| Neuf pseudonymes seulement | L'index de l'auteur est utilisé directement dans une liste de neuf noms : un dixième loup ou un auteur sorti de la liste peut provoquer une erreur. Les pseudonymes peuvent aussi changer quand les indices se décalent après des morts. |
| Médium vampirisé | Le début de nuit rejoint les morts sans vérifier l'activité du rôle. Une conversion vampire conserve le rôle original et rend seulement ses pouvoirs inactifs ; ce gestionnaire peut donc offrir un accès indu aux morts, au moins avant un éventuel tour vampire. |
| Bouffon à expiration | Le délai de vengeance se termine par `stopChoosing()` sans `hideView()`. La vue ouverte peut donc persister jusqu'à un autre changement de visibilité. |
| Prêtre à expiration/annulation par objet | Certaines branches masquent les joueurs via `hidePlayers()` sans remettre l'aveuglement via `hideView()` ; avatars cachés et état d'aveuglement peuvent diverger. |
| Messages Amoureux | Aucun verrou de mort ou de phase dans le gestionnaire `!`. Cela peut préserver une communication pendant des états où le canal normal est fermé. |
| Déconnexion et abonnements | `leaveChat()` ne nettoie pas toutes les écoutes supplémentaires ; la mort immédiate réabonne ensuite le joueur avant son retrait. Le code ne modélise pas une révocation atomique de tous les droits. |
| Nom de variable `muted` | Le drapeau du joueur mis à sa mort masque son avatar ; il ne bloque pas à lui seul `onChat()`. Le paramètre `muted` de `joinChat` signifie, lui, lecture seule pour cet abonnement. Ne pas traduire les deux en une unique permission de microphone. |

Sources croisées : [gestion des canaux](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L295-L345), [Petite Fille](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPetiteFille.java#L53-L72), [Médium](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RMedium.java#L53-L95), [conservation du rôle original](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/Role.java#L95-L100), [expiration Bouffon](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RBouffon.java#L119-L122), [expiration Prêtre](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPretre.java#L134-L151), [annulation Prêtre](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPretre.java#L219-L233).

Le code signale lui-même un risque de déduction par les mises à jour de préfixes de loups et d'amoureux. Une équivalence fonctionnelle Unity devrait préserver l'information autorisée sans recopier ces signaux parasites. [Commentaire loups](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarou.java#L80-L85), [commentaire couple](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCupidon.java#L132-L134).

## 8. Dépendances visuelles et sonores externes

Le client reçoit obligatoirement le pack à l'adresse `http://leomelki.fr/mcgames/ressourcepacks/v32/loup_garou.zip`. L'adhésion normale intervient après chargement réussi ; refus ou échec de téléchargement entraîne une expulsion. Le chemin administratif `joinall` évite cet envoi. La disponibilité actuelle de cette adresse et le contenu exact du pack n'ont pas été vérifiés. [Chargement imposé](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/listeners/JoinListener.java#L48-L71).

Les cartes de rôle utilisent des matériaux Minecraft différents selon rôle, mort, Capitaine et infection ; elles sont placées dans la main secondaire. Les indicateurs de cible utilisent notamment l'émeraude, et Cupidon utilise le sucre pour son marqueur. Leur apparence finale ne peut pas être reconstruite à partir du Java seul sans examiner le pack. [Objets personnels](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGCustomItems.java#L41-L76), [indicateur de vote](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L389-L434), [marqueur Cupidon](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCupidon.java#L171-L182).

Les trois skins intégrés sont des propriétés signées contenant des URLs externes `textures.minecraft.net` : Villageois, Capitaine et Loup-Garou. Ils sont distincts du ZIP du resource pack. [Propriétés de skins](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGCustomSkin.java#L9-L12).

Les appels audio déclenchent des effets Minecraft et des musiques d'ambiance, pas de la voix capturée au microphone. Le son de frappe sans dégât est supprimé pour empêcher d'entendre les sélections des voisins. Cela montre que les indices sonores d'une action secrète sont également une partie de la confidentialité. [Audio](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGSound.java#L7-L17), [lecture des sons](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L348-L354), [suppression du son de sélection](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/MainLg.java#L127-L135).

## 9. Scénarios concrets à conserver comme référence

| Situation | Résultat attendu d'après le fonctionnement normal | Point à valider pour Unity |
|---|---|---|
| Alice vivante écrit le jour ; Bob est mort | Les vivants et Bob lisent Alice ; Bob répond dans le canal des morts | Rapport entre texte commun et vocal principal |
| La nuit tombe ; Alice est Villageoise | Alice perd la vue sur les autres et son écriture normale ; les annonces système continuent | Représentation : obscurité, yeux fermés, silhouettes ou autre |
| Les loups se réveillent ; Alice est innocente | Les loups voient Alice ; Alice ne voit pas leur réveil | Aucune animation ou spatialisation sonore ne doit révéler les acteurs aux dormeurs |
| La Petite Fille lit « Loup Glouton : choisissons Alice » | Elle reçoit le texte sous pseudonyme ; pas le vrai nom ni les annonces de vote réservées aux loups | Ne pas remplacer ce canal par des voix reconnaissables sans décision explicite |
| Le Médium demande une information aux morts | Les morts lisent l'auteur « Médium » ; lui lit leurs vrais pseudos | Identité vocale et rôle du texte pour ce pouvoir |
| Un amoureux tape `!Je te crois` la nuit | Lui et son partenaire lisent le message malgré le silence du canal normal | Conserver le préfixe ou fournir un onglet explicite |
| Le Prêtre sélectionne un mort | Vue spécifique sur les morts admissibles, puis sélection de résurrection | Affichage des morts dans la scène et confirmation du choix |
| Un joueur revote pour la même personne | Son vote est annulé et les spectateurs autorisés en sont informés | Lisibilité du geste et possibilité d'annuler sur interface |
| Une Petite Fille meurt après avoir espionné | Le chemin normal lui donne le chat des morts ; l'abonnement loup peut persister par anomalie | Corriger l'abonnement ou reproduire volontairement l'anomalie |
| Un joueur ferme le jeu au milieu d'une partie | Mort immédiate et retrait, sans reprise de session | Politique de reconnexion Steam à définir |

## 10. Proposition Unity et décisions vocales non tranchées

**Demandes déjà exprimées pour le nouveau jeu** : Unity 3D, distribution Steam Windows/macOS, joueurs autour d'une place et d'un feu, visibilité variable selon la phase, vocal principal et canaux textuels liés aux rôles.

**Proposition de traduction, non validée** : représenter séparément les droits de voir un avatar, voir un nom ou un indice de faction, recevoir une information système, lire un canal, écrire un canal et transmettre/recevoir de la voix. Calculer ces droits pour chaque destinataire à chaque changement de phase, mort et conversion. Prévoir un texte explicite indiquant pourquoi un canal est disponible ou fermé. Préserver les règles de connaissance du plugin tout en corrigeant les fuites accidentelles après décision.

Le code étudié ne définit aucune politique VOIP. Il reste à décider :

- Vocal principal pendant le jour seulement, ou aussi pendant certaines transitions ?
- Nuit : silence général, voix de faction, ou maintien du texte privé uniquement ?
- Morts : peuvent-ils entendre les vivants, parler entre eux, parler au Médium ?
- Petite Fille : son espionnage reste-t-il textuel et anonyme si les loups disposent d'un vocal ?
- Amoureux : texte privé uniquement ou voix privée supplémentaire ?
- Distance autour du feu : même volume pour tous ou son spatial ?
- Joueur sans micro, coupure de voix, mode pousser-pour-parler et indicateur de parole : quel comportement souhaité ?

Aucun de ces choix vocaux n'est présenté ici comme une règle héritée du plugin. Aucune implémentation Unity n'a été engagée par cet audit.

## Couverture de lecture

Lecture complète de `LGPlayer`, `LGChat`, `LGNoChat`, `ChatListener`, `JoinListener`, `CancelListener`, `LoupGarouListener`, `VoteListener`, `RLoupGarou`, `RVampire`, `RMedium` et du comportement de `RPetiteFille`. Lecture des portions pertinentes de `LGGame`, `MainLg`, `LGVote`, `Role`, `RCupidon`, `RPretre`, `RBouffon`, `RChasseur`, `LGCustomItems`, `LGCustomSkin`, `LGSound`, et des points de réveil/choix/fermeture des rôles individuels listés plus haut. Recherche transversale des écritures/lectures de chats, préfixes, skins et visibilité dans le code du plugin. Pas d'exécution multiclient, de validation du rendu du pack ni de test vocal ; les comportements dépendants d'une anomalie sont indiqués comme déductions statiques.
