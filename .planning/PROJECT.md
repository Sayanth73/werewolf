# Loup-Garou 3D — nom de travail

> Cadrage, cinq types de rôles, 41 exigences et feuille de route en six phases approuvés par le créateur le 25 septembre 2026. La phase 1 est planifiée en six plans séquentiels contrôlés ; les trois premiers sont exécutés et la démo Mac locale est disponible. L’architecture réseau/vocal et les compositions des parties restent à définir ; le premier Player Unity Mac est lancé et le paquet Windows compilé ; le personnage assis, le cercle 6–12 et la caméra à 360° sont vérifiés ; village, lumière et recette complète restent à livrer.

## Priorité active — 26 septembre 2026

Le créateur demande d’exécuter en autonomie les phases **2 → 3 → 4 → 5**, sur le socle local existant. Les graphismes restants (01-04 à 01-06) seront repris ensuite, avant la recette finale de phase 6. Le skill `apple-design` est obligatoire pour toutes les interfaces, adapté à Unity et aux deux plateformes. Les choix d’implémentation courants sont délégués ; les dépenses, services nécessitant un accès absent et preuves humaines restent explicitement distingués.

## What This Is

Un jeu Unity de Loup-Garou en 3D pour Windows et macOS, destiné à une publication sur Steam. Des amis se réunissent autour d'un feu, vivent les phases de jour et de nuit, utilisent leurs pouvoirs secrets et débattent en vocal jusqu'à la victoire d'un camp.

La première version jouable accueille de 6 à 12 joueurs dans des parties privées accessibles par invitations et codes de salon. Le fonctionnement de `leomelki/LoupGarou`, déjà étudié, sert de référence détaillée pour les règles, les rôles et leurs interactions.

Les cinq types de rôles retenus pour ce premier jalon sont Villageois, Loup-Garou, Voyante, Sorcière et Petite Fille, avec la fonction de Capitaine. Les compositions exactes selon le nombre de joueurs restent à définir.

La direction artistique choisie est **médiévale stylisée**, avec des personnages expressifs, un feu chaleureux et un village mystérieux. La direction de la [première planche](../docs/art/concepts/01-personnage-et-feu-prompt.md), notamment le personnage assis sur un banc autour du feu, est approuvée. Après rejet des essais procéduraux, le [personnage fourni puis articulé dans Blender](../art/blender/personnage-rig-v02/README.md) devient la base de travail. Le mouvement tête/cou est prioritaire pour voir vers qui les autres joueurs regardent ; les yeux indépendants et les expressions restent à développer ultérieurement. La représentation de la nuit et les détails des assets restent à définir progressivement.

Le village doit donner une impression d'espace autour de la place et présenter autant de bancs que de participants, entre 6 et 12. La [discussion de phase 1](phases/01-prendre-place-autour-du-feu/01-CONTEXT.md) retient une place centrale intime, des pavés anciens, des maisons à colombages, une auberge et des ruelles donnant de la profondeur. La vue assise est stable, à 360°, avec le corps visible en regardant vers le bas et sans repère central pendant l'observation. L'éclairage suit le cycle jour/nuit avec transitions progressives et feu doux la nuit. Le [brief du décor](../docs/art/VILLAGE-BRIEF.md) est actualisé ; le village 3D reste à créer.

Le choix initial était de créer les assets à partir de zéro dans Blender, avec conservation des sources modifiables. Après avoir rejeté les deux premiers essais procéduraux, le créateur a fourni un personnage GLB généré à partir des références et autorisé un essai d’allègement et d’animation dans Blender. Cette base importée est une exception explicitement autorisée pour le prototype ; elle ne doit pas être présentée comme intégralement modelée de zéro. Le [parcours de production](../docs/art/ASSET-WORKFLOW.md) conserve l’historique et les limites de cette expérience.

## Core Value

Permettre à un groupe d'amis de vivre une partie complète de Loup-Garou, conviviale et riche en déduction, avec des règles fiables et des actions secrètes préservées.

## Requirements

### Validated

Les plans 01-01 à 01-03 ont vérifié le lancement d’un Player Mac, le personnage assis, le cercle exact de 6 à 12, le regard à 360° et le corps local par tests et captures réelles. F1, Tab/Entrée et Échap ont été essayés dans le Player. Voir `docs/DEMO-MAC.md`. Un paquet Windows est construit, sans lancement Windows vérifié. La recette de la phase et l’avis artistique du créateur restent à recueillir ; aucune partie multijoueur n’est encore jouable.

### Active

