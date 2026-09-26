# Référence fonctionnelle du plugin LoupGarou

**Projet cible :** jeu Unity de Loup-Garou 3D, Windows et macOS, destiné à Steam.

**État :** référence issue d'une analyse statique du code, à consulter obligatoirement à chaque étape du projet : question de fonctionnement, décision, plan, implémentation, modification, correction, test et revue. Cette consigne s’applique à tous les agents et sous-agents, conformément au bloc prioritaire d’`AGENTS.md`. Les comportements décrits ne sont pas des résultats de tests en jeu et les anomalies ne sont pas des choix de conception approuvés.

## Source figée

- Dépôt : [leomelki/LoupGarou](https://github.com/leomelki/LoupGarou).
- Révision étudiée : [`8af24d1be5ae912a33c4508a68acf2b10d46928d`](https://github.com/leomelki/LoupGarou/commit/8af24d1be5ae912a33c4508a68acf2b10d46928d), commit du 1er décembre 2024.
- Plugin Java `1.1.0`, compilation configurée pour Java 8 et Spigot `1.15.1-R0.1-SNAPSHOT`, dépendances ProtocolLib et Lombok. [Configuration de compilation](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/pom.xml).
- Tous les liens de code des chapitres pointent sur cette révision, pour éviter qu'une évolution du dépôt change la référence.

## Décisions exprimées par le créateur du jeu

1. Créer un jeu indépendant dans Unity pour Windows et macOS, publiable sur Steam.
2. Réunir les personnages autour d'une place ou d'un feu, avec une visibilité dépendant de la phase.
3. Prendre l'ensemble du fonctionnement du plugin comme base d'étude : les règles ne doivent pas être remplacées par une variante générique du Loup-Garou.
4. Prévoir un **chat vocal principal** et des **canaux textuels dépendant des rôles et des phases**.
5. Avancer avec GSD, de façon interactive et étape par étape, en maîtrisant la consommation des modèles IA.

Le chat vocal est une demande du projet Unity. Aucun mécanisme de transmission de voix n'a été trouvé dans le code étudié ; ses permissions précises ne peuvent donc pas être déduites du plugin.

## Lire le fonctionnement exact

| Chapitre | Contenu |
|---|---|
| [01 — Cycle, votes et victoire](reference-plugin/01-cycle-votes-et-victoire.md) | Configuration, attribution, ordre nocturne, événements, file des morts, capitaine, votes, égalités, victoires et cas transversaux. |
| [02 — Rôles du village et liens](reference-plugin/02-roles-village-et-liens.md) | Pouvoirs, délais, protections, amoureux, transformations, résurrection, interactions et Pronostiqueur non enregistré. |
| [03 — Loups et rôles solitaires](reference-plugin/03-roles-loups-et-solitaires.md) | Meute, infection, vampires, solitaires, otages, Bouffon, Ange, Survivant et modifications des gagnants. |
| [04 — Visibilité, chats et interactions](reference-plugin/04-visibilite-chats-et-interactions.md) | Qui voit qui, informations secrètes, canaux d'écriture et d'écoute, contrôles, morts, déconnexions et ajout du vocal. |
| [05 — Inventaire de couverture](reference-plugin/05-inventaire.md) | Classes de rôle, registre, ordre, empreintes des sources et index des événements. |

## Ce que cette lecture change dans notre compréhension

- La partie commence par l'attribution et une première nuit. Le plugin ne prévoit pas un débat chronométré séparé du vote diurne.
- Les pouvoirs nocturnes suivent un ordre fixe ; certains rôles réagissent à des événements sans posséder de tour propre.
- Être tué immédiatement, être programmé pour mourir à l'aube et perdre son pouvoir sont trois états différents.
- Le rôle d'origine, le camp effectif, le camp de victoire et les informations visibles par un autre joueur sont distincts.
- Le capitaine départage les égalités ; il ne dispose pas d'une voix double dans le moteur de vote.
- Les loups ne gagnent pas automatiquement quand ils atteignent la parité avec le village.
- La lecture et l'écriture dans un chat sont indépendantes. Les morts peuvent lire le village sans y écrire ; d'autres écoutes sont propres aux rôles.

Ces points sont développés et sourcés dans les chapitres ci-dessus.

## Règles, anomalies et décisions Unity

Les chapitres distinguent trois catégories :

1. **Comportement du code** : ce qu'exécutent les branches de cette révision.
2. **Intention déclarée** : ce qu'indiquent descriptions et commentaires lorsqu'ils diffèrent du code.
3. **Point à valider** : résultat sensible à l'ordre des événements, aux callbacks, à l'environnement Minecraft ou à une politique Unity encore non choisie.

Exemples à ne pas transformer silencieusement en exigences : protections trop larges du Grand Méchant Loup dues aux conditions booléennes ; abonnements d'écoute persistants ; voix résiduelles après une mort ; conflits entre victoire, résurrection et reprise du jour.

## Limites de la référence

- Les 32 classes concrètes de rôle sont couvertes : 29 enregistrées, deux variantes transformées et un Pronostiqueur dormant. Les chapitres ne signifient pas que toutes doivent être développées dans le premier jalon.
- L'étude couvre le moteur, les rôles, les événements et les interactions joueur/chat. Les wrappers de paquets Minecraft sont des éléments d'infrastructure ; leur présence est inventoriée, mais ils ne sont pas une architecture à transposer dans Unity.
- Les scénarios décrits sont des bases de recette. Aucune campagne exhaustive des combinaisons de rôles n'a été exécutée.
- Les cartes archivées et le pack de ressources externe n'ont pas été inspectés visuellement. Les sons et apparences décrits proviennent des appels du code, pas d'une observation du rendu.
- Il faudra des essais du plugin ou des tests ciblés pour trancher les comportements dépendant du runtime et des événements de même priorité.

## Réutilisation et sortie Steam

Le [README source](https://github.com/leomelki/LoupGarou/blob/8af24d1be5ae912a33c4508a68acf2b10d46928d/README.md) déclare une licence CC BY-NC 4.0 et une restriction d'usage commercial. Cette analyse ne constitue pas une autorisation de réutiliser son code ou ses ressources dans un produit commercial. Le projet Unity devra disposer de droits adaptés pour les éléments effectivement repris. À ce stade, seuls des documents d'analyse sont ajoutés au projet ; le dépôt du plugin a été consulté dans une copie temporaire.

## Suite du cadrage GSD

Cette référence répond à la demande de comprendre le plugin avant de demander au créateur de réexpliquer ses règles. Elle alimente le futur `PROJECT.md` ; elle ne remplace pas la validation du périmètre de la première version.

Les décisions encore ouvertes concernent surtout les ajouts du jeu : permissions du vocal selon phase et état du joueur, présentation des canaux textuels, caméra, direction artistique, compositions de lancement, corrections des anomalies héritées et périmètre du premier jalon jouable.

On reprendra ces décisions une par une après lecture de cette référence, sans lancer automatiquement l'implémentation Unity.
