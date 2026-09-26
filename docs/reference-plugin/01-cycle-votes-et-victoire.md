# Cycle de partie, votes et victoire

Analyse statique du commit `8af24d1be5ae912a33c4508a68acf2b10d46928d` de `leomelki/LoupGarou`. Les durées sont celles demandées au scheduler, pas des mesures chronométrées. Aucun serveur Minecraft n'a été exécuté pour cette étude.

## 1. Configuration et démarrage

- `MainLg` maintient une référence `currentGame`. `loadConfig()` crée une nouvelle partie dont la capacité est la somme des effectifs de rôles configurés. Le changement de configuration ne modifie donc pas directement les participants de l'ancienne instance.
- La configuration initiale contient une liste de places vide et un exemplaire de chaque rôle enregistré. Le registre contient **29 rôles sélectionnables**. Les deux variantes transformées et le Pronostiqueur ne sont pas enregistrés comme rôles de départ.
- Une arrivée est acceptée seulement si la partie n'est ni terminée ni démarrée et s'il reste une place. Le joueur rejoint le chat de jour.
- `autoStart` est fixé à `false`. La commande `/lg start <joueur>` vérifie les places puis appelle `updateStart()`. La partie ne démarre que lorsque le nombre de participants est exactement égal à sa capacité.
- Le compteur initial utilise `timeLeft=6`, décrémenté toutes les 20 ticks : il affiche 5 à 1, puis lance la partie au sixième passage. Un départ peut annuler ce compteur.
- Chaque joueur reçoit une place aléatoire sans remise. L'indice de place est conservé : il sert aux pouvoirs reposant sur les voisins. La marche est bloquée ; l'orientation reste utile pour désigner des cibles.
- Les rôles configurés sont instanciés, puis distribués aléatoirement sans remise. Une courte animation précède la distribution effective. Le tableau public expose les effectifs des rôles encore vivants, pas seulement les camps.
- La première nuit est annoncée avec un délai nominal de 10 secondes. Les nuits suivantes utilisent normalement 5 secondes.