- [ ] Construire le jeu avec Unity pour Windows et macOS, avec Steam comme destination de publication.
- [ ] Permettre des parties privées de 6 à 12 joueurs avec invitations et codes de salon.
- [ ] Présenter le jeu à la première personne, depuis une place assise fixe autour du feu, en permettant de regarder autour de soi.
- [ ] Adapter le nombre de bancs et de places aux 6 à 12 participants.
- [ ] Rendre la direction du regard des avatars perceptible par les autres joueurs lorsque la visibilité l'autorise.
- [ ] Adapter la visibilité des personnages et des informations aux phases et aux droits de chaque rôle.
- [ ] Permettre une partie complète : attribution des rôles, phases nocturnes, actions, discussions, votes, éliminations et fin de partie.
- [ ] Utiliser l'ensemble de la référence du plugin pour définir les règles et cas particuliers ; fixer séparément l'ordre d'introduction des rôles.
- [ ] Intégrer un vocal principal ouvert aux vivants le jour et la nuit, y compris quand leur personnage dort.
- [ ] Proposer une option de salon « Couper le vocal pendant la nuit », désactivée par défaut.
- [ ] Réserver les échanges secrets aux canaux textuels autorisés selon les rôles et les phases, notamment pour préserver l'espionnage anonyme de la Petite Fille.
- [ ] Éviter que les sons, animations ou indicateurs du jeu révèlent une action secrète à un joueur non autorisé à la connaître.
- [ ] Permettre aux morts d'entendre les vivants et de discuter dans un vocal réservé aux morts, inaudible aux vivants.
- [ ] Réunir tous les joueurs dans le vocal commun à la fin de la partie.

Cette liste décrit le cap produit. Le premier jalon livre les cinq types de rôles retenus ; les exigences détaillées et leur répartition dans REQUIREMENTS.md et ROADMAP.md sont approuvées. Les autres rôles viennent ultérieurement.

### Out of Scope

- Salons publics pour la première version jouable — le lancement se concentre sur les groupes d'amis ; une ouverture ultérieure reste à décider.
- Déplacements libres des joueurs pendant la partie — l'expérience retenue se déroule depuis une place fixe autour du feu.
- Vocal privé de meute dans le fonctionnement retenu — les échanges secrets restent textuels.
- Reproduction automatique des anomalies du plugin — les écarts entre intention et comportement observé doivent être examinés explicitement.

## Context

Le créateur veut mener ce projet ambitieux jusqu'à une version publiable, en avançant avec GSD une étape à la fois. L'expérience recherchée s'inspire de parties entre créateurs de vidéos : les plaisanteries et réactions pendant la nuit font partie du plaisir, ce qui motive le vocal nocturne ouvert par défaut.

L'étude du plugin a été demandée pour éviter de redéfinir ses règles à partir d'une variante générique. La [référence fonctionnelle](../docs/REFERENCE-LOUPGAROU.md) couvre le cycle de jeu, les votes, les victoires, les rôles, les informations visibles et les chats. Elle s'appuie sur la révision `8af24d1be5ae912a33c4508a68acf2b10d46928d` : 29 rôles enregistrés, deux variantes transformées et un rôle non enregistré sont documentés.

Cette étude est statique : aucun test en jeu Minecraft n'a été effectué. Les anomalies identifiées ne sont pas des exigences approuvées. Les règles du vocal intégré constituent un ajout propre au projet Unity.

Le dépôt contient les documents de conception, les références visuelles, les essais Blender archivés et le personnage GLB fourni puis articulé avec ses sources modifiables. Le brief et le concept du village sont préparés. Le projet `Unity/` contient désormais une scène URP avec cercle réglable 6–12, le personnage assis, une caméra avec corps visible et les outils de tests/builds. Le Player Mac a été lancé et le paquet Windows produit au plan 01-01 ; réseau et vocal restent à implémenter. Le nom définitif du jeu reste ouvert.

## Constraints

- **Moteur et plateformes** : Unity **6000.3.17f1 avec URP** retenu pour la phase 1. Premiers essais sur macOS Apple silicon (Mac de travail) et Windows x64 ; le créateur confirme l’accès à un PC Windows. La configuration minimale commerciale reste à déterminer par les mesures. Voir `phases/01-prendre-place-autour-du-feu/01-ENVIRONMENT.md`.
- **Progression** : GSD interactif, par étapes compréhensibles et vérifiables. Le cadrage ne lance pas automatiquement le développement.
- **Coût de l'assistance IA** : Astra pour réflexion, orchestration et planification ; Sol pour l'exécution déléguée ; Luna pour de petites tâches adaptées. Limiter les recherches et délégations sans bénéfice concret.
- **Assets visuels** : création originale dans Blender, sans packs de personnages/décors ni textures de banque ; conserver les sources modifiables et réutiliser nos propres modules lorsque pertinent. La production visuelle doit permettre des retours et corrections élément par élément.
- **Confidentialité du jeu** : les informations secrètes doivent rester accessibles seulement aux destinataires autorisés. Les révélations volontaires et réactions des joueurs dans le vocal commun restent possibles.
- **Référence et ressources** : l'analyse existante signale que le README du plugin déclare une licence CC BY-NC 4.0. Les droits des éléments effectivement repris devront être clarifiés pour la publication visée ; l'analyse ne constitue pas une autorisation de réutilisation.
- **Budget et calendrier** : aucun montant ni délai de livraison n'est encore fixé.

