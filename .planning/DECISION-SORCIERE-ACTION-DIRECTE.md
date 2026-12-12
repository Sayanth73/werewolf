> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Sorcière — potion puis clic direct

**Décision explicite du créateur, 26 septembre 2026.** Elle remplace le choix antérieur de l’agent d’ajouter une confirmation de consommation. Elle s’impose aux plans, au code, aux tests et à toutes les délégations.

## Parcours demandé

1. À son tour, une fenêtre privée propose **Potion de vie** et **Potion de mort**, avec leur disponibilité. La victime des loups et les ressources restent personnelles. **Passer ce tour** reste une action secondaire, sans dialogue supplémentaire.
2. Choisir une potion ferme la fenêtre et active sa visée dans la scène. Ce choix seul ne consomme rien et n’envoie pas de pouvoir.
3. Le premier clic sur un personnage admissible envoie immédiatement le pouvoir correspondant. **Aucune confirmation, aucun second clic, aucun appui prolongé.** L’équivalent clavier utilise le même propriétaire d’entrée.
4. La potion de vie ne peut viser que la vraie victime des loups encore vivante en attente de l’aube ; soi est admissible si la Sorcière est cette victime. La potion de mort vise tout vivant, soi compris, sous les gardes autoritaires déjà définies.
5. Échap avant le clic retourne au choix des potions sans coût ni remise à zéro du délai. Le geste ayant choisi Vie/Mort ne doit pas devenir aussi un clic de cible : attendre uniquement son relâchement, sans délai artificiel. Menu/chat/carte ouvert bloque les actions dans la scène.
6. Le clic déclenche directement l’envoi ; la ressource et l’effet affichés changent depuis l’accusé/projection de l’hôte. Cette validation réseau n’est pas une confirmation demandée au joueur. Refus ou expiration ne consomme rien et n’allonge pas le tour. Pendant l’envoi, une seule intention est possible.

## Référence et adaptation

Lire `docs/REFERENCE-LOUPGAROU.md`, `docs/reference-plugin/02-roles-village-et-liens.md` § Sorcière et `04-visibilite-chats-et-interactions.md` § 5. Le plugin donne 30 s, vie/mort/passer, une potion de chaque type par partie et au plus une par tour. Le poison passe par la sélection du joueur ; la vie utilise la victime prévue. Le parcours Unity **Vie/Mort puis visée/clic**, pour les deux potions, est la demande du créateur. Ne pas le présenter comme la reproduction exacte du menu Minecraft. Les corrections d’anomalies déclarées dans 04-CONTEXT restent applicables.

Lire et appliquer la référence visuelle validée : réponse immédiate, lisibilité du pouvoir actif, cible et délai, navigation cohérente, transitions interruptibles, texte 100/150 %. Le skill ne justifie pas de réintroduire la confirmation que le créateur a explicitement retirée.

## Vérification attendue

Vraie fenêtre → choix Vie/Mort → vraie visée/InputSystem → une commande TLS dès le premier clic admissible ; aucune fenêtre de confirmation. Aucun pouvoir envoyé par le seul choix de potion ni par son geste résiduel. Couvrir les deux potions, soi, absence de victime, cible devenue interdite, retour avant clic, échéance et répétition ; garder les tests de ressources, d’aube, de succession et de confidentialité. Captures réelles du choix et du ciblage à 100/150 %, sans données privées écrites. L’implémentation04-03 est livrée et vérifiée localement : voir04-03-SUMMARY et04-WITCH-REVIEW. Aucun avis esthétique ni essai humain n’est présumé.
