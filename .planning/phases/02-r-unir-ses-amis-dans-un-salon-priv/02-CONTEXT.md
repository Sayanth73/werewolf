> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Phase 2 : Réunir ses amis dans un salon privé — contexte

**Gathered:** 2026-09-26
**Status:** Ready for planning
**Mode:** Autonomie explicitement déléguée par le créateur ; décisions techniques ci-dessous choisies par l’agent, pas réponses personnelles inventées.

<domain>
## Phase Boundary
Créer/rejoindre un vrai salon privé depuis plusieurs Players, partager une invitation, limiter à12 participants et synchroniser présences, places et regard. Exigences LOBBY-01/02/03/04 et SCENE-04. Les règles, les pouvoirs et le vocal viennent dans les phases3/4/5 de la même tranche. Garder Campfire et le personnage actuel ; aucun travail village/lumière.
</domain>

<decisions>
## Implementation Decisions

### Accès et hébergement — choix agent
- Hôte joueur direct TCP/TLS, invitations contenant endpoint + identifiant salon + secret aléatoire d’admission + empreinte SHA256 du certificat hôte. Code et invitation sont collables dans le même champ ; versionnage/checksum et longueur bornée. Pas de code court mondial prétendu sans annuaire. Invitation texte partageable, aucun envoi à un tiers par l’agent.
- Hôte digne de confiance pour ce prototype entre amis : état autoritaire dans son processus, chaque client reçoit une projection publique/privée distincte. La sécurité face à l’opérateur de l’hôte relève d’un serveur indépendant futur.
- Aucun cloud lié, aucun abonnement. Adresse LAN par défaut ; adresse publiée configurable par l’hôte pour réseau joignable. L’interface et notice expliquent simplement qu’à distance le port de l’hôte doit être accessible ; CGNAT/NAT sans entrée n’est pas résolu par le code.
- Certificat éphémère par session, validation stricte de l’empreinte, aucun fallback en clair ni callback qui accepte tous les certificats. Vérifier génération et handshake dans Unity Mono et Player avant de stabiliser ; dépendance crypto reconnue si nécessaire, documentée et épinglée.
- Protocole encadré : types explicites, tailles, deadlines/annulation, files bornées et identités attribuées par connexion. Aucun type polymorphe/désérialisation de code. Tout événement Unity remonté sur le thread principal ; arrêt propre des sockets et tâches. Entrées invalides refusées sans changer l’état.

### Salon et départs — choix agent
- Pseudo de 1 à24 caractères visibles ; normaliser et refuser contrôles, ne pas interpréter rich text. IDs uniques attribués par hôte, pseudonymes non uniques rendus distinguables.
- Hôte inclus dans plafond12. Avant6 connectés, salle d’attente lisible et lancement indisponible ; entre6–12 disposition exacte des participants, locale identique chez tous. Les sièges d’une partie sont figés au lancement ; lobbies peuvent se recomposer proprement.
- Départ d’un invité en salon : retrait et mise à jour des présences. Départ/perte de l’hôte : retour explicite au menu, pas de migration/reconnexion promise. Phase3 traitera perte d’invité en partie comme élimination unique et nettoiera ses votes/actions.
- Attentes réseau visibles, annulation disponible, erreurs spécifiques (code, injoignable, version, certificat, plein) et retour permettant de corriger/retry sans redémarrer.

### Regard et scène — choix agent
- Un avatar par participant. Caméra/corps attachés au vrai siège local, pas toujours siège0. Rotation des autres avatars pilotée par les données reçues, tête/cou bornés et interpolés. Cadence raisonnable (~10Hz) et valeurs finies/bornées vérifiées par hôte. Les données de regard seront filtrées par visibilité en phase4.
- Conserver la caméra indépendante de l’Animator, le personnage et ses sources ; adapter SeatRing/ExternalGaze avec compatibilité de l’ancienne démo. Réduire travail à correctifs nécessaires.

### Interfaces — obligatoire
- Lire référence visuelle validée pour conception, code et revue. Accueil créer/rejoindre, formulaire pseudo/code, salon/presences/invitation, retour/quitter. Hiérarchie calme, typographie lisible, thème charbon/ivoire/ambre adapté au jeu, feedback immédiat et transitions interruptibles.
- Navigation clavier, focus visible, erreurs près du champ, statut connexion lisible, aucun affichage technique inutile. Réglages d’accessibilité mouvement réduit/contraste et entrée souris/pavé tactile. UI-SPEC précise les composants Unity.

### Vérification
- Tests réels de sockets/TLS et plusieurs clients, pas une liste de joueurs simulée dans l’UI. 6/12 connexions et refus13e, invalides et erreurs, déconnexions, sièges, angles externes établis et isolation des données.
- Suite Unity EditMode/PlayMode, puis au moins2 processus Player Mac avec screenshots/logs ne contenant pas les secrets. Construire Windows ; distinguer build de lancement réel indisponible.
- Internet/NAT et deux personnes sur deux machines restent des essais humains extérieurs. Les scripts QA sont réservés aux tests et ne deviennent pas des joueurs IA du produit.
</decisions>

<canonical_refs>
## Canonical References
- AGENTS.md ; .planning/AUTONOMY.md ; .planning/PROJECT.md ; .planning/REQUIREMENTS.md ; .planning/ROADMAP.md
- .planning/research/NETWORK-VOICE-OPTIONS.md — recherche ciblée et limites.
- .planning/phases/01-prendre-place-autour-du-feu/01-03-SUMMARY.md — état livré.
- .planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md
</canonical_refs>

<code_context>
## Existing Code Insights
- Assembly Werewolf.Runtime avec InputSystem et UGUI ; tests EditMode/PlayMode ; namespaces Phase01 existants.
- SeatRing.Configure(6…12) construit des places mais force actuellement LocalSeat=0 ; ExternalGaze lit seulement SeatedView. Adapter ces deux points pour IDs réseau.
- PreviewControls possède F1 et Échap : éviter deux gestionnaires actifs concurrents quand menu multijoueur ouvert. Conserver le mode démo derrière choix explicite/QA si utile.
- Campfire.unity et prefabs existants ; scripts de builds et tests Python verrouillent un seul Unity à la fois. Tous les nouveaux assets/scripts ont un .meta.
</code_context>
<specifics>
Les graphismes sont différés pour prouver une vraie expérience entre amis. Pas de fournisseur payant ni nouveau personnage.
</specifics>
<deferred>
Règles3, pouvoirs4, voix5 ; nouveaux rôles/Steam/serveur public/reconnexion/migration après jalon ; village et nuit artistique après5.
</deferred>