Sources : [configuration et registre](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/MainLg.java#L93-L111), [commandes de lancement](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/MainLg.java#L249-L281), [registre complet](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/MainLg.java#L396-L439), [admission et compteur](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L194-L295), [placement et attribution](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L296-L420).

## 2. Séquence générale

```mermaid
flowchart TD
    A[Attente et configuration] --> B[Placement et attribution des rôles]
    B --> C[Annonce de nuit]
    C --> D[Chats de jour fermés et vue masquée]
    D --> E[Tours nocturnes dans RoleSort]
    E --> F[Événement de fin de nuit]
    F --> G[Résolution des morts en attente]
    G --> H[Réveil et événements avant le jour]
    H --> I{Fin de partie ?}
    I -->|Oui| J[Calcul des gagnants]
    I -->|Non| K[Ouverture du jour]
    K --> L[Élection ou succession du capitaine si nécessaire]
    L --> M[Discussion pendant le vote du village]
    M --> N[Résolution du vote et réactions]
    N --> O{Fin de partie ?}
    O -->|Oui| J
    O -->|Non| C
```

Ce schéma est le chemin ordinaire. Les événements annulables permettent aux rôles d'interrompre puis de reprendre ce chemin ; le détail de ces interruptions est dans les chapitres des rôles. Il n'existe pas ici de phase de débat séparée avec son propre chronomètre : le jour mène aux votes.

### Nuit

1. `LGNightStart` est émis avant le délai de tombée de nuit. Une annulation arrête cette transition.
2. Si le capitaine est mort, il désigne un successeur avant la nuit ; voir section 4.
3. Au terme du délai, le compteur de nuits augmente, les vivants quittent leur canal d'écriture de jour, les ambiances sonores changent et `day=false`.
4. `LGDayEndEvent` est émis, puis tous les participants reçoivent `hideView()`.
5. Une copie de la liste des rôles est parcourue. Un délai de 60 ticks (nominalement 3 secondes) précède chaque reprise de la séquence. Les rôles sans tour ou sans participants sont sautés au sein du même passage.
6. `LGRoleTurnEndEvent` est émis **avant** le contrôle d'éligibilité du rôle suivant. Il peut donc annoncer un rôle qui sera sauté. Un dernier événement avec `newRole=null` précède la fin de nuit.

Sources : [transition nocturne et boucle des rôles](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L429-L528).

### Ordre nocturne complet

Chien-Loup → Enfant sauvage → Cupidon → Garde → Survivant → Voyante → Détective → Dictateur → Prêtre → Loups-Garous → Loup-Garou noir → Grand Méchant Loup → Loup-Garou blanc → Assassin → Pyromane → Chasseur de vampires → Vampire → Pirate → Bouffon → Sorcière → Corbeau.

Un rôle absent de `RoleSort` n'a pas de tour nocturne ordinaire. Les capacités déclenchées par événement restent possibles. Le rôle peut aussi redéfinir son ordre ou sa disponibilité ; les chapitres 02 et 03 priment pour ces cas.

Source : [RoleSort](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RoleSort.java#L3-L25).

### Plusieurs joueurs du même rôle

La classe `Role` fait agir ses participants successivement, avec un délai individuel. Les tours collectifs peuvent redéfinir ce comportement, notamment les loups. Un personnage dont le pouvoir est inactif occupe un faux tour avec attente aléatoire : la formule est `4 + nextInt((timeout / 3) * 2 - 4)` secondes, avec division entière. Cette formule ne convient pas à toutes les petites valeurs de délai ; elle ne constitue pas une validation universelle des compositions.

Les objets de rôle sont partagés par leurs participants : un champ stocké dans l'objet peut représenter une ressource commune plutôt qu'une ressource par joueur. Il faut vérifier chaque rôle avant d'autoriser plusieurs exemplaires.

Source : [contrat commun des rôles](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/Role.java#L52-L125).

## 3. Mort nocturne : programmation et exécution sont distinctes

### Programmer une victime

`kill(joueur, raison)` ne tue pas immédiatement. Il refuse un joueur déjà mort ou déjà présent dans la file, émet `LGNightPlayerPreKilledEvent`, puis ajoute la victime si l'événement n'est pas annulé. Les rôles peuvent modifier la raison, par exemple en `DONT_DIE`.

**Conséquence importante : `DONT_DIE` occupe aussi la place de la victime dans la file.** Une attaque ultérieure utilisant cette même méthode est ignorée tant que cette entrée reste présente. Cela peut étendre une protection au-delà de ce qu'indique sa description.

Source : [programmation des morts](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L186-L192).

### À l'aube

1. Les annonces et ambiances du lever du jour sont envoyées **avant** `LGNightEndEvent`. Cet événement peut annuler la suite.
2. Le moteur parcourt les morts en attente ; `DONT_DIE`, les personnages déjà morts et les références de joueur absentes sont ignorés.
3. Pour chaque autre entrée, `LGPlayerKilledEvent` peut annuler, remplacer la victime ou changer sa raison de mort.
4. La mort effective est appliquée par `kill(joueur, raison, false)`. Elle cache le joueur, retire ses participations aux rôles, révèle publiquement son rôle et les marqueurs infecté/vampire, puis émet `LGPlayerGotKilledEvent`.
5. Le mort écrit dans le canal spectateur et écoute le canal du village.
6. La file est vidée. Si aucune mort principale n'a été exécutée par cette boucle, le message « personne n'est mort cette nuit » est envoyé ; le compteur ne représente pas nécessairement toutes les morts secondaires déclenchées ailleurs.
7. `day=true`, rétablissement de la vue, puis `LGPreDayStartEvent`. Les résurrections et certains tirs différés interviennent à ce stade.

Sources : [mort effective](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L529-L582), [résolution de l'aube](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L666-L734).

**Précision vérifiée dans les sources épinglées le 26 septembre 2026 : cause publique de la mort nocturne.** `kill` diffuse le message associé à la raison interne ; `SORCIERE` réutilise le même message que `LOUP_GAROU`. Le public apprend la mort pendant la nuit et le rôle révélé, sans distinction entre poison et attaque de la meute. La raison technique reste distincte dans la file serveur ; l’exposer comme un champ différent dans une projection Unity ajouterait une information absente de cette annonce. [Messages de raisons](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/events/LGPlayerKilledEvent.java#L23-L26).

### Ordre et appels directs

- La file regroupe les victimes par raison dans une `HashMap`. L'ordre global des raisons n'est pas contractuellement stable ; ce n'est pas un ordre garanti des attaques.
- `entrySet()` construit une copie aplatie. Modifier la file pendant sa résolution ne reconstruit pas la copie déjà parcourue.
- L'appel à `kill(joueur, raison, booléen)` exécute directement la mort et **n'émet pas** lui-même `LGPlayerKilledEvent`. Le code appelant doit l'émettre s'il veut offrir cette interception. Les déconnexions et certaines réactions ne suivent donc pas exactement la même chaîne.
- Des vérifications de fin sont exécutées plusieurs fois autour d'une mort. Un handler de vérification avec effets de bord peut être appelé avant la fin effective.

Sources : [structure de la file](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/utils/MultipleValueMap.java#L12-L54), [appel direct et contrôles de fin](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L529-L582).

## 4. Capitaine, jour et votes

### Jour et capitaine

`startDay()` rétablit les canaux de jour, émet `LGDayStartEvent`, traite la succession éventuelle, puis attend 40 ticks. S'il n'y a aucun capitaine et qu'il reste plus de deux vivants, une élection commence. Sinon le vote d'élimination commence directement.

L'élection dure au maximum 180 secondes ; quand tous ont voté, le temps restant est ramené à 20 secondes s'il était supérieur. Un ex æquo est départagé aléatoirement entre les premiers. En absence de résultat, le moteur choisit un vivant aléatoirement. Le vote d'élimination commence immédiatement ensuite.

Le capitaine n'a pas une voix double dans `LGVote`. Il tranche les égalités du vote d'élimination. Lorsqu'il meurt, il dispose de 30 secondes pour désigner un vivant ; sans réponse, un vivant est choisi aléatoirement. Cette succession peut se présenter au début du jour ou avant la nuit, et la reprise réémet les événements de transition correspondants.

Sources : [jour et succession](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L735-L792), [élection](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L814-L832), [succession avant nuit](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L439-L459).

### Mécanisme commun des votes

- Participants et spectateurs du vote sont deux listes différentes. Le vote diurne prend les vivants comme participants et tous les joueurs comme observateurs.
- Une nouvelle cible remplace l'ancien choix. Sélectionner à nouveau la même cible annule le vote.
- Le changement est annoncé aux observateurs. Le compteur et pourcentage de voix sont affichés au-dessus de la cible ; un indicateur privé montre sa propre cible.
- Il s'agit d'une pluralité : le plus grand nombre de voix gagne, sans seuil de majorité absolue.
- Quand tous ont voté, le compteur peut être raccourci. Un marqueur `votesSize=999` évite un second raccourcissement ; annuler ensuite un vote ne rend pas les 180 secondes initiales.
- Les votes artificiels du Corbeau passent par le même mécanisme, avec un votant sans joueur Minecraft. Ils affectent les voix reçues sans compter comme un participant ayant voté.
- Le filtrage des cibles se partage entre la sélection de joueur, la liste d'interdiction et les callbacks du rôle. `LGVote.vote()` n'est pas, seul, un validateur complet des actions réseau.

Sources : [entrée et résultat du vote](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L59-L213), [changement et raccourcissement](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L226-L289), [affichage](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L299-L349).

### Résultat du vote d'élimination

| Situation | Comportement |
|---|---|
| Un joueur est premier | Événement de mort pour raison `VOTE`, puis mort effective si non annulée. |
| Aucun vote | Aucune élimination. |
| Ex æquo sans capitaine | Aucune élimination. |
| Ex æquo avec capitaine et au moins une voix | 30 secondes pour choisir parmi les ex æquo. |
| Capitaine ne tranche pas | Choix aléatoire parmi les ex æquo ; pas de grâce automatique. |
| La mort est annulée par un rôle | Le callback ordinaire s'arrête ; le rôle doit assurer la reprise. |
| Une victoire est reconnue | La nuit suivante n'est pas lancée par ce callback. |

Sources : [départage](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L113-L213), [vote du village](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L848-L873).

`LGVote.remove()` retire le participant mort. Tant que le vote n'est pas terminé, il enlève aussi les voix qui le visent, mais ne retire pas explicitement sa voix contre une autre cible et ne recalcule pas tout le compteur. Après clôture, les bulletins restent consultables, ce qui sert au Bouffon. La sélection du capitaine n'appelle pas explicitement `stopChoosing()` à sa conclusion : anomalie à tester avant de reproduire ce comportement.

Source : [retrait du vote](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L485-L490), [conclusion du départage](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L170-L209).

## 5. Victoire : calcul initial puis modifications des rôles

Le moteur compte les **camps de victoire effectifs** des vivants : village, loups, solitaire et vampire. Les rôles neutres dont le camp de victoire vaut `NONE` n'entrent pas dans ces quatre compteurs.

| État des vivants comptés | Résultat de base |
|---|---|
| Village et loups encore présents | Partie continue, même avec autant ou davantage de loups. |
| Village seul, sans solitaire ni vampire | Victoire du village. |
| Loups seuls, sans solitaire ni vampire | Victoire des loups. |
| Un solitaire seul, sans village, loups ni vampire | Résultat `SOLO`, spécialisé ensuite par le rôle. |
| Vampires seuls, sans les trois autres camps | Victoire vampire. |
| Plusieurs solitaires, ou solitaire avec un autre camp, ou vampires avec un autre camp | Partie continue. |
| Aucun des quatre camps comptés | Égalité initiale, sous réserve des événements. |

**Les loups ne gagnent donc pas automatiquement à la parité numérique.** Après ce calcul, `LGEndCheckEvent` autorise les remplacements, notamment les victoires particulières. Puis `LGGameEndEvent` constitue une liste de gagnants ; le résultat collectif et la victoire personnelle sont deux notions distinctes. Des joueurs morts peuvent gagner avec leur camp ; des rôles peuvent ajouter ou retirer des gagnants.

Sources : [calcul complet](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L875-L903), [gagnants du village et fin](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L585-L648), [types de résultat](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGWinType.java#L7-L21).

Une fin annulée ne nettoie pas la partie. Une fin acceptée ferme les inventaires, annule le minuteur principal, désinscrit les listeners des rôles, révèle l'issue individuelle, rétablit vue et déplacement, puis réinscrit les joueurs connectés dans la partie d'attente courante. Le redémarrage automatique après 30 secondes est commenté.

## 6. Événements à préserver dans la conception

| Moment | Événement | Peut modifier le déroulement ? |
|---|---|---|
| Admission | `LGGameJoinEvent` | Notification. |
| Avant délai de nuit | `LGNightStart` | Annulable. |
| Entrée dans la nuit | `LGDayEndEvent` | Notification et effets des rôles. |
| Passage entre rôles | `LGRoleTurnEndEvent` | Notification avec rôle précédent/suivant. |
| Programmation d'une victime | `LGNightPlayerPreKilledEvent` | Annulation ou modification de raison. |
| Avant résolution de l'aube | `LGNightEndEvent` | Annulable ; conversions possibles. |
| Avant mort, si émis par l'appelant | `LGPlayerKilledEvent` | Annulation, victime ou raison modifiable. |
| Après mort effective | `LGPlayerGotKilledEvent` | Réactions secondaires. |
| Après réveil, avant jour normal | `LGPreDayStartEvent` | Annulable ; tirs différés, résurrection. |
| Début du jour | `LGDayStartEvent` | Annulable. |
| Élection / vote village | `LGMayorVoteEvent` / `LGVoteEvent` | Annulables. |
| Changement de tête du vote | `LGVoteLeaderChange` | Notification. |
| Test de fin | `LGEndCheckEvent` | Résultat modifiable. |
| Attribution de victoire | `LGGameEndEvent` | Annulable ; liste de gagnants modifiable. |
| Tentative de conversion vampire | `LGVampiredEvent` | Cible, immunité et protection modifiables. |
| Tentative d'asperger | `LGPyromaneGasoilEvent` | Annulable ; cible modifiable. |
| Affichage personnalisé | `LGSkinLoadEvent`, `LGUpdatePrefixEvent`, `LGCustomItemChangeEvent` | Apparence, préfixe ou contraintes modifiables. |

Source : [déclarations des événements](https://github.com/leomelki/LoupGarou/tree/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/events). Les priorités de chaque rôle sont détaillées dans les annexes. Les handlers de même priorité, les modifications de collections et les tâches différées demandent une validation en exécution avant toute promesse de reproduction bit à bit.

## 7. Scénarios transversaux à vérifier lors du portage

Ces scénarios sont des cas de recette dérivés du code, **pas des tests déjà exécutés**.

| ID | Situation | Attendu / question de fidélité |
|---|---|---|
| CYCLE-01 | Nombre de joueurs différent de la composition | Le démarrage normal n'a pas lieu. |
| CYCLE-02 | Deux exemplaires d'un rôle à tour individuel | Tours successifs ; vérifier séparément si leurs ressources sont communes. |
| CYCLE-03 | Rôle inactif mais encore représenté | Faux délai plutôt que saut immédiat dans la boucle commune. |
| DEATH-01 | Protection remplace la mort par `DONT_DIE`, puis autre attaque | La deuxième programmation par `kill(joueur, raison)` est ignorée. |
| DEATH-02 | Victime tuée par réaction avant son entrée nocturne | Son entrée est sautée lorsqu'elle est déjà marquée morte. |
| DEATH-03 | Plusieurs raisons de mort dans la même nuit | Ne pas supposer un ordre de résolution chronologique. |
| VOTE-01 | Tous votent puis un joueur retire sa voix | Raccourcissement conservé. |
| VOTE-02 | Égalité et capitaine inactif | Victime aléatoire parmi les ex æquo après 30 secondes. |
| VOTE-03 | Aucun vote lors de l'élection | Capitaine aléatoire parmi tous les vivants. |
| VOTE-04 | Un votant meurt ou quitte avant clôture | Contrôler la voix résiduelle et le compteur ; comportement hérité potentiellement incorrect. |
| END-01 | Deux loups et deux villageois | Aucune victoire de base à la parité. |
| END-02 | Dernier loup meurt mais un solitaire vit | Pas encore de victoire du village. |
| END-03 | Un rôle ajoute un gagnant, puis un autre vide la liste | Résultat personnel dépendant des priorités ; voir chapitre 03. |
| END-04 | Une résurrection annule un état de fin à l'aube | Risque de jour non relancé : `endGame` local est mémorisé avant `LGPreDayStartEvent`. |
| ADMIN-01 | Arrêt forcé | Passage par la fin avec résultat `EQUAL`, donc les hooks de fin restent impliqués. |

Le portage Unity devra décider explicitement de la correction des anomalies. Cette référence ne les convertit pas automatiquement en règles souhaitées.
