> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Intégration du HUD discret — autorisation du créateur

Le 28 septembre, après les maquettes, le créateur autorise explicitement leur intégration et la suite en autonomie. Le point d'arrêt « discussion seulement » est levé pour cette refonte.

## Périmètre

- Scène dominante ; phase et minuteur compacts ; rôle personnel en haut à droite et annonce initiale brève.
- Fil de conversation et événements en bas à gauche, saisie unique avec commandes explicites, dont `/loup`.
- Votes/changements/annulations dans ce fil et compteurs au-dessus des avatars ; résumé personnel en première personne.
- Vie/Mort/Passer compacts ; sélection puis clic distinct sur cible admissible, sans confirmation. Révélation Voyante privée dans le fil.
- Maire identifiable publiquement ; reconnaissance des alliés loups et apparence nocturne exclusivement selon les droits projetés.
- `/couple` reconnu mais indisponible tant que le couple n'existe pas : jamais envoyé au canal public. Le rôle Cupidon et les règles du couple ne sont pas ajoutés silencieusement au jalon de cinq rôles. Le tableau de composition reste optionnel et différé.

## Référence et vérifications

`docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–5 : droits par destinataire, noms/skins, canaux et retours de vote. Conserver les murmures anonymes de la Petite Fille. Vérifier les commandes interdites et les révocations de phase.

`docs/reference-plugin/01-cycle-votes-et-victoire.md`, vote et Capitaine : conserver le ciblage, le changement, l'annulation et le départage sans vote double.

`docs/reference-plugin/02-roles-village-et-liens.md`, Voyante/Sorcière, et `DECISION-SORCIERE-ACTION-DIRECTE.md` : aucune modification des pouvoirs ou ressources. Tester le clic distinct et les informations privées.

référence visuelle validée lu et appliqué aux interfaces/typographie uniquement, notamment §15 : styles système centralisés, tailles et espaces proportionnels, contraste, retour immédiat. Vérifier dans le Player à 100 % et 150 %, puis filmer un parcours. Les captures générées ne valent pas preuve de jeu ni approbation des nouveaux assets.

## Répartition

Root : intégration, navigation, apparences, builds et revue visuelle. Sol : chat borné ; compteurs/noms bornés ; rôle/potions/phase bornés. Index Git réservé à root. Décor et feu v22 conservés.