## Key Decisions

Les choix sont confirmés par le créateur ; leur résultat pratique reste à évaluer pendant les essais.

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| Unity, Windows/macOS, cible Steam | Créer un jeu indépendant accessible sur les deux plateformes ; choix maintenu après comparaison avec Unreal | 6000.3.17f1/URP éprouvé : Player Apple silicon lancé, paquet Windows x64 compilé ; essai réel Windows à réaliser |
| Parties privées de 6 à 12 joueurs | Commencer avec des groupes d'amis | Confirmé ; à tester |
| Invitations et codes de salon | Faciliter le regroupement des amis | Confirmé ; mécanisme technique ouvert |
| Première personne, place assise fixe autour du feu | Vivre la partie depuis son personnage et regarder les autres | Confirmé ; à tester |
| Fonctionnement du plugin comme référence complète | Préserver la richesse des rôles et des interactions | Confirmé ; ordre de réalisation ouvert |
| Cinq rôles : Villageois, Loup-Garou, Voyante, Sorcière et Petite Fille | Éprouver une partie complète et plusieurs formes de pouvoirs et de confidentialité | Confirmé le 25 septembre 2026 ; compositions à préciser |
| DA médiévale stylisée, personnages expressifs, feu chaleureux, village mystérieux | Donner une identité visuelle cohérente à l'expérience conviviale de déduction | Direction et première planche confirmées le 25 septembre 2026 ; détails à affiner |
| Assets visuels créés dans Blender avec sources conservées, exception documentée pour le personnage GLB fourni | Maîtriser les éléments du jeu et pouvoir les modifier selon les retours du créateur | Choix confirmé le 25 septembre 2026 ; personnage importé articulé utilisé comme base, finition et préparation au jeu à venir |
| Bancs adaptés aux 6 à 12 participants et regard lisible sur les avatars visibles | Préserver la convivialité et permettre de percevoir vers qui les autres joueurs regardent | Cercle et regard local contrôlés au plan 01-03 ; synchronisation à réaliser en phase 2 |
| Vocal ouvert aux vivants, jour et nuit | Maintenir l'ambiance collective et les moments drôles | Confirmé ; à tester |
| Silence nocturne optionnel, désactivé par défaut | Permettre aux groupes de choisir une partie silencieuse la nuit | Confirmé ; à tester |
| Communications secrètes textuelles | Préserver les informations autorisées et l'anonymat nécessaire à certains pouvoirs | Confirmé ; à tester |
| Vocal des morts séparé avec écoute des vivants | Garder les éliminés dans la partie sans révéler d'informations aux vivants | Confirmé ; à tester |
| Vocal commun pour tous en fin de partie | Permettre le débrief collectif | Confirmé ; à tester |
| GSD interactif avec modèles adaptés au travail | Avancer progressivement en maîtrisant la consommation | Confirmé ; à suivre |

## Questions à traiter dans les étapes suivantes

- Réglages visuels à éprouver dans Unity à partir des décisions de phase 1 : retour artistique sur la pose assise et le cercle livrés, puis décor et transitions lumineuses. La présentation du sommeil et les permissions de vision restent différées aux phases de jeu.
- Compositions parmi les cinq rôles retenus selon le nombre de joueurs, puis ordre d'ajout des autres rôles.
- Architecture réseau, hébergement, service vocal et mécanisme d'invitations.
- Déconnexion, reconnexion, départ de l'hôte et interactions entre résurrection et permissions de communication.
- Présentation des canaux textuels, contrôles du microphone et caméra des spectateurs.
- Traitement explicite des anomalies du plugin avant les fonctionnalités concernées.
- Moyens disponibles pour les tests multijoueurs et les ressources 3D.

Ces points ouverts n'annulent pas les décisions confirmées et ne sont pas des choix techniques implicites.

## Evolution

Ce document évoluera aux transitions de phase et aux jalons. Après chaque phase, mettre à jour les exigences selon les résultats des essais, enregistrer les décisions et vérifier que la description du jeu reste fidèle au projet. À chaque jalon, revoir l'ensemble du document, la valeur centrale, le périmètre et les points encore ouverts.

---
*Dernière mise à jour : 25 septembre 2026, première tranche 01-01 à 01-03 livrée ; avis sur la démo attendu.*
