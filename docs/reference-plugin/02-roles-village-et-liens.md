# Rôles du village, transformations et liens

Référence fonctionnelle issue de la lecture du dépôt `leomelki/LoupGarou`, commit **8af24d1be5ae912a33c4508a68acf2b10d46928d**. Ce document décrit le comportement du code, y compris ses écarts avec les descriptions de rôles. Les conséquences indiquées comme « déduction » n'ont pas été reproduites sur un serveur Minecraft. Il ne constitue pas une implémentation Unity.

## Conventions communes indispensables

- **Camp / victoire** : `RoleType` et `RoleWinType` sont deux propriétés distinctes. Tous les rôles de ce chapitre déclarent `VILLAGER / VILLAGE`, sauf `REnfantSauvageLG` et `RChienLoupLG`, qui déclarent `LOUP_GAROU / LOUP_GAROU`. Les indicateurs du joueur priment : `vampire` donne `VAMPIRE / VAMPIRE`, sinon `infected` donne `LOUP_GAROU / LOUP_GAROU`, sinon les propriétés du rôle sont utilisées. `isRoleActive()` signifie uniquement « pas vampirisé » : l'infection conserve les pouvoirs. [Source : propriétés effectives][player-camps].
- **Tours** : l'ordre est l'indice, à partir de zéro, de `RoleSort`. Un rôle absent de cette énumération obtient `-1` et n'a pas de tour nocturne normal. Le moteur émet néanmoins les événements de changement de rôle avant de vérifier si le rôle doit être sauté. Il travaille sur une copie des rôles au début de la nuit, puis une copie des joueurs pour chaque rôle ; les joueurs d'un même rôle jouent successivement. Les délais du tableau sont par joueur, sauf actions collectives extérieures à ce chapitre. [Ordre][ordre], [ordonnancement][game-tours], [tour individuel][role-tour].
- **Vampirisation** : le tour individuel normal d'un joueur inactif est remplacé par une attente factice : 4 à 9 secondes pour un rôle à 15 secondes, 4 à 19 secondes pour un rôle à 30 secondes. Il n'appelle ni le choix ni son expiration. Les passifs sont désactivés seulement si leur gestionnaire vérifie explicitement `isRoleActive()` ; les exceptions sont recensées ci-dessous. [Source][role-tour].
- **Ciblage standard** : joueurs de la partie, vivants par défaut, sauf lorsque `canSelectDead` est activé. Le regard vers le bas permet de se sélectionner, sauf exclusion explicite. Les autres cibles sont trouvées par un rayon de 50 pas, avec tolérance horizontale et verticale. Le sélecteur ne vérifie pas si la cible est visible pour le client. Les clics sont espacés d'au moins 200 ms ; un clic sans cible ne termine généralement pas le tour. [Sélecteur][player-select], [clic][player-click].
- **Mort différée** : `kill(joueur, raison)` ne tue pas immédiatement. Il n'ajoute une entrée que si le joueur n'est ni mort ni déjà présent dans la file, puis émet `LGNightPlayerPreKilledEvent`. `DONT_DIE` est une entrée conservée dans cette file ; elle bloque donc les demandes d'attaque suivantes contre la même cible, puis est ignorée au matin. Cela crée des protections plus larges que les descriptions. [Mise en file][game-queue], [résolution][game-dawn].
- **Mort effective** : `kill(joueur, raison, booléen)` enlève le joueur de toutes les listes de rôles, le marque mort, annonce son rôle ainsi que ses indicateurs Infecté/Vampire, puis émet `LGPlayerGotKilledEvent`. Cette surcharge n'émet pas elle-même `LGPlayerKilledEvent` : le code appelant doit le faire. Les morts différées sont parcourues par groupes de raisons issus d'une `HashMap`, sans ordre contractuel entre raisons. [Mort][game-kill], [structure de file][death-map].
- **Victoire** : un villageois mort peut faire partie des gagnants du village : la liste finale parcourt tous les joueurs de la partie. Les liens amoureux peuvent ensuite modifier cette liste. Les camps effectifs changent avec infection et vampirisation ; être amoureux ne modifie pas directement les getters de camp. [Village][game-village-win], [amoureux][cupidon-win].
- **Priorités** : « NORMAL » ci-dessous désigne une annotation `@EventHandler` sans priorité explicite. Les interactions entre gestionnaires de même priorité ne doivent pas être considérées comme ordonnées par la présente analyse. Plusieurs gestionnaires ne vérifient pas l'annulation reçue d'autres gestionnaires. Les menus sont des interfaces Minecraft ; leurs callbacks vérifient souvent le rôle et le nom de l'objet, sans garde complète « ce joueur joue actuellement ce tour ».

## Inventaire et disponibilité

`V/V` = `VILLAGER / VILLAGE`, `L/L` = `LOUP_GAROU / LOUP_GAROU`. Les surcharges infection/vampirisation ci-dessus s'appliquent à toutes les lignes.

| Classe | Camp déclaré | Ordre | Temps et disponibilité | Ressource |
|---|---|---:|---|---|
| `RVillageois` | V/V | −1 | Aucun tour | Aucun pouvoir |
| `RVoyante` | V/V | 5 | 15 s chaque nuit | Une consultation par nuit |
| `RDetective` | V/V | 6 | 15 s pour les deux choix | Une comparaison par nuit |
| `RGarde` | V/V | 3 | 15 s chaque nuit | Une protection par nuit |
| `RSorciere` | V/V | 19 | 30 s chaque nuit, même après épuisement | Une potion de vie et une de mort pour la partie |
| `RChasseur` | V/V | −1 | 15 s lorsqu'un tir est en attente | Tir déclenché à la mort |
| `RChaperonRouge` | V/V | −1 | Passif | Condition liée à une liste de Chasseurs non vide |
| `RChasseurDeVampire` | V/V | 15 | 15 s si un Vampire effectif est vivant | Une traque par nuit ; riposte automatique |
| `RCorbeau` | V/V | 20 | 15 s chaque nuit | Une marque de deux voix |
| `RCupidon` | V/V | 2 | 15 s, seulement nuit 1 | Une tentative de couple par Cupidon |
| `REnfantSauvage` | V/V | 1 | 15 s tant que son modèle n'est pas choisi | Un modèle |
| `REnfantSauvageLG` | L/L | −1 | Tour collectif des loups après transformation | Aucun choix de modèle supplémentaire |
| `RChienLoup` | V/V | 0 | 15 s, une seule séquence de choix | Choix de camp |
| `RChienLoupLG` | L/L | −1 | Tour collectif des loups si une instance collective existe | Aucun second choix |
| `RDictateur` | V/V | 7 | 15 s pour préparer ; 60 s pour exécuter de jour | Un coup d'État |
| `RPretre` | V/V | 8 | 30 s si un mort admissible existe | Une résurrection |
| `RFaucheur` | V/V | −1 | Passif à la tentative de mort | Marque `faucheur_did` |
| `RMedium` | V/V | −1 | Pendant la nuit | Accès au chat des morts |
| `RMontreurDOurs` | V/V | −1 | Une évaluation par matin | Signal public |
| `RPetiteFille` | V/V | −1 | Pendant le tour collectif des loups | Écoute du chat |
| `RPronostiqueur` | V/V | −1 | Classe non enregistrée et non appelée | Pouvoir dormant de 15 s |

