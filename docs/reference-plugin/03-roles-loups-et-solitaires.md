# 03 — Loups, Vampires, solitaires et objectifs particuliers

Référence : [leomelki/LoupGarou, commit `8af24d1be5ae912a33c4508a68acf2b10d46928d`](https://github.com/leomelki/LoupGarou/tree/8af24d1be5ae912a33c4508a68acf2b10d46928d). Analyse statique des onze classes indiquées ci-dessous et de leurs interactions ; aucun test du serveur Minecraft n'est revendiqué. « Code » désigne le comportement déduit des conditions exécutables ; « anomalie » indique une divergence probable, à arbitrer avant une adaptation Unity. Le Pirate appartient au Village ; il figure ici pour documenter son interaction avec les objectifs particuliers.

## 1. Socle commun à ces rôles

### Identité, camps et pouvoirs

Trois informations sont distinctes : le rôle principal (`getRole()`), le type courant (`RoleType`) et le camp de victoire courant (`RoleWinType`). L'ajout à une liste de rôle ne remplace le rôle principal que si celui-ci est encore nul. Un Loup spécial peut donc appartenir à sa liste propre et à la liste collective `RLoupGarou`.

La priorité des modificateurs est exactement : cache `vampire=true` → type/camp Vampire ; sinon `infected=true` → type/camp Loup ; sinon valeurs du rôle principal. `isRoleActive()` signifie seulement « le cache vampire est faux » : l'infection du Loup Noir conserve les pouvoirs, tandis que la conversion vampire désactive les tours individuels ordinaires. Un Vampire initial, qui a le rôle `RVampire` mais pas ce marqueur de conversion, reste techniquement actif. Les passifs qui omettent ce contrôle peuvent subsister après conversion. [Identité et activité][identity], [adhésion et tours communs][role]

| Classe | Type initial | Camp de victoire initial | Tour individuel ou collectif | Durée maximale |
|---|---|---|---|---|
| `RLoupGarou` | Loup | Loup | Collectif, chaque nuit si liste non vide | 30 s, raccourcissement à 10 s |
| `RLoupGarouNoir` | Loup | Loup | Après les Loups, si une entrée de mort `LOUP_GAROU` existe et pouvoir disponible | 15 s par joueur |
| `RGrandMechantLoup` | Loup | Loup | Après le Noir, jusqu'au premier événement de mort d'un Loup | 15 s par joueur |
| `RLoupGarouBlanc` | Loup | Solitaire | Après le Grand Méchant Loup, nuits paires seulement | 15 s par joueur |
| `RAssassin` | Neutre | Solitaire | Après le Blanc, chaque nuit | 15 s par joueur |
| `RPyromane` | Neutre | Solitaire | Après l'Assassin, chaque nuit | 30 s par joueur |
| `RVampire` | Vampire | Vampire | Après le Chasseur de Vampires ; repos après conversion réussie | 30 s, raccourcissement à 10 s |
| `RPirate` | Villageois | Village | Après les Vampires, jusqu'à prise d'otage | 15 s par joueur |
| `RBouffon` | Neutre | Aucun | Après le Pirate, uniquement les morts inscrits pour vengeance | 15 s par joueur |
| `RAnge` | Neutre | Village | Aucun tour de nuit | `-1`, non appelé |
| `RSurvivant` | Neutre | Aucun | Après le Garde, avant Voyante et attaques | 15 s par joueur |

L'ordre vient de `RoleSort`, pas de l'ordre de cette table. La première nuit vaut 1 ; le Blanc joue donc individuellement aux nuits 2, 4, 6… La Sorcière agit après le Bouffon. L'ordonnanceur saute les rôles sans joueurs/conditions remplies et conserve un délai de transition de 60 ticks autour des tours. [Ordre][order], [ordonnanceur][scheduler]

Les tours individuels hérités parcourent une copie de la liste des joueurs. Un converti vampire ne reçoit pas son pouvoir ; un faux temps de réflexion précède le suivant : 4–9 secondes pour un rôle à 15 s, 4–19 pour un rôle à 30 s. Les votes collectifs Loup/Vampire et la vengeance du Bouffon remplacent cette boucle et ne suivent pas ce filtre. [Boucle commune][role]

La sélection ordinaire vise les joueurs vivants ; soi-même est sélectionnable en regardant vers le bas, sauf exclusion explicite ou refus dans le rôle. Les fiches ci-dessous précisent ces exclusions. Une cible déjà promise à une mort nocturne reste vivante et sélectionnable jusqu'à la résolution. [Sélection][selection]

### Une attaque annoncée n'est pas encore une mort

`kill(cible, raison)` prépare la mort : si la cible est déjà présente dans la file, même avec `DONT_DIE`, ou déjà morte, l'appel est ignoré. Sinon `LGNightPlayerPreKilledEvent` peut annuler la demande ou modifier sa raison, puis la cible est enregistrée. `DONT_DIE` réserve donc aussi la cible et empêche les attaques suivantes de l'atteindre cette nuit. Les confirmations envoyées par les rôles ne prouvent pas que l'attaque a été enregistrée. [Préparation][pending]

À l'aube, `LGNightEndEvent` est émis **avant** les morts préparées. La résolution ignore `DONT_DIE`, émet `LGPlayerKilledEvent`, puis applique la mort si cet événement n'est pas annulé. Cet événement peut changer la cible et la raison. La mort effective retire le joueur de toutes les listes de rôle puis émet `LGPlayerGotKilledEvent`. La file est une `HashMap` de raisons vers listes : pas d'ordre stable garanti entre raisons, et `get(raison)` renvoie seulement le premier joueur de cette raison. [Aube][dawn], [mort effective][death], [multimap][multimap]

Les morts directes `kill(cible, raison, booléen)` ne passent pas automatiquement par les événements de préparation/demande : l'appelant doit les émettre. La déconnexion utilise directement cette voie. Cela compte pour le Grand Méchant Loup, le Bouffon, le Pirate et les réactions de mort. [Mort effective][death], [déconnexion][disconnect]

### Victoires communes et ordre des événements

Le décompte de base ne s'arrête pas à la parité Loups/Village : il attend l'élimination des camps adverses. Les camps `NONE` du Bouffon et du Survivant ne sont pas comptés. Le résultat `SOLO` exige exactement un vivant de camp Solitaire et aucun vivant de camp Village, Loup ou Vampire. Deux Assassins non convertis encore vivants ne gagnent donc pas ensemble. Les événements peuvent ensuite réécrire ce résultat. [Décompte][endcheck]

Les listes de gagnants sont bâties séparément. Les gagnants de faction peuvent inclure les morts encore dans `inGame`. Les attributions ordinaires ont priorité `NORMAL`; Cupidon modifie la liste à `HIGH`; Blanc, Assassin et Pyromane la vident et la remplacent à `HIGHEST`. Ces trois remplacements effacent donc notamment les gains ordinaires du Survivant et du Bouffon. Les gestionnaires de même priorité ne disposent pas d'un ordre de règles explicite : les rôles sont construits en parcourant une `HashMap`, puis seulement triés pour les tours nocturnes. [Fin][end], [construction][construction], [Cupidon][cupidonwin]

## 2. Loup-Garou — `RLoupGarou`

- **Objectif et accès.** Type et victoire Loup. Le tour utilise toute la liste collective, notamment les Loups spéciaux qui y ont été ajoutés et les infectés intégrés à l'aube. Il ne filtre pas `isRoleActive()`.
- **Vote.** Les participants et spectateurs du scrutin sont cette liste. Le rôle ouvre un chat privé, montre les vivants aux joueurs de type courant Loup et demande une victime. Durée 30 s ; quand tous les participants ont un vote et qu'il reste plus de 10 s, le compte à rebours devient 10 s. Cliquer une deuxième fois sur sa cible retire le vote ; on peut changer de cible. Il n'y a pas de maire pour ce scrutin.
- **Cibles.** Aucune liste noire collective : le code permet de voter contre un autre Loup ou soi-même. Un gagnant unique du vote peut donc être un Loup. En cas d'égalité seulement, le départage aléatoire retient les ex æquo dont le type courant n'est pas Loup. Si tous les ex æquo sont Loups, personne n'est désigné. Sans vote, aucune attaque.
- **Effet.** La cible retenue reçoit une demande `LOUP_GAROU`; le groupe reçoit son nom même si une protection a transformé la demande en `DONT_DIE`. À la fin, fermeture du chat et de la vue nocturne du groupe.
- **Informations.** Préfixe rouge entre membres ; apparence de Loup entre membres durant la nuit. La Petite Fille active et non infectée peut lire ce chat sous des pseudonymes ; elle n'obtient pas les noms réels via ce passif.
- **Victoire.** Sur résultat `LOUPGAROU`, ajout de tous les joueurs de la partie dont le camp courant est Loup, y compris les morts. Le Blanc de camp Solitaire en est exclu sauf modification de camp.

Sources : [déclarations, vote et attaque][wolf], [apparence et victoire][wolfwin], [moteur du scrutin][vote], [Petite Fille][girl].

**Anomalies/limites à arbitrer.** Le texte décrit une chasse des Loups, mais la sélection ne protège pas leurs alliés. Les inscriptions dans le groupe, les préfixes et les apparences reposent sur l'appartenance à la liste ; l'ouverture de vue repose sur le type courant. Ces critères divergent pour des états de conversion mixtes. Le rôle collectif doit exister pour fournir ce tour et son gestionnaire de gagnants : les Loups spéciaux ne le créent pas automatiquement.

## 3. Loup Noir — `RLoupGarouNoir`

- **Camp.** Loup/Loup ; rejoint aussi le groupe `RLoupGarou` s'il existe.
- **Ressource.** Une infection par joueur. Elle est consommée en retirant le Noir de sa liste individuelle ; son rôle principal et sa participation collective restent inchangés. `has_infected=true` est également mémorisé mais n'est pas le verrou principal.
- **Déclenchement.** Le rôle n'est appelé que si sa liste est non vide et si la file contient une raison `LOUP_GAROU`. Il prend la première cible associée. Aucun ciblage libre, aucune infection de la victime `GM_LOUP_GAROU`.
- **Décision.** Menu 15 s : passer ou infecter. Passer/expiration ne consomme rien. Fermer le menu manuellement le rouvre au tick suivant.
- **Effet immédiat.** Marque la cible `infected=true`, `just_infected=true`, retire uniquement sa mort `LOUP_GAROU` de la file. Son camp courant change immédiatement, son rôle principal reste intact et ses pouvoirs restent actifs sauf marqueur vampire préexistant.
- **À l'aube.** Gestionnaire `HIGHEST` de `LGNightEndEvent` : retire `just_infected`, informe la cible, l'ajoute au groupe collectif s'il existe, révèle son nom aux joueurs de type Loup et annonce anonymement l'infection aux autres. Vérifie alors la fin de partie et peut annuler la suite de l'aube **avant la résolution des morts préparées**.

Sources : [règles, condition et menu][black1], [infection et annonce][black2], [inscription et interface][black3].

**Interactions exactes.** Une cible protégée devenue `DONT_DIE` n'est plus infectable par ce mécanisme. Cela empêche normalement d'infecter l'Assassin et le Chaperon protégé. Une fois infectée, la cible est libérée de la file : l'Assassin, le Pyromane ou un autre pouvoir plus tardif peut à nouveau la viser. Le Grand Méchant Loup jouant après le Noir réutilise la raison `LOUP_GAROU` si l'infection a vidé cette catégorie ; la Sorcière peut alors sauver sa victime supplémentaire.

**Anomalies démontrables par lecture.** Si les Loups désignent un Loup, `toInfect` devient nul, mais le titre du menu appelle `toInfect.getName()` avant de construire le menu de passage : exception probable. Avec plusieurs Noirs, le premier peut retirer la seule cible ; le suivant de la copie de liste ne revalide pas l'existence de celle-ci et appelle `getRoleType()` sur nul. Ne pas présenter ces configurations comme des règles fonctionnelles testées.

**Vampires et infection.** Aucune interdiction explicite d'infecter une cible de type Vampire. Un Vampire initial n'a pas le marqueur `vampire` : infecté, il devient Loup pour le type et la victoire tout en restant dans la liste Vampire. Un Vampire issu d'une conversion a ce marqueur : il demeure Vampire malgré `infected=true`, mais est tout de même ajouté à la liste des Loups à l'aube. La priorité des marqueurs et les listes multiples rendent donc possibles des appartenances contradictoires. [Identité][identity], [conversion vampire][vampire2]

## 4. Grand Méchant Loup — `RGrandMechantLoup`

- **Camp et collectif.** Loup/Loup ; rejoint le groupe collectif existant.
- **Pouvoir.** Chaque nuit tant que `lgDied=false`, choisit un autre vivant, sans restriction de camp. Peut attaquer un autre Loup. Durée 15 s ; expiration : personne n'est attaqué. Pas de bouton de passage dédié.
- **Raison.** Si une mort `LOUP_GAROU` existe encore, la nouvelle demande est `GM_LOUP_GAROU`; sinon elle est `LOUP_GAROU`. Une cible déjà dans la file n'est pas attaquée à nouveau.
- **Perte permanente.** Sur `LGPlayerKilledEvent` de la même partie, si la cible courante est de type Loup, `lgDied=true`. Cela inclut Blanc, Noir, infectés, lui-même et autres Grands Méchants Loups. Le verrou concerne toute l'instance du rôle, donc tous ses détenteurs.

Source : [classe complète utile][bigwolf].

**Différences par rapport au texte.** Le texte évoque la mort d'un « autre Loup ». Le code n'exclut pas le détenteur lui-même ; surtout, il observe une demande de mort avant confirmation et ne teste pas l'annulation. Une demande finalement annulée peut donc désactiver le pouvoir. Inversement, une déconnexion de Loup ne déclenche pas ce gestionnaire. Les morts préparées ne coupent pas son tour avant l'aube : un Loup condamné mais pas encore exécuté ne suffit pas à désactiver l'attaque de la nuit en cours.

**Anomalie majeure.** Les gestionnaires Assassin et Chaperon contiennent une condition mal parenthésée qui peut immuniser **n'importe quelle cible active** contre la raison `GM_LOUP_GAROU`. L'existence du gestionnaire Assassin suffit ; pour le Chaperon, il faut aussi un Chasseur dans sa liste. Une attaque du Grand Méchant Loup utilisant à la place la raison `LOUP_GAROU` ne subit pas cette extension universelle. Voir section 13.

## 5. Loup Blanc — `RLoupGarouBlanc`

- **Camp.** Type Loup, victoire Solitaire. Rejoint les Loups collectifs et vote avec eux toutes les nuits où ce groupe joue.
- **Tour propre.** Nuits paires uniquement, 15 s, après le Grand Méchant Loup. Passage volontaire ou expiration : aucune attaque.
- **Cibles.** Un autre vivant appartenant à la **liste** `RLoupGarou`, pas nécessairement un joueur dont le type courant est encore Loup. Les infectés ajoutés à l'aube deviennent donc des cibles à partir des nuits suivantes. Un choix hors liste est refusé sans terminer le tour.
- **Attaque.** Demande de mort `LOUP_BLANC`. Garde et protection du Survivant couvrent cette raison. Les passifs Assassin/Chaperon limités aux raisons Loup ordinaire et Grand Méchant Loup ne la couvrent pas directement.
- **Victoire.** Seulement si le décompte de base fournit `SOLO` et qu'un Blanc est encore dans sa liste : si la liste collective contient plus de joueurs que celle des Blancs, annule la fin (`NONE`); si les tailles sont égales, remplace par `LOUPGAROUBLANC`. À `HIGHEST`, vide les gagnants et y met toute sa liste actuelle.

Sources : [camp, nuits et cible][white1], [passage, inscriptions et victoire][white2].

**Cas particuliers.** Plusieurs Blancs vivants de camp Solitaire empêchent déjà le résultat `SOLO`; le code n'autorise donc pas leur victoire collective malgré l'ajout final de toute la liste. Le gestionnaire final n'a pas de filtre de partie. Si aucun rôle collectif `RLoupGarou` n'a été créé, la validation de cible et certains chemins de victoire déréférencent une référence nulle.

## 6. Vampire — `RVampire`

- **Camp et fréquence.** Vampire/Vampire. `nextCanInfect` vaut 0 au départ ; le tour existe quand `night > nextCanInfect` et la liste est non vide. Une conversion réussie à la nuit N fixe `nextCanInfect=N+1` : repos en N+1, retour en N+2. Aucune conversion, immunité ou protection ne déclenche ce repos.
- **Scrutin.** Même base 30/10 s que les Loups, chat privé, participants/spectateurs dans la liste Vampire. Tous les membres de cette liste sont interdits comme cibles. Les autres vivants, y compris les Loups, sont sélectionnables ; la résistance est vérifiée après le vote. Égalité : tirage parmi les ex æquo dont le type courant n'est pas Vampire. Pas de vote : aucune conversion.
- **Résolution dans cet ordre.** (1) Type courant Loup ou Vampire : immunité, arrêt. (2) Rôle principal Chasseur de Vampires : immunité, demande de mort `CHASSEUR_DE_VAMPIRE` contre le dernier élément de la liste Vampire, puis arrêt. (3) Émet `LGVampiredEvent`; `immuned` est testé avant `protect`. Assassin actif rend immunisé ; Garde ou Survivant protégés peuvent rendre protégé. (4) Sinon conversion.
- **Conversion immédiate.** Informe tous les Vampires et la cible ; marque `vampire=true`, `just_vampire=true`; ajoute la cible à la liste Vampire et met à jour sa carte. Conserve son rôle principal et ses appartenances antérieures. Ses tours individuels ordinaires seront inactifs. Une mort nocturne déjà enregistrée sur elle n'est pas retirée.
- **Annonce publique.** À `HIGHEST` sur `LGNightEndEvent`, nom révélé aux Vampires, annonce anonyme aux autres, puis vérification de victoire avant exécution des morts. À ce stade les condamnés de la nuit sont encore vivants.
- **Victoire.** Résultat `VAMPIRE` : tous les joueurs de camp courant Vampire dans `inGame` gagnent, morts inclus, sous réserve des modificateurs de liste de gagnants. Préfixe violet entre membres. Le bloc de changement d'apparence est commenté et n'est pas actif.

Sources : [déclarations, fréquence et vote][vampire1], [résistance et conversion][vampire2], [annonces et gagnants][vampire3].

**Interactions.** Le Chasseur de Vampires agit avant le groupe : le Vampire qu'il a condamné peut encore voter puisque les morts sont différées. « Le plus jeune » signifie exactement le dernier membre ajouté à la liste, pas un âge conservé séparément. S'il est déjà dans la file des morts, la riposte n'ajoute pas une autre victime. Le test de type précède celui de rôle : un Chasseur infecté par le Noir est immunisé en tant que Loup, sans riposte. Le Garde perd son marqueur lorsqu'il bloque une attaque couverte plus tôt dans la nuit ; il ne protège alors plus la conversion. Le Survivant ne consomme pas son marqueur de cette façon. [Chasseur de Vampires][vampirehunter], [Garde][guard], [Survivant][survivor2]

## 7. Assassin — `RAssassin`

- **Camp.** Neutre/Solitaire.
- **Pouvoir.** Chaque nuit, 15 s, un vivant autre que lui ; demande `ASSASSIN`. Aucune limite de réserve. Expiration : arrêt de la sélection et fermeture de la vue, aucune victime automatique ni message d'échec actif.
- **Résistances supplémentaires.** Assassin actif : annule `LGPyromaneGasoilEvent` sur lui et marque `LGVampiredEvent` comme immunisé. Ces deux résistances sont absentes de sa description affichée, qui mentionne seulement les Loups.
- **Résistance aux Loups.** Le code est équivalent à `(rôlePrincipal == cetAssassin ET raison == LOUP_GAROU) OU (raison == GM_LOUP_GAROU ET cibleActive)`. La première branche ne teste pas l'activité ; la seconde ne teste ni rôle ni partie. L'attaque devient `DONT_DIE` et marque la cible `assassin_protected`.
- **Informations.** Après le tour collectif Loup, chaque marqueur trouvé provoque un message d'immunité aux joueurs de type Loup ; après le Grand Méchant Loup, aux membres de ce rôle. Le marqueur n'est retiré qu'à `LGNightEndEvent`, ce qui peut produire un message hérité d'une attaque antérieure de la même nuit.
- **Victoire.** Sur `SOLO`, si sa liste est non vide, remplace par `ASSASSIN`; s'il y a plusieurs membres et au moins un inactif, ne remplace pas. À `HIGHEST`, vide les gagnants et ajoute toute sa liste. Ce dernier gestionnaire ne filtre pas la partie. Les règles de base exigent déjà exactement un vivant Solitaire.

Sources : [camp et meurtre][assassin1], [résistances et informations][assassin2], [victoire et expiration][assassin3].

**Limites.** Pas d'immunité directe au Blanc, à un autre Assassin, au vote, à la Sorcière, au Bouffon, au Pirate, au Chasseur ou à l'amour. L'immunité au gasoil empêche normalement son ajout à une liste de victimes du Pyromane ; il n'existe pas de second veto spécifique lors de l'incendie. Le défaut de parenthèses contre le Grand Méchant Loup reste actif même après la mort de tous les Assassins, puisque leur gestionnaire reste enregistré jusqu'à la fin de partie.

## 8. Pyromane — `RPyromane`

- **Camp et réserve.** Neutre/Solitaire ; tour de 30 s chaque nuit. Chaque joueur possède sa propre liste persistante `pyromane_essence`, initialisée au premier menu. Pas de limite globale de combustible ou d'allumages.
- **Menu.** Avec une liste vide : passer ou recouvrir. Avec une liste non vide : brûler ou recouvrir ; le bouton « ne rien faire » remplace seulement l'option feu lorsque la liste est vide. Fermer manuellement le menu le rouvre au tick suivant.
- **Recouvrir.** Deux vivants différents, jamais soi-même, jamais une personne déjà dans **sa** liste. Les listes de deux Pyromanes sont indépendantes. La première sélection est mémorisée ; au deuxième choix, résout d'abord la deuxième cible, puis la première via un `LGPyromaneGasoilEvent` pour chacune. Si la partie compte exactement deux vivants, une seule cible suffit.
- **Validation et information.** L'Assassin actif annule l'événement : pas d'ajout et message d'immunité. Sinon la victime apprend qu'elle est couverte de gasoil et rejoint la liste. Le Pyromane reçoit une confirmation avant cette validation ; une confirmation de sélection peut donc être suivie d'un refus d'immunité.
- **Annulation et expiration.** Le bouton de retour au menu existe pendant le choix, mais est retiré dès la première sélection valide. Si le temps expire après une seule sélection, cette cible subit quand même l'événement et peut recevoir le gasoil ; le message final affirme pourtant que le Pyromane n'a rien fait. Si aucune première cible n'existe, expiration sans effet.
- **Brûler.** Pour chaque personne de la liste encore vivante et avec un joueur connecté, prépare `PYROMANE`; vide ensuite toute la liste, y compris les entrées dont la demande a été ignorée. Le pouvoir ne brûle pas et ne recouvre pas durant le même tour.
- **Nettoyage.** À chaque `LGPlayerKilledEvent` de la partie, retire la cible courante de toutes les listes des Pyromanes encore enregistrés. C'est avant confirmation de la mort et sans contrôle de l'annulation.
- **Victoire.** Sur `SOLO`, si la liste des joueurs Pyromanes est non vide, remplace par `PYROMANE`. À `HIGHEST`, remplace tous les gagnants par cette liste, sans filtre de partie dans ce dernier gestionnaire.

Sources : [règles, menu, expiration][pyro1], [feu et sélections][pyro2], [retour, nettoyage et victoire][pyro3].

**Interactions.** Garde et Survivant ne bloquent directement ni le gasoil ni `PYROMANE`. Toutefois une victime déjà enregistrée `DONT_DIE` après une attaque antérieure est ignorée par l'incendie : elle survit et disparaît malgré tout de la liste vidée. Une mort prévue pour un autre motif conserve ce premier motif. La mort ou la conversion du Pyromane ne brûle personne automatiquement. La conversion conserve le cache mais désactive ses prochains tours individuels.

## 9. Pirate — `RPirate`

- **Camp.** Villageois/Village, modifiable par infection/conversion comme les autres.
- **Ressource.** Une prise d'otage pour toute la partie. Tour de 15 s tant qu'il n'a pas choisi ; passer ou expirer laisse la ressource disponible. Peut passer depuis le menu ou durant la sélection.
- **Cible.** Un autre vivant, sans restriction de camp, y compris une personne déjà condamnée pour l'aube ou déjà otage d'un autre Pirate.
- **Effet.** Le Pirate mémorise `pirate_otage=cible`; la cible mémorise `pirate_otage_d=pirate`. Le Pirate quitte sa liste de tours. L'otage reçoit immédiatement le nom et le rôle de son ravisseur ; le reste de la partie n'est pas informé à ce moment.
- **Substitution.** À `LOWEST` sur `LGPlayerKilledEvent`, seulement raison `VOTE`, cible portant un otage et pouvoir actif : retire immédiatement la clé `pirate_otage`; si l'otage est vivant et que son lien inverse désigne encore ce Pirate, annonce publiquement le Pirate, remplace la victime par l'otage et la raison par `PIRATE`.
- **Échec.** Otage déjà mort ou lien inverse écrasé : pas de remplacement, le Pirate meurt normalement ; la clé est consommée quand même. Une conversion vampire empêche la substitution ; l'infection Loup la conserve.

Sources : [camp et tour][pirate1], [choix, substitution et passage][pirate2].

**Conséquences.** Aucun échange contre une mort nocturne, un tir du Chasseur, le Dictateur, l'amour ou une déconnexion. Un otage Pirate ne substitue pas à son tour puisque la raison est déjà `PIRATE`. Un otage Ange ou Bouffon ne remplit pas son objectif de mort `VOTE`. Un otage Chasseur actif conserve sa réaction ; un otage Faucheur ne déclenche pas sa vengeance de vote. Plusieurs Pirates sur le même otage : seul le dernier lien inverse reste valide. La clé inverse n'est pas nettoyée lors de la substitution. Le gestionnaire se fonde sur le cache et l'activité, pas explicitement sur le rôle principal de la personne condamnée.

## 10. Bouffon — `RBouffon`

- **Camp.** Neutre/Aucun. Sa présence ne retarde pas les fins de camp ordinaires.
- **Déclenchement.** Sur `LGPlayerKilledEvent`, rôle principal Bouffon, raison `VOTE` et pouvoir actif : l'ajoute à `needToPlay`, annonce sa vengeance et lui indique sa réussite. Il n'annule pas la mort ni ne termine la partie.
- **Moment du gain réel.** `bouffon_win=true` est posé **au début de son prochain tour nocturne de vengeance**, pas à sa condamnation. Le joueur est retiré de `needToPlay` à ce moment. Si la partie se termine entre sa mort et ce tour, il n'est pas marqué gagnant malgré l'annonce de réussite.
- **Vengeance.** La boucle spéciale fait jouer ces morts sans contrôle `isRoleActive()`. 15 s ; sélection d'un vivant autre que lui ayant effectivement voté contre lui dans le scrutin de jour conservé par `LGGame.getVote()`. Les noms des votants avec objet joueur sont affichés ; les morts sont refusés à la sélection. La décision du capitaine n'ajoute pas à elle seule celui-ci aux votants.
- **Effet.** Une seule demande `BOUFFON`, puis fin du tour. Pas de cible automatique à l'expiration. Le timeout arrête la sélection mais ne ferme pas explicitement la vue ouverte.
- **Victoire finale.** À priorité normale, tout joueur toujours dans `inGame`, ayant encore ce rôle principal et `bouffon_win=true`, est ajouté aux gagnants quel que soit le résultat final. Pas de vérification du camp actuel à cette étape.

Sources : [camp et description][jester1], [vengeance][jester2], [déclenchement et victoire][jester3].

**Interactions/anomalies.** L'historique du vote terminé est conservé : `LGVote.remove` n'efface la cible du dictionnaire que si le vote n'est pas terminé. Un Bouffon infecté reste actif et peut obtenir sa vengeance en plus d'une victoire Loup ; un Bouffon converti Vampire ne déclenche pas normalement cette vengeance. Un otage du Pirate meurt avec raison `PIRATE`, donc n'y a pas droit. Une victime déjà `DONT_DIE` ne peut pas être tuée par la vengeance plus tard dans la nuit. Les victoires spécifiques Assassin/Blanc/Pyromane effacent le gain du Bouffon à `HIGHEST`. Le marquage initial se fait sur une demande de mort et n'ignore pas les événements annulés. [Historique conservé][voteremove], [préparation][pending]

## 11. Ange — `RAnge`

- **Camp.** Type Neutre, mais camp de victoire **Village dès le départ**. Il compte donc dans les vivants du Village avant sa transformation.
- **Pas de pouvoir nocturne.** `getTimeout=-1`, absent de l'ordre des tours.
- **Fenêtre d'objectif.** À chaque `LGVoteEvent` de la partie, stocke le numéro de nuit courant et pose `vote=true`; rappelle son objectif aux Anges vivants actifs. En fonctionnement ordinaire il ne reste Ange que pour le premier vote.
- **Réussite.** Écoute la mort effective `LGPlayerGotKilledEvent` : raison `VOTE`, rôle principal Ange, numéro de nuit égal à celui mémorisé et pouvoir actif. Ajoute alors la victime à sa liste de gagnants.
- **Fin immédiate.** Lors du prochain contrôle de fin, une liste non vide impose `ANGE`; s'il y a exactement un Ange gagnant avec une clé `inlove`, impose plutôt `COUPLE`. Sur résultat `ANGE`, ajoute la liste des Anges gagnants.
- **Échec.** À `LGDayEndEvent`, après incrémentation du numéro de nuit, si un vote a été signalé et que la nuit vaut celle mémorisée + 1, remplace tous les Anges encore dans sa liste par des Villageois ordinaires, crée ce rôle si nécessaire, vide la liste Ange et actualise l'affichage. Le message d'échec exige l'activité ; le remplacement lui-même est inconditionnel.

Source : [classe et événements][angel].

**Cas limites.** Un Ange tué la première nuit ne remplit pas l'objectif. Un Ange otage, tué par Dictateur ou par Chasseur ne le remplit pas non plus. Un Ange infecté reste actif : sa victoire spéciale reste possible tant que son rôle principal est Ange. Lors d'un échec, son rôle devient Villageois mais ses marqueurs ne sont pas effacés : il peut rester infecté Loup ou converti Vampire. Le déclencheur est l'émission de `LGVoteEvent`, sans contrôle de son annulation : un vote empêché par un autre pouvoir peut quand même conduire à l'échec à la nuit suivante. L'Ange amoureux fait gagner via la logique Couple même si la mort entraîne aussi celle du partenaire ; il ne vérifie pas ici les camps ni l'état vivant du partenaire. [Cupidon et morts liées][cupidondeath], [Cupidon et gagnants][cupidonwin]

## 12. Survivant — `RSurvivant`

- **Camp.** Neutre/Aucun ; ne retarde pas les fins de camp ordinaires.
- **Réserve.** `survivant_left=2` à l'adhésion initiale. Chaque nuit, même à zéro, le tour de 15 s peut être appelé : passer ou, s'il reste une charge, se protéger. Zéro charge : uniquement passer. Aucune cible externe.
- **Activation.** Décrémente immédiatement la réserve et pose `survivant_protected=true`, même si aucune attaque n'aura lieu. Expiration/passage ne consomme rien. Fermer manuellement le menu le rouvre au tick suivant.
- **Couverture réelle.** Sur `LGNightPlayerPreKilledEvent`, dans la même partie, marqueur présent et pouvoir actif : transforme `LOUP_GAROU`, `GM_LOUP_GAROU`, `LOUP_BLANC` ou `ASSASSIN` en `DONT_DIE`. La description ne mentionne que les Loups, mais la liste couvre aussi l'Assassin.
- **Vampires.** Sur `LGVampiredEvent`, le marqueur seul rend protégé ; ce gestionnaire ne teste pas `isRoleActive()`. La protection n'est pas consommée par une attaque ou une tentative de conversion.
- **Expiration de protection.** Sur `LGPreDayStartEvent`, retire le marqueur des joueurs actifs uniquement, après la résolution des morts. Un marqueur porté par un joueur devenu inactif n'est donc pas effacé par ce gestionnaire.
- **Victoire.** À priorité normale, si sa liste est non vide et le résultat n'est pas `ANGE`, ajoute tous ses membres aux gagnants. La mort retire normalement de cette liste : le critère usuel est survivre. Le gestionnaire ne teste ni activité ni camp courant et permet aussi Vampire, Couple ou égalité comme résultats associés. Toutefois les remplacements `HIGHEST` des trois rôles solitaires l'effacent.

Sources : [réserve et menu][survivor1], [activation, couvertures et expiration][survivor2], [gain final][survivor3].

**Limites.** Pas de protection directe contre vote, Sorcière, Pyromane, Bouffon, Pirate, Chasseur, Chasseur de Vampires, Faucheur ou amour. Une attaque couverte plus tôt ayant créé `DONT_DIE` peut indirectement empêcher une autre attaque nocturne non couverte. Le compteur est contrôlé lors de la construction du menu ; le gestionnaire de clic doré le décrémente sans second contrôle de disponibilité, de phase ou d'identité du menu. Cette fragilité d'interface ne constitue pas une règle de jeu à reproduire tacitement.

## 13. Interactions transversales et ordre des priorités

### Protections et morts

| Étape / priorité | Traitement concerné | Conséquence fonctionnelle |
|---|---|---|
| Préparation nocturne, `LOWEST` | Chaperon : condition Loup/Grand Méchant Loup mal parenthésée | Avec Chasseur dans sa liste, peut protéger toute cible active de `GM_LOUP_GAROU` avant les autres protections |
| Préparation nocturne, `NORMAL` | Garde, Survivant, Assassin | Modifient la raison en `DONT_DIE`; un gestionnaire suivant qui attend la raison d'origine peut alors ne plus agir |
| File des attaques | Refus de tout doublon de cible | Une protection enregistrée peut bloquer indirectement Sorcière, Pyromane ou Bouffon plus tard dans la nuit |
| Demande de mort, `LOWEST` | Pirate | Change victime et raison avant les gestionnaires ordinaires : l'otage ne meurt pas par `VOTE` |
| Demande de mort, `LOWEST` | Faucheur | Contre Loup ordinaire/Grand Méchant Loup, entraîne un membre aléatoire de la liste collective ; les autres raisons n'activent pas cette vengeance |
| Demande de mort, `NORMAL` | Grand Méchant Loup, Pyromane, Bouffon, Chasseur | Réagissent avant confirmation, sans `ignoreCancelled=true` déclaré |
| Demande de mort, `HIGHEST` | Enfant Sauvage | La cible finale peut provoquer une transformation de l'enfant dont elle est le modèle |
| Mort effective | Retrait de toutes les listes ; `LGPlayerGotKilledEvent` | Cupidon tue le partenaire avec raison `LOVE`; l'Ange enregistre sa réussite uniquement ici |
| Fin de nuit, `HIGHEST`, avant morts | Noir et Vampire | Annonce des conversions et contrôle de victoire, susceptibles d'arrêter l'aube avant les morts |
| Pré-début du jour | Garde et Survivant | Nettoient les protections temporaires après les morts |

Sources : [Chaperon][red], [Garde][guard], [Assassin][assassin2], [Pirate][pirate2], [Faucheur][reaper], [Enfant Sauvage][wild], [Cupidon][cupidondeath], [aube][dawn]. L'ordre entre gestionnaires de même priorité ne doit pas être inventé : il faut le rendre explicite dans une future spécification Unity.

La Sorcière propose de sauver le premier `LOUP_GAROU`, ou à défaut le premier `DONT_DIE`. Sa potion retire seulement `LOUP_GAROU`. Elle ne sauve donc directement ni `GM_LOUP_GAROU`, ni Blanc, ni Assassin, ni Pyromane, ni Bouffon ; une cible `DONT_DIE` proposée peut consommer une potion sans modifier la file. [Sorcière : cible][witch1], [Sorcière : effets][witch2]

Le Chasseur actif prépare son tir sur les demandes de mort autres que `DISCONNECTED`, y compris `PIRATE`, `PYROMANE` ou `BOUFFON`. Il peut différer la fin de partie pour tirer ; la résolution ne doit donc pas être réduite à une suppression de joueur suivie d'un unique calcul de gagnants. [Chasseur][hunter]

La résurrection du Prêtre remet le cache à zéro et remplace le rôle par Villageois ; les marqueurs infection, conversion, gasoil possédé, protection, victoire Bouffon, amour et otage ne sont pas des droits immortels de l'ancien rôle. Ses critères d'éligibilité reposent sur les types courants : un Prêtre ordinaire ne ressuscite pas les Neutres de cette fiche. [Résurrection][priest]

### Paramétrage et états persistants

Les instances de rôle existent seulement si leur quantité configurée est positive. Un rôle dont les joueurs sont tous morts conserve ses gestionnaires jusqu'à la fin : ses anomalies globales peuvent continuer à agir. Blanc, Noir et Grand Méchant Loup cherchent un groupe `RLoupGarou` existant ; ils n'en créent pas. `Role.join` décrémente aussi `waitedPlayers` lors d'une adhésion secondaire, ce qui rend le paramétrage et l'ordre d'attribution pertinents pour les effectifs. [Construction][construction], [adhésion][role], [fin et désinscription][end]

| État | Portée et conservation |
|---|---|
| `infected`, `vampire` | Joueur ; priorité Vampire sur infecté ; conservés lors d'un simple changement de rôle |
| `just_infected`, `just_vampire` | Joueur ; consommés par l'annonce d'aube |
| `lgDied` | Instance Grand Méchant Loup ; permanent, commun à tous ses joueurs |
| `nextCanInfect` | Instance Vampire ; repos commun à toute la faction |
| `pyromane_essence` | Liste propre à chaque Pyromane ; vidée à l'allumage, nettoyée sur demandes de mort |
| `pirate_otage` / `pirate_otage_d` | Deux liens joueur→joueur ; lien inverse écrasable, pas de nouvelle ressource après mort de l'otage |
| `needToPlay`, `bouffon_win` | File de vengeances du rôle et réussite persistante individuelle |
| `survivant_left`, `survivant_protected` | Charges individuelles et marqueur temporaire ; activité conditionne le nettoyage |
| Liste `winners` de l'Ange | Réussites de mort par vote, distinctes de la liste de joueurs vivants du rôle |

Les menus Noir/Pyromane/Pirate/Survivant reconnaissent principalement rôle et objet cliqué, sans vérifier systématiquement phase, fenêtre exacte, activité et ressource au moment de l'action. Leur état de menu/callback est partagé par instance de rôle, alors que les tours des joueurs sont séquentiels. Les scénarios de clic tardif ou d'événement externe exigeraient un test dédié ; ils ne sont pas prétendus validés ici.

## 14. Scénarios de référence à conserver comme cas de validation

Ces résultats sont des déductions statiques, pas des tests exécutés. Ils distinguent fidélité au plugin et corrections éventuelles à décider.

| Situation initiale et action | Résultat attendu selon les conditions du code |
|---|---|
| Les Loups votent unanimement contre un autre Loup | La cible peut recevoir `LOUP_GAROU`; aucune interdiction collective |
| Égalité entre un Loup et un Villageois au vote des Loups | Le tirage d'égalité ne conserve que le Villageois |
| Tous les ex æquo sont des Loups | Pas de cible retenue par le départage propre aux Loups |
| Garde protège A ; Loups ciblent A ; Pyromane brûle A | A devient `DONT_DIE`; feu ignoré comme doublon ; liste du Pyromane néanmoins vidée |
| Garde protège A ; Loups attaquent A ; Vampires ciblent A | Le blocage Loup a retiré `garde_protected`; conversion possible si aucune autre résistance |
| Survivant protégé subit attaque Loup puis tentative vampire | `DONT_DIE` et refus vampire, marqueur conservé jusqu'au pré-début du jour |
| Noir infecte la victime collective, puis Grand Méchant Loup vise B | Si aucune autre entrée Loup ne subsiste, B reçoit `LOUP_GAROU`; Sorcière peut le sauver |
| Noir tente de jouer après une attaque collective contre un Loup | `toInfect=null`, puis accès au nom : exception probable |
| Deux Noirs ; le premier consomme la seule victime | Le second peut accéder à une cible nulle ; absence de revalidation individuelle |
| Assassin configuré ; Grand Méchant Loup attaque un Villageois actif avec `GM_LOUP_GAROU` | Immunité globale due au défaut de parenthèses, même si l'Assassin est mort |
| Un Loup se déconnecte | Mort directe ; le verrou du Grand Méchant Loup n'est pas posé par son gestionnaire |
| Nuit 1 puis nuit 2 avec Blanc vivant | Vote collectif les deux nuits ; attaque individuelle seulement nuit 2 |
| Vampire convertit avec succès en nuit 3 | Repos nuit 4 ; prochain tour possible nuit 5 |
| Vampires visent un Loup, un Assassin actif ou une cible protégée | Échec sans repos imposé la nuit suivante |
| Vampires visent le Chasseur de Vampires | Immunité et demande de mort du dernier Vampire de la liste, sans repos de conversion |
| Les Vampires convertissent le dernier adversaire déjà condamné pour l'aube | Le contrôle sur `LGNightEndEvent` peut déclarer la victoire avant cette mort |
| Pyromane choisit une seule cible puis expire | Gasoil appliqué à cette cible si non immunisée ; message final contradictoire « rien fait » |
| Pyromane vise un Assassin actif et B | Assassin refusé ; B recouvert ; le tour est consommé sans remplacement de la cible immune |
| Pirate prend A ; autre Pirate prend ensuite A | Le premier perd la validité du lien inverse ; le second est le ravisseur reconnu |
| Pirate condamné avec Bouffon pour otage | Bouffon meurt sous `PIRATE`, sans vengeance ni réussite de vote |
| Bouffon condamné ; la partie se termine immédiatement | Pas de `bouffon_win`, donc pas de gain Bouffon enregistré |
| Bouffon joue sa vengeance puis un Assassin gagne | Le gain Bouffon ajouté à priorité normale est effacé à `HIGHEST` |
| Ange infecté gagne le premier vote | Objectif Ange encore actif ; peut imposer `ANGE` malgré son camp Loup courant |
| Ange survit au vote puis devient Villageois en étant infecté | Rôle principal Villageois, type/camp Loup conservés |
| Survivant reste seul avec un Solitaire | `SOLO` possible puisque Survivant est `NONE`; attribution spécifique du Solitaire efface sa victoire |
| Deux Assassins de camp Solitaire restent vivants | `solo>1` maintient `NONE`; pas de victoire collective des Assassins |
| Aucun vivant de camp Village/Loup/Vampire/Solitaire, mais un Survivant | Résultat de base `EQUAL`; le Survivant peut être ajouté aux gagnants malgré ce libellé |

## Sources épinglées

Les plages ci-dessous ont été relevées dans le clone du commit indiqué. Elles servent à retracer le comportement, sans recopier les implémentations.

[identity]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L284-L293
[selection]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGPlayer.java#L265-L281
[role]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/Role.java#L23-L125
[order]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RoleSort.java#L3-L25
[scheduler]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L481-L527
[pending]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L186-L193
[dawn]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L666-L733
[death]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L529-L582
[multimap]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/utils/MultipleValueMap.java#L12-L55
[endcheck]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L878-L903
[end]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L584-L631
[construction]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGGame.java#L324-L394
[disconnect]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/listeners/JoinListener.java#L74-L85
[wolf]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarou.java#L60-L143
[wolfwin]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarou.java#L157-L195
[vote]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L68-L290
[voteremove]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/classes/LGVote.java#L485-L490
[girl]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPetiteFille.java#L53-L73
[black1]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarouNoir.java#L80-L128
[black2]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarouNoir.java#L136-L194
[black3]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarouNoir.java#L196-L225
[bigwolf]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RGrandMechantLoup.java#L57-L119
[white1]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarouBlanc.java#L64-L115
[white2]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RLoupGarouBlanc.java#L116-L165
[vampire1]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVampire.java#L67-L143
[vampire2]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVampire.java#L144-L179
[vampire3]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RVampire.java#L180-L227
[vampirehunter]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChasseurDeVampire.java#L58-L98
[assassin1]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RAssassin.java#L23-L77
[assassin2]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RAssassin.java#L79-L125
[assassin3]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RAssassin.java#L127-L154
[pyro1]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPyromane.java#L80-L149
[pyro2]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPyromane.java#L158-L249
[pyro3]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPyromane.java#L250-L305
[pirate1]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPirate.java#L58-L115
[pirate2]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPirate.java#L123-L211
[jester1]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RBouffon.java#L21-L56
[jester2]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RBouffon.java#L58-L122
[jester3]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RBouffon.java#L124-L149
[angel]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RAnge.java#L23-L117
[survivor1]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RSurvivant.java#L32-L116
[survivor2]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RSurvivant.java#L122-L165
[survivor3]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RSurvivant.java#L187-L200
[guard]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RGarde.java#L99-L118
[red]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChaperonRouge.java#L54-L93
[reaper]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RFaucheur.java#L59-L134
[wild]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/REnfantSauvage.java#L98-L116
[cupidondeath]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCupidon.java#L195-L203
[cupidonwin]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RCupidon.java#L206-L250
[witch1]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RSorciere.java#L94-L120
[witch2]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RSorciere.java#L206-L222
[hunter]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RChasseur.java#L59-L175
[priest]: https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/src/main/java/fr/leomelki/loupgarou/roles/RPretre.java#L187-L270
