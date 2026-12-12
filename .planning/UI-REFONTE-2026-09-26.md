> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Reprise des interfaces avant les pouvoirs

**Autorisation :** le créateur autorise le 26 septembre la refonte des interfaces existantes, puis demande de reprendre normalement la tranche autonome 2–5. Ce document complète le correctif 03-07 avant sa preuve finale T3 ; il ne crée ni une nouvelle phase ni une approbation esthétique implicite.

## Références obligatoires

Chaque intervenant lit `AGENTS.md`, `docs/REFERENCE-LOUPGAROU.md` et la décision `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md` lui-même. Références fonctionnelles :

- `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §5 : visée/clic, délai strictement supérieur à200ms, cible personnelle, changement/annulation, voix/participants/pourcentage au-dessus des têtes. Conserver les gardes et la projection de03-07.
- Même document §§1–4 : vue, informations personnelles et droits de chat séparés ; aucune association rôle/joueur révélée par le style. Les boutons de canal ne donnent jamais un droit supplémentaire.
- `docs/reference-plugin/01-cycle-votes-et-victoire.md` §§1,4,5 : composition, attribution privée, Capitaine sans double voix, phases/échéances et résultat inchangés.

Le plugin ne définit pas la présentation UGUI, les salons privés, les options d'accessibilité ou les panneaux Windows/macOS : leur forme est une adaptation Unity déléguée. La refonte ne change pas les règles.

## Constat visuel

Captures inspectées : `artifacts/game/20260926T114251Z-2e281b56/ui/host-captures/salon-100.png`, `chat-lecture-seule-150.png` et `artifacts/game/20260926T131328Z-51b03a4d/vote-scene-six/host-captures/vote-scene-first-150.png`.

La hiérarchie actuelle est faible : grandes surfaces carrées uniformes, actions secondaires aussi massives que l'action principale, plusieurs niveaux de défilement, menu long, bandeau pleine largeur, texte détouré lourd sur le corps de la cible. Citer référence visuelle validée ne corrige pas ces défauts.

## Contrat de présentation

1. **Composants communs.** Une seule palette charbon chaud/ardoise/ivoire/ambre, surfaces arrondies discrètes, fond suffisamment opaque pour préserver le contraste sur ciel et nuit, ombre douce de surface seulement. Pas de faux flou coûteux ou promis sans shader. Typographie Unity existante, normale pour le corps, graisse réservée aux titres et actions importantes. Aucun contour épais autour des glyphes. Pas de nouvelle police ou dépendance externe.
2. **Rythme.** Espaces8/12/16/24/32, taille de corps16, secondaire14, section20, titre28–32. Hauteurs calculées sur le texte réel ; ne pas multiplier toutes les grandes zones vides par150%. Cibles interactives au moins44 unités, retour pressé immédiat, focus clavier net, disabled distinct sans devenir illisible.
3. **Accueil/formulaires/réglages.** Panneau cohérent avec titre et courte explication, une action principale ambre, actions secondaires calmes, sortie destructive présentée avec texte rouge et fond sobre. Retour/fermeture facilement trouvables. Garder pseudonyme/code, erreurs, annulation, clavier et redaction QA.
4. **Salon.** En-tête fixe avec effectif et lancement, jamais caché dans un long scroll. Sections présences/composition/invitation clairement identifiées ; compteurs de rôle sur une ligne avec boutons moins/plus bornés, plutôt que trois lignes par rôle. Les noms accessibles des commandes et leur portée restent explicites. Réduire le nombre de scrolls emboîtés ; à faible largeur ou150%, zones adaptatives et défilement utile, aucune action inaccessible. Les canaux de discussion ne doivent pas tomber sous un immense bloc de boutons.
5. **Menu de partie/chat/carte/résultat.** Navigation compacte toujours accessible vers scène, discussion, carte et réglages. Séparer les contenus denses en sections ou vues secondaires plutôt que les empiler. Chat : onglets des seuls canaux autorisés, historique lisible, saisie et droit courant distincts, brouillon conservé et envoi confirmé. Résultat lisible sans tripler inutilement toutes les lignes ; maintenir gagnants/survivants/rôles révélés. L'exception de succession nocturne reste utilisable sans réveiller les avatars. Pas de panneau principal de scrutin réintroduit.
6. **HUD de scène.** Remplacer la barre pleine largeur par une surface compacte en haut, phase principale et compte à rebours distinct ; état personnel secondaire seulement s'il apporte une information. Conserver annonces accessibles aux dormeurs. Ne pas recouvrir un menu ouvert et ne pas exposer de rôle privé dans une capture expurgée.
7. **Visée et vote.** Réticule géométrique fin, discret hors cible et actif lisible. Cible et retour d'action dans une petite surface au bord inférieur de l'écran, jamais au milieu du buste/visage. Nom/place d'abord, instruction ou confirmation en second. Compteur compact sur fond sombre arrondi au-dessus de chaque tête visible concernée, chiffres lisibles et marque personnelle ; conserver n/N et pourcentage. Aucune suppression de compteur pour masquer un défaut de placement. La propre voix est placée dans une zone distincte du retour de cible. Respecter rails/marges/occlusions/permissions existants.
8. **Mouvement/accessibilité.** Entrée/sortie symétriques, interpolation depuis la valeur actuellement affichée, réponse proche0,3s sans rebond ni blocage des entrées. Mouvement réduit : équivalent statique ou fondu bref. Contraste renforcé : surfaces quasi opaques et focus explicite. La révocation des secrets est immédiate, avant toute animation. Layout100/125/150%,1280×720 et fenêtre étroite sans chevauchement de contrôles.

## Exécution séquentielle

**A — Stabiliser la preuve12.** Finir le diagnostic du scénario `scene-wolf` en conservant distribution et droits de production ; uniquement GameEvidence/probe. Une preuve QA ne doit pas sélectionner arbitrairement un rôle pour contourner un échec inexpliqué.

**B — Refaire la présentation.** Propriétaire unique de `LobbyMenu.cs`, `GamePresenter.cs`, `SceneVoteInteraction.cs` et d'un éventuel helper UGUI commun avec son `.meta`. Conserver les modifications non commitées de03-07, les API publiques consommées par les tests/probes et les règles. Extraire la présentation si nécessaire ; pas de refonte du transport ou de l'autorité. Ajuster les tests existants seulement si la hiérarchie UI change légitimement, conserver leurs assertions métier. Pas de tests qui affirment simplement une couleur/rayon.

**C — Vérifier et corriger le rendu.** Tests ciblés menu/composition/chat/ciblage. Deux vrais Players du même build avec six puis douze participants TLS ; entrées injectées dans des frames normales, pas d'appel manuel à Update pour revendiquer ce parcours. Capturer les menus accueil/création/join/salon/composition/carte/chat/résultat et la scène vote/sommeil à100 et150% ; expurger codes/rôles privés. Inspecter les images, corriger débordements, masquages et hiérarchie. Vérifier focus clavier, erreur/retry, retour, réglages, menu bloquant clic et variantes contraste/mouvement réduit. Le protocole QA peut simuler le focus des deux fenêtres : le dire explicitement.

Précisions issues du contrôle indépendant : éprouver aussi960×540 à150%, y compris accès clavier/scroll jusqu'aux commandes de retour, de composition, de chat et de lancement ; relever les rectangles visibles et inspecter une capture de salon et de menu. Comparer en mémoire les éléments rendus chez deux destinataires aux droits différents (loup/dormeur puis vivant/mort), avant expurgation : aucun compteur, nom de cible, marque de rôle ou activité privée dans la vue interdite. L'expurgation n'est pas une preuve de confidentialité. Le masque des cartes doit suivre le vrai panneau, pas une ancienne moitié gauche de l'écran.

**D — Clôturer03-07 puis reprendre04-02…07 et05.** Campagne complète finale prévue03-07, revue indépendante, notices et preuves liées au binaire final. Reporter ces composants dans les pouvoirs sans repartir sur une autre présentation. Les captures locales ne remplacent ni l'avis du créateur, ni un essai souris physique, Windows, Internet ou microphones humains.

## Éléments de preuve attendus

Pour chaque surface revue : capture réelle, échelle, état testé, défauts corrigés/restants. Rapport `03-UI-REFONTE-REVIEW.md` avec fidélité observable aux maquettes et conformité aux sections du plugin. La présence d'un helper de style ou de tests verts n'est pas une preuve visuelle suffisante. Aucun achat, aucune modification des assets artistiques ou du décor dans cette correction.
