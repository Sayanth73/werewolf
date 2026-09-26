# Matrice de permissions à reprendre dans les plans de phase 4

Préparation de l’orchestrateur le 26 septembre 2026 pendant l’exécution de 03-01. Cette matrice dérive des CONTEXT 03–05 ; elle ne prétend pas décrire une implémentation déjà livrée. Elle complète le mapping technique à faire après la phase 3. Les adaptations sont celles de l’agent sous délégation, sans nouvelle approbation humaine présumée.

## Présentation et action nocturne

Dans toutes les cellules, les noms du tour et les informations publiques du roster restent accessibles. « Voir les vivants » signifie recevoir et afficher leurs avatars/regards autorisés, jamais obtenir leurs rôles cachés. La caméra reste au siège du destinataire. Tout acteur de pouvoir doit être connecté et vivant au moment de validation ; une victime loup en attente reste vivante jusqu’à l’aube.

| Destinataire | Jour ordinaire | Annonce/transition de nuit | Tour Voyante | Tour Loups | Tour Sorcière |
|---|---|---|---|---|---|
| Villageois vivant | Voir les vivants, vote si admissible | Sommeil | Sommeil | Sommeil | Sommeil |
| Loup vivant | Voir les vivants, vote si admissible | Sommeil | Sommeil | Voir les vivants ; vote collectif et texte Loups | Sommeil |
| Voyante vivante | Voir les vivants, vote si admissible | Sommeil | Voir les vivants ; consulter un autre vivant une fois | Sommeil | Sommeil |
| Sorcière vivante | Voir les vivants, vote si admissible | Sommeil | Sommeil | Sommeil | Voir les vivants ; victime loup connue, une potion maximum ou passer |
| Petite Fille vivante | Voir les vivants, vote si admissible | Sommeil | Sommeil | Sommeil ; texte Murmures anonymisé en lecture seule | Sommeil |
| Mort connecté, tout rôle | Voir les vivants, observer scrutins publics | Sommeil | Sommeil | Sommeil | Sommeil |
| Déconnecté | Aucun flux réseau | Aucun flux | Aucun flux | Aucun flux | Aucun flux |

Un tour absent est sauté ; aucune phase individuelle pour Villageois/Petite Fille. Au décès effectif, appliquer simultanément mort, rôle public et nouveaux droits, puis vérifier la victoire. Le rôle privé de chacun reste connu de son détenteur ; les informations déjà légitimement reçues ne sont pas « oubliées » par une garantie cryptographique.

## Texte : lecture et écriture distinctes

| Canal | Lecture | Écriture |
|---|---|---|
| Commun, salon/fin | Tous connectés | Tous connectés |
| Commun, partie | Tous participants connectés | Vivants dans les phases diurnes autorisées |
| Morts, partie | Morts connectés | Morts connectés, y compris nuit |
| Loups | Loups vivants pendant leur tour | Loups vivants pendant leur tour |
| Murmures | Petite Fille vivante pendant le tour des loups | Jamais |

Murmures est une projection spécifique produite avant sérialisation : texte libre et pseudonyme opaque, sans vrai AuthorId, nom, siège, vote, cible ni compteur réservé. Les canaux non accessibles n’émettent aucun nouvel extrait, badge ou activité. Les règles existantes de révocation/retour salon de phase 3 restent en vigueur ; l’éventuelle consultation d’un historique déjà reçu ne crée aucun nouvel abonnement ou rattrapage brut. Les séquences de vue/chat n’exposent pas les mutations d’un canal caché.

## Exceptions à vérifier explicitement

- **Capitaine mort connecté :** il peut choisir son successeur uniquement dans sa succession et son délai de 30 s ; cela ne lui redonne ni droit de vote, ni pouvoir de rôle, ni écriture dans Commun, ni regard d’un vivant. En dehors de cette exception, la garde vivant s’applique.
- **Succession interrompant un tour :** conserver Day/Night séparément de `CaptainSuccession` dans l’unique continuation et dans la projection de permissions. En contexte Day, garder la visibilité diurne, l’écriture Commun des vivants et les droits vocaux de jour. En contexte Night, tous restent endormis, y compris l’ancien Capitaine mort : aucun avatar ou regard distant n’est révélé ; Commun reste en lecture seule, Morts reste accessible aux morts, et le vocal principal suit la règle nocturne et son option de silence, sans ouverture due au seul nom `CaptainSuccession`. Pendant la succession, suspendre le scrutin et les pouvoirs interrompus ainsi que les accès Loups/Murmures liés à leur tour ; seul `ChooseSuccessor` bénéficie de l’exception du Capitaine mort connecté. Son choix passe par une liste de vivants autorisée, sans réveil visuel. Reprendre ensuite l’échéance originale et les bulletins encore valides selon D-04, avec recalcul des droits. Vérifier les deux contextes et l’option de silence nocturne en phase 5.
- **Sorcière condamnée :** pouvoir encore autorisé avant l’aube ; se sauver est valide. Une cible déjà condamnée ne consomme pas sa potion de mort sur refus. Les effets et consommations sont atomiques et dédupliqués.
- **Reprise d'un pouvoir après succession :** le nouveau TurnId n'est pas une nouvelle nuit et ne recharge aucune ressource ni action. Préserver l'échéance d'origine, les effets en attente et le dernier résultat privé. À l'expiration ou à la disparition du rôle actif, avancer une seule fois sans choix automatique. La phase suivante encore non commencée part de l'instant de reprise/résolution avec sa durée normale ; ne pas l'antidater à l'échéance passée du tour interrompu. Une action réussie avait déjà fermé le tour ; ne jamais rouvrir ce tour fermé pour permettre une seconde action.
- **Dernier résultat Voyante :** conserver seulement la dernière consultation validée dans la vue personnelle permet sa lecture après la transition immédiate, y compris si son propriétaire meurt ensuite. Ce maintien d'une information déjà reçue n'autorise ni nouvelle consultation ni diffusion à un autre destinataire ; le retour au salon le purge. La Sorcière conserve son tour et sa connaissance de la victime même avec les deux potions épuisées.
- **Fin/interruption :** le résultat autoritaire révèle les rôles selon le contrat ; une perte d’hôte avant réception du résultat est une interruption, sans gagnant fabriqué. Un résultat déjà reçu reste consultable après fermeture de la connexion, avec sortie vers l'accueil et aucune action réseau. Un rôle spécial n’autorise jamais une action après fin.
- **Hôte local :** son interface consomme la même projection que celle d’un invité de son rôle ; les références serveur ne sont pas une source UI.

## Cas négatifs à conserver

Pour chaque destinataire, inspecter les octets avant le rendu : rôle tiers, retour Voyante, victime/potions, auteur Murmures, bulletins, texte et regard. Tester la même commande répétée, la nouvelle commande après consommation, l’expiration avant Tick, la mort et la révocation avec un writer retenu. Une mutation privée sans changement public ne doit modifier ni la vue ni la séquence ni le nombre de vues envoyées à un tiers. Les phases et échéances publiques restent observables.

Cette matrice n’ajoute ni rôle, ni résurrection, ni vision spéciale à la Petite Fille. Les paroles volontaires du vocal commun restent possibles conformément au choix du créateur.
