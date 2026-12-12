> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Vote directement sur les personnages — décision du créateur

Décision du 26 septembre 2026, après demande explicite de pause : le vote ne doit pas être une fiche de sélection. Le joueur vise une personne dans la scène avec un repère au centre de la vue, clique sur elle, et voit les voix reçues au-dessus de sa tête.

## Référence déjà étudiée

`docs/reference-plugin/04-visibilite-chats-et-interactions.md`, §5 (lignes 97–114), décrit le choix dans la direction du regard, le clic gauche, le compteur au-dessus de la cible et le marqueur personnel. `docs/reference-plugin/01-cycle-votes-et-victoire.md`, §4, conserve changement/annulation, pluralité et destinataires autorisés. La fiche de vote des contrats UI précédents était un choix d’adaptation de l’agent, désormais rejeté ; les tests de cette fiche ne valident pas cette nouvelle interaction.

## Comportement à réaliser

- Viser un personnage admissible depuis la caméra assise et cliquer pour voter ; pas de panneau de noms comme parcours principal du vote.
- Afficher le compteur au-dessus de la tête de la cible et un marqueur distinct de son propre choix confirmé. La référence décrit voix/participants/pourcentage arrondi ; garder cette lisibilité sans charger la scène.
- Un joueur possède un bulletin : autre cible = déplacement, même cible = annulation. Des clics répétés ne cumulent jamais plusieurs voix personnelles. Les nombres changent après confirmation autoritaire.
- Jour : compteurs et changements visibles aux observateurs autorisés, morts compris. Loups : mêmes retours uniquement pour leur groupe pendant le scrutin autorisé ; aucune fuite vers dormeurs ou Petite Fille.
- Repère central lié au ciblage de vote ; la demande n’impose pas un réticule permanent pendant toute l’observation. Pause, carte et saisie de chat bloquent le clic de vote derrière leur interface. Conserver caméra fixe en position et rotation libre.
- Appliquer référence visuelle validée aux retours, libellés, marqueurs et accessibilité de cette interaction Unity. Les règles de vote et la validation réseau déjà livrées restent la base.

## État et reprise

Interaction demandée non implémentée à cette pause. VOTE-01 est rouvert pour ce changement de présentation/interaction. Les preuves historiques des règles restent conservées.

Les agents de 04-01 et de sa revue sont interrompus, sans annulation des modifications locales. La reprise est maintenant explicitement autorisée jusqu’à livraison de la tranche 2–5. Traiter ce correctif avant de poursuivre les pouvoirs ; harmoniser les contrats/plans concernés et vérifier le clic réel dans la scène, les changements/annulations, les compteurs sur plusieurs clients et les exclusions de données privées.