Les indices proviennent de [RoleSort][ordre]. Les camps, délais, limites et comportements sont sourcés dans les fiches suivantes. Le [registre effectif][registre] contient les rôles distribuables de ce tableau, à l'exception du Pronostiqueur et des deux classes de transformation créées dynamiquement.

## Villageois — `RVillageois`

Aucun pouvoir ni gestionnaire événementiel ; timeout `-1`. Sa description se limite à la discussion et au vote. Les morts, liens amoureux, transformations par indicateur et victoires suivent les règles communes. Il constitue aussi le rôle attribué par le Prêtre lors d'une résurrection. [Classe complète][villageois].

## Voyante — `RVoyante`

Chaque nuit, choisit **un autre vivant**. Elle reçoit exactement `cible.getRole().getName()` : le nom du rôle porté, pas le camp effectif ni les indicateurs `infected`/`vampire`. La même cible peut être revue plusieurs nuits ; aucun historique ni compteur permanent n'est stocké. Le résultat est privé, dans le chat et la barre d'action, puis le tour finit. À 15 s sans choix valide, la sélection et la vision sont fermées, sans information ni choix automatique. Aucun événement propre. [Classe][voyante].

**Interactions** : une Sorcière infectée reste annoncée « Sorcière ». Les formes Chien-Loup/Enfant-Sauvage transformées conservent leur nom et ont une couleur dépendant de l'état de leur liste de joueurs ; la Voyante ne reçoit pas une indication explicite « transformé ». Une Voyante infectée peut encore sonder ; vampirisée, elle passe par l'attente inactive commune. [Nom transformé Enfant][enfant-lg], [nom transformé Chien][chien-lg], [camps][player-camps].

## Détective — `RDetective`

Deux autres vivants distincts, en **15 s pour l'ensemble**. Le premier choix est stocké dans `detective_first`. Recliquez le premier : le cache est supprimé et un message d'erreur s'affiche ; il faut donc choisir à nouveau le premier joueur. Se sélectionner est rejeté sans perdre le premier choix. Comparer des cibles déjà examinées une nuit précédente est autorisé. [Source][detective].

Si l'un des camps effectifs est `NEUTRAL`, la réponse « même camp » dépend de l'égalité des **classes de rôles**, sinon elle dépend de l'égalité des `RoleType` effectifs. Elle ne compare jamais `RoleWinType`. Ainsi des rôles de même type loup mais de conditions de victoire différentes peuvent être déclarés alliés ; deux neutres de classes différentes sont déclarés distincts. Infection et vampirisation sont visibles indirectement par cette comparaison. À expiration, le premier choix est effacé et le tour se ferme sans résultat. Aucun gestionnaire événementiel propre. [Comparaison et expiration][detective].

## Garde — `RGarde`

Protège **un vivant, soi compris**, en 15 s. `garde_lastProtected` interdit le même joueur lors de deux sélections successives sans nuit passée entre elles. Le timeout efface cet historique : protéger A, laisser expirer la nuit suivante, puis reprotéger A est permis. Le choix pose le booléen `garde_protected` sur la cible ; plusieurs Gardes sur la même cible ne créent pas plusieurs charges. [Choix][garde-choice].

Au `LGNightPlayerPreKilledEvent` NORMAL, seules les raisons `LOUP_GAROU`, `LOUP_BLANC`, `GM_LOUP_GAROU`, `ASSASSIN` consomment la marque et deviennent `DONT_DIE`. Au `LGVampiredEvent` NORMAL, la marque donne `protect=true` **sans consommation**. Au `LGPreDayStartEvent` NORMAL, toutes les marques de protection sont effacées. La description générale « attaques hostiles » n'est donc pas une liste exhaustive de raisons protégées. [Événements][garde-events].

**Conséquences** : une potion de mort, un incendie, un tir de Chasseur ou un suicide amoureux ne sont pas directement bloqués par le Garde. Cependant une entrée `DONT_DIE` issue d'une attaque antérieure bloque ensuite toute nouvelle mise en file de mort pour cette cible. Inversement, si les loups ont consommé la marque, les Vampires peuvent transformer la cible plus tard cette nuit : la file de morts ne bloque pas leur conversion. Protéger empêche l'infection du Loup Noir lorsque la victime des loups passe en `DONT_DIE`, car le Noir cherche une entrée `LOUP_GAROU`. Infection du Garde ne désactive pas le pouvoir ; vampirisation après sa protection ne retire pas l'effet déjà posé. [File][game-queue], [infection][noir-choice], [conversion Vampire][vampire-choice].

## Sorcière — `RSorciere`

30 s pour choisir entre ne rien faire, vie, mort. Deux ressources indépendantes : `witch_used_life` et `witch_used_death`. **Une seule potion est utilisée par tour**, car toute utilisation termine le tour ; la description ne précise pas cette restriction. Le menu continue d'être présenté après épuisement des deux potions. [Définition et menu][sorciere-menu], [utilisation][sorciere-use].

La cible de vie est la **première** entrée `LOUP_GAROU`, ou, à défaut, la première `DONT_DIE`. Son identité est affichée même si la potion de vie a déjà été consommée. La Sorcière ne choisit pas librement qui sauver. La vie pose son indicateur consommé et retire uniquement l'entrée `(LOUP_GAROU, cible)`. Une cible montrée depuis `DONT_DIE` peut donc consommer la potion sans rien retirer ; une victime `GM_LOUP_GAROU`, `LOUP_BLANC` ou d'une autre raison n'est pas secourue par ce retrait. [Menu et ciblage][sorciere-menu], [vie][sorciere-use], [première entrée][death-map].

La mort permet de choisir **tout vivant, soi compris**, y compris la victime déjà choisie par les loups. Elle marque la potion consommée avant `kill(cible, SORCIERE)` : si la cible est déjà dans la file, l'effet est refusé par le moteur mais la ressource reste consommée. Le bouton de retour permet de revenir au menu avant validation, sans réinitialiser le délai. À expiration, sélection/menu/objet de retour sont nettoyés ; aucune potion non validée n'est consommée. Fermer le menu à la main le rouvre au tick suivant. [Interactions d'interface][sorciere-ui], [utilisation][sorciere-use], [file][game-queue].

Les gestionnaires d'inventaire, interaction et fermeture sont NORMAL. Le contrôle des ressources repose sur les objets retirés du menu : les callbacks de clic ne revérifient pas systématiquement les indicateurs d'utilisation. L'infection conserve ses potions ; la vampirisation empêche ses prochains tours normaux. Aucun traitement particulier de mort ou d'amoureux dans cette classe.

## Chasseur — `RChasseur`

Pas de tour nocturne ordinaire. `LGPlayerKilledEvent` NORMAL ajoute le Chasseur à `needToPlay` si son rôle est celui de cette instance, sa raison n'est pas `DISCONNECTED` et son rôle est actif. Il n'inspecte pas l'annulation de l'événement et n'empêche pas les doublons. L'infection permet donc encore le tir ; la vampirisation le supprime. La mort par amour, potion, Faucheur ou vote est admissible. [Déclenchement][chasseur-events].

Les tirs en attente interrompent `LGDayStartEvent`, `LGGameEndEvent` ou `LGNightStart` (NORMAL), puis reprennent respectivement le jour, le contrôle de victoire ou la nuit. Le Chasseur choisit **un autre vivant**, a 15 s et peut laisser expirer : annonce publique qu'il n'a pas tiré, puis suite de la partie. Contrairement au texte « tu dois éliminer », le timeout ne tire pas au hasard. [Tir][chasseur-shot], [reprises][chasseur-events], [début de nuit][chasseur-night].

Le tir émet `LGPlayerKilledEvent(CHASSEUR)`, puis appelle la mort effective et son contrôle de fin. Le Garde ne l'intercepte pas. Une annulation après sélection provoque un retour immédiat **après** arrêt de la sélection et du minuteur, sans callback de reprise : risque de blocage. Une tentative annulée de tuer le Chasseur peut elle-même avoir déjà ajouté un tir. Les chaînes Chasseur → Chasseur et Chasseur → amoureux sont rendues possibles par la file et les événements de mort ; leur ordre dépend des reprises et des autres gestionnaires. [Source][chasseur-shot].

## Chaperon Rouge — `RChaperonRouge`

Passif, sans ressource ni choix. L'intention affichée est l'immunité aux loups tant qu'un Chasseur est vivant. Le code teste l'existence d'une instance `RChasseur` dont la liste de joueurs est non vide ; un Chasseur infecté ou vampirisé compte donc encore, tant qu'il n'a pas été retiré à sa mort. Une mort du Chasseur seulement prévue pour le matin ne retire pas encore cette protection. [Classe][chaperon].

**Anomalie de priorité logique confirmée** dans le pré-événement LOWEST : la condition est équivalente à `(la cible a ce rôle ET raison LOUP_GAROU) OU (raison GM_LOUP_GAROU ET cible active)`. Conséquences :

- Le Chaperon vampirisé reste protégé contre `LOUP_GAROU`.
- **N'importe quelle cible active** d'une attaque de raison `GM_LOUP_GAROU` est protégée lorsqu'une instance de Chaperon et une liste de Chasseurs non vide existent.
- Le gestionnaire ne filtre pas la partie de l'événement : des parties simultanées peuvent interférer.
- `LOUP_BLANC` n'est pas couvert par cette condition.

Il pose `chaperon_kill` et remplace la raison par `DONT_DIE`. Le gestionnaire NORMAL de fin de tour prévient les loups, ou le Grand Méchant Loup, qu'une cible est immunisée si un vivant actif porte cette marque. Au `LGNightEndEvent` HIGHEST, il avertit et nettoie **seulement ses propres joueurs**. Une marque accidentelle sur une autre classe peut donc persister et provoquer de nouvelles annonces trompeuses. [Prévention et annonces][chaperon]. Le Grand Méchant Loup utilise parfois `LOUP_GAROU` au lieu de `GM_LOUP_GAROU`, ce qui conditionne la branche atteinte. [Choix de raison][gml-reason].

## Chasseur de Vampires — `RChasseurDeVampire`

Tour de 15 s seulement si un vivant a le camp effectif `VAMPIRE`. Traque **un autre vivant**. Est reconnu Vampire si le cache `vampire` est vrai **ou** si le rôle est `RVampire`. Dans ce cas, annonce privée et mise en file `CHASSEUR_DE_VAMPIRE` ; sinon annonce négative. Une victime déjà dans la file ne reçoit pas une deuxième mort, même si le message annonce une attaque réussie. Répéter une cible est autorisé ; timeout sans action. [Classe][chasseur-vampire].

La riposte est codée dans `RVampire` : si la cible n'est déjà ni loup ni Vampire effectif et porte le rôle `RChasseurDeVampire`, elle n'est pas convertie et **le dernier joueur de la liste Vampire** reçoit une mort différée. « Le plus jeune » signifie donc dernier membre de cette liste, sans comparaison d'âge ni tirage aléatoire. Cette branche précède `LGVampiredEvent` et la protection du Garde. Un Chasseur de Vampires infecté est immunisé comme loup dès la branche précédente et ne riposte pas. Il conserve sa traque nocturne. [Riposte][vampire-choice].

## Corbeau — `RCorbeau`

15 s pour marquer **un autre vivant** avec `corbeau_selected=true`. Aucun interdit de répétition entre nuits. Plusieurs Corbeaux visant la même personne ne cumulent pas leurs marques : c'est un booléen. Timeout sans effet. [Choix][corbeau].

À `LGVoteEvent` NORMAL, chaque cible encore vivante marquée perd sa marque, puis une tâche au tick suivant ajoute deux votes par deux nouveaux objets `LGPlayer("Le corbeau")` et annonce la visite. Ces deux objets distincts ont chacun leur vote : **deux voix**, pas une voix basculée deux fois. Ils ne sont pas des participants humains ; ils ne font pas progresser le compteur `votesSize` de votes humains. Le bonus n'est pas ajouté au vote du Capitaine. [Événement][corbeau], [compteur de vote][vote-cast].

À `LGDayEndEvent` NORMAL, les marques des vivants sont retirées. Une cible morte avant le vote ne reçoit pas de voix. Le gestionnaire de vote ignore l'annulation de l'événement : un coup d'État peut supprimer le vote normal alors que la tâche différée du Corbeau tentera d'écrire dans `getVote()` ; la valeur effectivement présente à ce moment dépend de l'état du moteur. Les marques déjà posées ne dépendent plus de la survie ou de l'activité du Corbeau. [Source][corbeau], [création du vote après événement][game-vote].

## Cupidon — `RCupidon`

Seulement la nuit 1, 15 s pour former deux joueurs **vivants distincts, soi compris**. Cliquer deux fois le premier annule ce premier choix. Timeout : aucun couple automatique, premier choix supprimé. `hasPlayersLeft()` teste uniquement `night==1`, sans vérifier sa liste ; la base terminera immédiatement si elle est vide. Chaque Cupidon peut former son couple, sans interdiction de choisir un joueur déjà lié. [Choix][cupidon-choice].

La validation écrit deux références réciproques `inlove`, révèle à chacun le **nom du rôle porté** par l'autre et autorise le canal `!message`. Elle ne révèle pas séparément les indicateurs infecté/vampire. Les préfixes montrent un cœur au partenaire, à soi-même et aux Cupidons de cette instance, via `LGUpdatePrefixEvent` HIGH. Le chat `!` passe dans `AsyncPlayerChatEvent` LOWEST, est annulé pour le chat normal et n'exige ni vie ni rôle actif ; il fonctionne donc aussi après mort ou vampirisation si le lien subsiste. Sans lien, un message `!` produit une erreur privée. [Création][cupidon-choice], [chat et préfixes][cupidon-chat].

**Mort du partenaire** : à `LGPlayerGotKilledEvent` NORMAL, si son partenaire référencé est encore vivant, émettre `LGPlayerKilledEvent(LOVE)` puis, sauf annulation, le tuer immédiatement. Cette mort ne passe pas par les protections de la file nocturne ; elle déclenche les passifs de mort admissibles, dont le Chasseur. La mort de Cupidon ne dissout aucun lien. Infection et vampirisation ne dissolvent pas non plus les liens. [Mort liée][cupidon-death].

**Victoire exacte** : lors du contrôle de fin NORMAL, ne retenir que les vivants dont `RoleWinType != NONE`. S'ils sont exactement deux, si le premier pointe vers le second et si **exactement l'un des deux** est de type loup, définir `COUPLE`. Il n'est pas exigé que la référence inverse soit valide, et des survivants de type de victoire `NONE` peuvent encore vivre. Un calcul incluant les solitaires est présent mais **non utilisé dans ce test**. À la fin HIGH :

- Pour `COUPLE`, ajouter **tous les joueurs de la partie portant un lien**, même morts et même appartenant à d'autres couples.
- Pour toute autre victoire, retirer les amoureux pour lesquels exactement un partenaire est loup, **ou** au moins un partenaire a la victoire `SEUL`.

Un duo solo + villageois n'obtient donc pas automatiquement la victoire de couple par ce contrôleur, tout en pouvant être exclu d'une victoire ordinaire. Les deux propriétés effectives sont réévaluées au moment de la fin ; une infection peut changer le traitement du couple. [Contrôle et gagnants][cupidon-win]. Un Ange ayant rempli sa condition et étant seul Ange gagnant peut aussi imposer `COUPLE`, indépendamment de la règle du dernier duo. [Exception Ange][ange-couple].

**Plusieurs Cupidons / résurrection** : réapparier A avec C écrase la référence de A, mais ne nettoie pas nécessairement l'ancien partenaire B : des chaînes non réciproques deviennent possibles. Le Prêtre efface le cache de la personne ressuscitée seulement ; l'ancien partenaire peut donc continuer à pointer vers elle. Les morts et victoires doivent suivre ces références effectives pour reproduire le plugin, et non une notion idéalisée de paire.

## Enfant Sauvage — `REnfantSauvage`

15 s pour choisir **un autre vivant** comme modèle. L'enfant stocke `enfant_svg=modèle` ; le modèle stocke `enfant_svg_d=enfant`. Le joueur est retiré de la liste de cette instance pour ne plus rejouer ce choix, tout en conservant ce rôle personnel. Il n'existe pas de garde explicite « nuit 1 » : c'est la suppression de la liste qui limite l'action. À expiration, tirage aléatoire parmi les vivants jusqu'à obtenir quelqu'un d'autre, puis mêmes écritures et retrait. Si l'enfant était le seul vivant dans cet état exceptionnel, cette boucle ne pourrait pas terminer. [Choix et expiration][enfant-choice].

À `LGPlayerKilledEvent` HIGHEST, le modèle perd sa référence inverse ; si l'enfant est vivant, pointe encore vers ce modèle et est actif, il rejoint `REnfantSauvageLG`. Il s'agit d'un événement **avant mort effective**, sans vérification de l'annulation : une mort annulée peut transformer l'enfant. La raison de mort n'est pas filtrée, donc une déconnexion peut également déclencher la transformation si son appelant émet cet événement. [Transformation][enfant-trigger].

Deux enfants choisissant le même modèle écrasent son unique `enfant_svg_d` : seul le dernier est retrouvé. Si l'enfant est vampirisé à la mort de son modèle, les références consultées sont consommées avant le test d'activité et il ne se transforme pas. Un enfant infecté reste actif et peut subir la transformation ; son indicateur d'infection n'est pas effacé. Si son modèle est aussi son amoureux, il peut devenir loup avant la propagation du suicide amoureux, puis mourir à son tour. [Source][enfant-trigger], [mort amoureuse][cupidon-death].

### Forme transformée — `REnfantSauvageLG`

Déclare camp et victoire loups, timeout `-1`, aucun tour propre. `join` remplace réellement le rôle personnel, actualise l'objet de rôle et rejoint le rôle collectif `RLoupGarou`. Si cette instance n'existe pas, elle est créée et la liste globale est retriée. Les autres membres des loups sont prévenus. Comme le moteur nocturne travaille sur une copie des rôles, une nouvelle instance créée en cours de nuit n'est pas automatiquement ajoutée à cette copie. [Classe complète][enfant-lg], [copie nocturne][game-tours].

Le texte court et la description de cette classe disent encore « gagne avec le Village », ce qui contredit ses getters. Son nom garde « Enfant-Sauvage » : rouge si au moins un membre possède l'effet invisibilité, sinon vert si sa liste est non vide, rouge si vide. Ce nom est partagé par l'instance, pas calculé pour chaque joueur observé. [Source][enfant-lg].

## Chien-Loup — `RChienLoup`

Au premier tour effectivement ouvert, `already=true` est posé pour toute l'instance ; la base continue néanmoins les joueurs de sa copie séquentielle. Chacun a 15 s pour rester villageois ou devenir loup ; fermer le menu le rouvre au tick suivant. Timeout = rester villageois. Rester villageois conserve la classe `RChienLoup`, sans pouvoir supplémentaire ; ce n'est pas une conversion en `RVillageois`. Un nouveau choix ne sera plus offert après cette séquence. Si aucun joueur n'a encore pu ouvrir le tour parce que tous étaient inactifs, `already` n'a pas été posé. [Choix et limite][chien-choice], [validation][chien-ui].

Choisir les loups crée ou réutilise `RChienLoupLG`, appelle son `join` et actualise l'apparence du joueur. Il n'y a ni cible ni règle de répétition. Les événements d'inventaire et de fermeture sont NORMAL ; aucune interaction amoureuse spécifique ne retire le lien lors du changement de camp. [Source][chien-ui].

### Forme transformée — `RChienLoupLG`

Camp et victoire loups, aucun tour propre. Remplace le rôle personnel et rejoint les instances `RLoupGarou` déjà présentes, avec annonce aux autres membres. **Contrairement à l'Enfant Sauvage transformé, ne crée pas le rôle collectif s'il manque.** Dans une composition sans instance collective, il devient loup du point de vue des camps, mais ce code ne lui donne pas de vote nocturne collectif ; l'attribution des gagnants loups est elle-même portée par le gestionnaire `RLoupGarou`. [Classe][chien-lg], [gagnants loups][loup-win].

Le texte de description continue d'annoncer le Village, et son nom « Chien-Loup » utilise la même coloration collective et trompeuse que l'Enfant Sauvage transformé. Le rôle initial conserve son ancienne appartenance en liste jusqu'à retrait global par la mort ; `already` empêche cependant son tour de choix de revenir. [Sources][chien-lg], [choix initial][chien-choice].

## Dictateur — `RDictateur`

Chaque nuit disponible, 15 s pour préparer le coup ou passer. Le timeout passe sans consommer la ressource. Préparer pose `coup_d_etat` et `just_coup_d_etat`. À `LGMayorVoteEvent` ou `LGVoteEvent` NORMAL, un Dictateur marqué et actif annule le vote et commence la séquence d'exécution. Le tour de jour est public et dure **60 s**. La ressource est consommée en retirant le Dictateur de la liste et en effaçant `just_coup_d_etat` **avant** qu'il choisisse sa victime ; s'abstenir ou laisser expirer consomme donc le coup et conduit ensuite à la nuit. [Préparation][dictateur-prep], [déroulement diurne][dictateur-day].

Victime : **tout vivant, soi compris**. Le code capture d'abord le `RoleType` effectif de la cible, émet `LGPlayerKilledEvent(DICTATOR)`, puis la tue immédiatement. Si cette mort finit la partie, il retourne avant de nommer un Capitaine ou d'appliquer la culpabilité. Sinon : cible de type différent de `VILLAGER` ⇒ le Dictateur devient Capitaine ; cible `VILLAGER` ⇒ mise en file de sa propre mort `DICTATOR_SUICIDE` pour le matin suivant. Un neutre ou un Vampire est donc un « bon choix » selon le code, tout comme un villageois infecté devenu loup effectif. Le test utilise le type capturé **avant** les mutations éventuelles de l'événement. [Exécution][dictateur-kill].

La culpabilité n'est pas interceptée directement par le Garde, dont la liste de raisons ne la contient pas. Comme toute entrée préexistante, elle peut empêcher des attaques nocturnes ultérieures de la même cible d'ajouter une autre raison. `LGDayEndEvent` NORMAL avertit le premier Dictateur de cette raison dans la file. [Source][dictateur-kill], [file][game-queue].

**Limites et risques du code** :

- Un Dictateur mort avant le vote est retiré de la liste et ne prend pas le pouvoir. Un Dictateur vampirisé ne suffit plus à déclencher le coup ; l'infection conserve l'action.
- Si l'événement de vote est déjà annulé par ailleurs, la séquence entre tout de même dans sa boucle. Elle ne recontrôle pas l'activité pour chaque candidat marqué.
- Dans une partie avec plusieurs Dictateurs, l'itérateur ne s'appelle pas récursivement lorsqu'il rencontre un joueur sans `just_coup_d_etat` : la séquence peut rester bloquée sur un Dictateur non participant.
- Annulation de la mort après son choix : retour sans reprise ni minuteur, blocage possible, comme le Chasseur.
- Le bouton d'abstention et les clics d'inventaire utilisent des champs callback partagés par l'instance ; leur validité hors phase n'est pas garantie par des contrôles complets.

Ces points sont des lectures directes des [handlers diurnes][dictateur-day] et de [l'exécution][dictateur-kill], pas des règles de jeu proposées pour Unity.

## Prêtre — `RPretre`

30 s, seulement si sa liste contient un Prêtre et qu'au moins un mort de la partie est `VILLAGER` ou du même `RoleType` effectif que ce Prêtre. Choisir « rien » ou expirer ne consomme pas la résurrection. Le pouvoir permet de choisir **un mort autre que soi**, avec `canSelectDead=true` pendant la sélection. Il ne peut pas sélectionner une simple victime de la nuit encore vivante en attente du matin. [Disponibilité et affichage][pretre-menu], [choix][pretre-choice].

Le callback refuse les vivants ; pour un Prêtre loup effectif, il refuse uniquement les morts `NEUTRAL`, et pour un Prêtre non-loup il refuse tout mort non `VILLAGER`. Ainsi, **un Prêtre infecté peut ramener un loup**, tandis qu'un Prêtre ordinaire ne peut pas ramener un villageois infecté. Le filtre visuel montre uniquement les morts villageois ou du même camp que le Prêtre : un Vampire mort est masqué pour le Prêtre infecté, mais son callback l'accepterait si le sélecteur atteint cette position. L'absence de contrôle de visibilité du sélecteur crée un écart réel entre filtrage visuel et validation ; l'accès ergonomique dépend du client. [Filtres][pretre-menu], [validation][pretre-choice], [sélecteur][player-select].

Une sélection valide ajoute la cible à `ressucited` et retire immédiatement le Prêtre de sa liste, consommant son unique pouvoir. La cible reste morte jusqu'au `LGPreDayStartEvent` HIGHEST, **après résolution des morts nocturnes**. Si elle a encore un objet joueur et est toujours morte, elle devient vivante, son cache est entièrement effacé, son rôle est remplacé par `RVillageois`, son apparence est restaurée et elle rejoint le chat de jour ; une annonce publique est diffusée. La mort ou vampirisation du Prêtre entre sélection et matin ne retire pas cette file. [Résurrection][pretre-resolve], [ordre du matin][game-dawn].

Le cache remis à zéro enlève infection, vampirisation, potions, essence, protection, marques, références d'amour ou de modèle **sur le ressuscité**. Il ne nettoie pas les références conservées chez d'autres joueurs. Ramener un loup avec un Prêtre infecté le fait donc revenir **villageois**, conformément à la transformation codée et malgré l'intérêt de camp du Prêtre. Deux Prêtres peuvent réserver le même mort ; tous deux consomment leur pouvoir, puis le second passage voit que la cible n'est plus morte et l'ignore. [Source][pretre-resolve].

À expiration : objet de retour retiré, sélection arrêtée, `canSelectDead=false`, interface fermée et autres joueurs cachés. La fermeture manuelle du menu est rouverte au tick suivant. Les boutons et la fermeture sont NORMAL. [Expiration][pretre-menu], [abstention et fermeture][pretre-ui].

**Blocage possible déduit du moteur** : si les morts ont posé `endGame=true`, mais qu'une résurrection fait redevenir le contrôle de fin négatif, `endNight()` appelle `checkEndGame()` sans revenir ensuite à `startDay()`. Ce chemin peut laisser la partie sans phase suivante. Aucun test serveur n'a été effectué pour le reproduire. [Branchement précis][game-dawn].

## Faucheur — `RFaucheur`

Passif `LGPlayerKilledEvent` LOWEST, rôle actif requis. Infection conserve l'effet, vampirisation le retire. `faucheur_did` est posé dès la première tentative de mort de ce rôle, **même pour une raison qui ne déclenche aucune vengeance et même si la tentative est annulée ensuite**. Il protège surtout de la réentrance de ses propres événements. [Source][faucheur].

- Raison `LOUP_GAROU` ou `GM_LOUP_GAROU` : choisit au hasard un membre de la liste du rôle collectif `RLoupGarou`, sans filtre supplémentaire de camp, puis fabrique un second événement pour la mort originale. L'événement extérieur est réécrit vers le loup choisi, raison `FAUCHEUR`, et la mort originale est appliquée via le second événement s'il n'est pas annulé. Les loups spéciaux et infectés présents dans la liste peuvent être choisis ; un Faucheur infecté peut lui-même appartenir à cette liste.
- Raison `VOTE` : cherche les premiers joueurs vivants à droite et à gauche dans l'ordre circulaire des emplacements configurés, en sautant trous et morts. Par des événements imbriqués et la réécriture de l'événement extérieur, il tue normalement le Faucheur et ses deux voisins, avec raison `FAUCHEUR` pour les voisins.
- Autres raisons, dont `LOUP_BLANC`, `DICTATOR`, `LOVE`, `CHASSEUR`, `SORCIERE`, `PIRATE` : aucune vengeance dans ce gestionnaire, mais l'indicateur a été posé.

[Algorithme complet][faucheur].

**Bords importants** : les voisins ne sont pas les sièges immédiatement adjacents si ceux-ci sont vides ou morts. Avec un seul autre vivant, droite et gauche peuvent désigner le même joueur ; le code ne déduplique pas, et la surcharge de mort effective ne possède pas de garde générale `isDead()`, d'où doubles annonces/événements possibles. Si la recherche fait un tour complet, elle teste d'abord « vivant » avant « est le Faucheur » : le Faucheur encore vivant peut être retrouvé lui-même. Une liste collective de loups vide peut provoquer `nextInt(0)`. Le gestionnaire ne teste pas `isCancelled()` et modifie la victime extérieure même si un événement imbriqué est annulé ; la cascade peut donc s'écarter de l'intention « emporter quelqu'un avec soi ». [Source][faucheur], [mort effective][game-kill].

La mort par vote d'un Pirate peut être réécrite en `PIRATE` avant que le Faucheur otage soit examiné : cette raison ne déclenche pas sa vengeance. Pour toute interaction à plusieurs gestionnaires LOWEST, l'ordre réel d'enregistrement doit être observé plutôt que supposé. [Pirate][pirate-redirect].

## Médium — `RMedium`

Pas de tour individuel ni ressource. À `LGDayEndEvent` NORMAL, tous les membres de sa liste entrent dans le chat des morts. Les messages qu'il reçoit portent les noms des morts ; ceux qu'il envoie portent uniquement le nom de rôle « Médium », masquant son identité. Après le tour collectif `RLoupGarou`, un Médium actif ayant quitté ce chat le rejoint : cela permet notamment au Médium infecté d'alterner vote/chat des loups et discussion avec les morts. À `LGPreDayStartEvent` NORMAL, les Médiums actifs quittent ce chat. [Classe][medium], [rendu du chat][chat-engine].

**Exception vampirisation** : l'entrée au début de nuit ne vérifie pas `isRoleActive()`, contrairement à la réentrée après loups et à la sortie du matin. Un Médium vampirisé peut donc accéder au chat des morts en début de nuit jusqu'à ce qu'un autre changement de canal le fasse partir, malgré le message général de perte des pouvoirs. Sa mort l'enlève de la liste de Médiums et le fait rejoindre le canal des morts comme un mort ordinaire. Aucun effet particulier sur les liens amoureux, qui disposent de leur canal `!` séparé. [Sources][medium], [camps][player-camps], [mort][game-kill].

## Montreur d'Ours — `RMontreurDOurs`

Passif `LGDayStartEvent` LOWEST ; seulement les membres actifs. Une variable `lastNight` commune à l'instance bloque les recalculs lors des relances du même matin. Pour chacun, il cherche le premier vivant à droite puis à gauche selon l'ordre circulaire des emplacements ; trous et morts sont sautés. Si le voisin a `RoleWinType` différent de `VILLAGE` **et** `NONE`, il diffuse un grognement public puis retourne immédiatement. Au maximum un grognement pour cette instance par matin ; aucune annonce « aucun danger ». [Classe][ours].

Le test porte sur la condition de victoire effective, pas sur l'identité loup : Vampires, solitaires et infectés sont détectables ; les rôles `NONE` ne font pas grogner. L'ours n'inspecte pas directement le camp de son maître ; un Montreur infecté n'émet donc pas automatiquement un signal contre lui-même. Le lien amoureux ne modifie pas ses getters et n'est pas détecté comme camp autonome. Avec des places ordinaires, il examine les voisins vivants, pas toutes les personnes d'un côté. [Source][ours], [camps][player-camps].

Le LOWEST du matin peut produire le grognement **avant** que le Chasseur NORMAL interrompt le jour pour son tir ; la reprise de ce même matin ne recalcule pas les voisins, même si le tir a changé la disposition des survivants. La résurrection du Prêtre a déjà lieu dans le pré-jour et peut, en revanche, affecter les voisins examinés. [Ours][ours], [Chasseur][chasseur-events], [Prêtre][pretre-resolve].

## Petite Fille — `RPetiteFille`

Pas de tour individuel. À `LGRoleTurnEndEvent` NORMAL annonçant un nouveau rôle `RLoupGarou`, chaque Petite Fille active **et non infectée** rejoint son chat en écoute seule. Les messages reçus remplacent le nom de l'émetteur par un pseudonyme pris à l'indice de l'émetteur dans la liste des loups : Loup Glouton, Méchant, Burlesque, Peureux, Malingre, Gentil, Tueur, Énervé, Docteur. Ces neuf pseudonymes ne sont pas tirés au hasard à chaque message. Le code ne donne pas une vue sur les loups ; il espionne leurs messages. [Classe][petite-fille].

Une Petite Fille infectée participe au canal collectif en tant que loup, avec ses règles ordinaires ; une vampirisée ne doit pas rejoindre l'écoute par ce gestionnaire. À la sortie du rôle collectif, le même filtre actif/non infecté appelle `leaveChat()`. **Anomalie** : l'abonnement initial utilise `muted=true`, qui ajoute un auditeur sans changer son canal principal. `leaveChat()` quitte le canal principal, pas nécessairement l'abonnement d'écoute ajouté ; celui-ci peut donc rester dans la liste des auditeurs du chat des loups. Aucun nettoyage explicite de cette inscription n'existe dans la classe. [Canaux][player-chat], [auditeurs][chat-engine].

Plus de neuf membres de la liste collective, ou un émetteur qui n'y figure plus, peut provoquer un index invalide lors du rendu. Le retrait de loups de cette liste peut aussi changer le pseudonyme associé à un survivant. Effets exacts après mort/infection d'une ancienne auditrice : dépendants de ses abonnements résiduels ; la fuite d'abonnement est visible dans le code, sa manifestation complète n'a pas été testée.

## Pronostiqueur — `RPronostiqueur`

Classe présente dans les sources, **absente du registre `loadRoles()` et de `RoleSort`**. Elle ne peut donc pas être distribuée puis appelée par le chemin normal de cette révision. Lui ajouter seulement une configuration ne suffit pas. [Registre][registre], [ordre][ordre].

Son code dormant déclare V/V, 15 s, choix d'un autre vivant. Résultat privé « gentil » si la victoire effective est `VILLAGE` ou `NONE`, « méchant » sinon ; répétitions autorisées et timeout sans résultat. Sa description évoque des pronostics parfois inexacts, mais **aucun tirage, mensonge ou inversion** n'apparaît dans sa méthode : elle applique toujours ce test déterministe. Aucun gestionnaire de mort ni d'événement propre. Les règles communes d'infection/vampirisation s'appliqueraient si son tour était intégré. [Classe complète][pronostiqueur].

## Scénarios de bord concrets à conserver pour la conception

Ces lignes décrivent le plugin. Elles ne recommandent pas de conserver ses anomalies dans le futur jeu.

| Scénario | Résultat du code / limite | Preuve |
|---|---|---|
| Garde protège A ; loups attaquent A ; Sorcière utilise mort sur A | A porte déjà `DONT_DIE` : la mort Sorcière n'est pas ajoutée, mais sa potion est consommée. | [Garde][garde-events], [file][game-queue], [potion][sorciere-use] |
| Garde protège A ; loups attaquent A ; Vampires visent A | L'attaque des loups a consommé la marque ; la conversion peut réussir malgré `DONT_DIE`. | [Garde][garde-events], [Vampire][vampire-choice] |
| A est seul dans `DONT_DIE`, sans victime `LOUP_GAROU` ; Sorcière le sauve | Potion de vie consommée, entrée `DONT_DIE` laissée intacte. | [Cible affichée][sorciere-menu], [retrait][sorciere-use] |
| Voyante sonde un Détective infecté | Elle apprend « Détective », sans révélation explicite de l'infection. | [Voyante][voyante], [camps][player-camps] |
| Détective sélectionne A puis A | Erreur et premier choix effacé ; prochain clic devient un nouveau premier choix. | [Détective][detective] |
| Chasseur meurt par amour | Tir mis en attente s'il est actif ; aucun tir s'il est vampirisé. | [Amour][cupidon-death], [Chasseur][chasseur-events] |
| Chaperon vampirisé attaqué avec raison `LOUP_GAROU`, Chasseur vivant | Protection maintenue malgré son rôle inactif. | [Condition exacte][chaperon] |
| Cible ordinaire attaquée avec raison `GM_LOUP_GAROU`, Chaperon et Chasseur présents | Protection accidentelle de toute cible active ; la marque peut persister hors Chaperon. | [Condition et nettoyage][chaperon] |
| Deux Corbeaux choisissent A | Une seule marque ⇒ deux voix, pas quatre. | [Corbeau][corbeau] |
| Deux Cupidons relient A–B puis A–C | A→C, C→A, B→A : liens asymétriques et cascades possibles. | [Écriture des liens][cupidon-choice] |
| Deux derniers vivants pertinents amoureux, villageois + loup ; un rôle `NONE` vit encore | Le filtre peut déclarer `COUPLE` avec ce troisième vivant. | [Cupidon][cupidon-win] |
| Solo amoureux d'un villageois, sans loup | Le contrôleur de Cupidon ne déclare pas `COUPLE` par cette règle, mais les retire des gains ordinaires. | [Cupidon][cupidon-win] |
| Deux enfants prennent A comme modèle | Seul le dernier occupe la référence inverse et est retrouvé à sa mort. | [Choix][enfant-choice], [déclenchement][enfant-trigger] |
| Le modèle subit une mort ensuite annulée | Transformation possible avant mort réelle, car HIGHEST n'ignore pas l'annulation. | [Enfant][enfant-trigger] |
| Chien-Loup rejoint les loups sans instance `RLoupGarou` | Camp loup, aucune création du tour collectif par cette classe. | [Forme Chien][chien-lg] |
| Dictateur exécute un villageois infecté | Le type effectif loup est un bon choix ; devient Capitaine si la mort n'a pas déjà fini la partie. | [Exécution][dictateur-kill] |
| Dictateur prépare le coup, puis n'exécute personne en 60 s | Coup consommé ; vote normal supprimé ; passage à la nuit. | [Dictateur][dictateur-day] |
| Prêtre infecté ressuscite un loup mort | Retour en Villageois, indicateurs de camp effacés. | [Validation][pretre-choice], [résolution][pretre-resolve] |
| Deux Prêtres réservent le même mort | Deux ressources consommées ; une seule résurrection effective. | [Choix][pretre-choice], [résolution][pretre-resolve] |
| Prêtre ressuscite un amoureux | Son propre lien est effacé ; le partenaire peut conserver une référence vers lui. | [Reset][pretre-resolve], [liens][cupidon-choice] |
| Faucheur meurt avec un seul voisin vivant au vote | Le même voisin peut être traité à droite et à gauche, sans déduplication. | [Faucheur][faucheur] |
| Le Chasseur tue le voisin menaçant après le grognement matinal | Le Montreur ne recalcule pas ce matin lors de la reprise. | [Ours][ours], [Chasseur][chasseur-events] |
| Médium vampirisé commence une nuit | L'entrée au chat des morts reste appelée, car sans contrôle d'activité. | [Médium][medium] |
| Une dixième personne de la liste des loups écrit devant une Petite Fille | Accès hors limites des neuf pseudonymes possible. | [Petite Fille][petite-fille] |
| Configuration d'un Pronostiqueur sans modification du code | Rôle absent du registre et de l'ordre ; pouvoir inutilisé. | [Registre][registre], [ordre][ordre] |

## Limites de certitude

Analyse statique uniquement. Les règles explicites, les prédicats, les caches et les priorités ci-dessus sont vérifiés dans le commit fixé. Les conséquences qui combinent des événements de même priorité, des menus hors phase, des abonnements résiduels ou des cascades réentrantes nécessitent des scénarios serveur pour fixer leur manifestation exacte. Les bugs identifiés doivent faire l'objet d'une décision explicite « reproduire / corriger » avant une spécification Unity ; ce chapitre conserve les deux niveaux, intention textuelle et comportement source.


## Sources épinglées

[player-camps]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L284-L293
[ordre]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RoleSort.java#L3-L25
[game-tours]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L481-L527
[role-tour]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/Role.java#L52-L125
[player-select]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L265-L281
[player-click]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L357-L365
[game-queue]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L186-L192
[game-dawn]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L678-L742
[game-kill]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L529-L582
[death-map]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/utils/MultipleValueMap.java#L12-L55
[game-village-win]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L585-L590
[cupidon-win]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCupidon.java#L206-L252
[registre]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/MainLg.java#L409-L443
[villageois]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVillageois.java#L5-L45
[voyante]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVoyante.java#L11-L74
[enfant-lg]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/REnfantSauvageLG.java#L11-L87
[chien-lg]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChienLoupLG.java#L9-L72
[detective]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RDetective.java#L42-L121
[garde-choice]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RGarde.java#L20-L97
[garde-events]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RGarde.java#L99-L118
[noir-choice]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarouNoir.java#L94-L165
[vampire-choice]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVampire.java#L144-L179
[sorciere-menu]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RSorciere.java#L54-L132
[sorciere-use]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RSorciere.java#L206-L223
[sorciere-ui]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RSorciere.java#L139-L204
[chasseur-events]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChasseur.java#L91-L136
[chasseur-shot]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChasseur.java#L21-L89
[chasseur-night]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChasseur.java#L159-L176
[chaperon]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChaperonRouge.java#L17-L94
[gml-reason]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RGrandMechantLoup.java#L82-L92
[chasseur-vampire]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChasseurDeVampire.java#L22-L100
[corbeau]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCorbeau.java#L18-L111
[vote-cast]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L226-L290
[game-vote]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L848-L872
[cupidon-choice]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCupidon.java#L42-L135
[cupidon-chat]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCupidon.java#L254-L273
[cupidon-death]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCupidon.java#L185-L204
[ange-couple]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RAnge.java#L98-L116
[enfant-choice]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/REnfantSauvage.java#L48-L96
[enfant-trigger]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/REnfantSauvage.java#L98-L116
[chien-choice]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChienLoup.java#L70-L113
[chien-ui]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChienLoup.java#L121-L174
[loup-win]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarou.java#L165-L170
[dictateur-prep]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RDictateur.java#L56-L146
[dictateur-day]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RDictateur.java#L148-L239
[dictateur-kill]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RDictateur.java#L241-L273
[pretre-menu]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPretre.java#L85-L144
[pretre-choice]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPretre.java#L161-L218
[pretre-resolve]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPretre.java#L237-L273
[pretre-ui]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPretre.java#L219-L288
[faucheur]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RFaucheur.java#L20-L136
[pirate-redirect]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPirate.java#L168-L179
[medium]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RMedium.java#L16-L96
[chat-engine]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/chat/LGChat.java#L11-L35
[ours]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RMontreurDOurs.java#L21-L107
[petite-fille]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPetiteFille.java#L16-L75
[player-chat]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L314-L344
[pronostiqueur]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPronostiqueur.java#L7-L72
