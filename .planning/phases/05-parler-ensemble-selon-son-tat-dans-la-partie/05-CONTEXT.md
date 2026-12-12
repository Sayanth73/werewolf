> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Phase 5 — Vocal intégré selon l’état du joueur

**Gathered:** 2026-09-26
**Status:** Functional decisions ready; technical planning after phase 4 delivery
**Mode:** Choix d’agent sous délégation autonome explicite2–5. Choix de permissions vocaux déjà approuvés par le créateur ; implémentation et défauts techniques ci-dessous choisis par l’agent.

<domain>
## Phase Boundary
VOICE-01…06 : capture microphone, écoute réseau, mute visible, droits des vivants/morts/fin et option nuit. Réutiliser le transport chiffré et l’autorité de permissions existants, sans service payant, compte cloud ou nouvel asset. Cette phase ne prétend pas réaliser la recette humaine Windows/Mac6/12 de phase6.
</domain>
<decisions>
## Implementation Decisions

### D-01 — Matrice vocale (partie acquise ; salon choisi par l’agent)
| État | Émission | Réception |
|---|---|---|
| Salon / fin | Tous vers tous | Tous les autres |
| Vivant, jour | Principal vers vivants et morts | Vivants seulement |
| Vivant, nuit normale | Principal vers vivants et morts, même endormi | Vivants seulement |
| Vivant, nuit avec silence activé | Aucune émission autorisée | Principal fermé |
| Mort | Vers morts seulement, jour et nuit | Morts et vivants si principal ouvert |

Le commun en salle d’attente est un choix agent sous délégation autonome ; les droits en partie et en fin proviennent des décisions approuvées. Cette distinction a été contrôlée lors de la revue de fidélité des contextes3–5.

- « Couper le vocal pendant la nuit » est une option de salon de l’hôte, désactivée par défaut et figée au lancement. Elle ne ferme pas le canal des morts. Le changement nuit/jour se base sur état autoritaire, pas luminosité ni état local du microphone. Une succession qui interrompt la nuit conserve ce contexte : ne pas rouvrir le principal au seul motif que la phase porte le nom CaptainSuccession (voir 04-PERMISSION-MATRIX).
- Aucun vocal secret de loups. Tous les vivants partagent le même droit la nuit normale ; un rôle réveillé ne bénéficie d’aucune exception à l’option silence. Fin de partie revient au commun sans réactiver un micro que le joueur a coupé.
- Hôte soumis aux mêmes règles pour ses propres entrées/sorties, y compris s’il est éliminé. L’opérateur hôte reste digne de confiance comme décrit en phase2.

### D-02 — Microphone et vie privée locale
- Micro coupé au démarrage de chaque session jusqu’à action explicite « Activer le micro ». Le canal principal est ouvert par défaut selon la matrice, ce qui ne signifie pas capture inattendue dès lancement de l’application. Écoute disponible même micro coupé/absent/refusé.
- Permission système demandée au geste d’activation ; présence/attente/refus/absence/panne distingués d’un micro actif. Fournir description d’usage macOS et procédure Windows. Aucun contournement des autorisations système. Pendant le travail autonome, ne pas enregistrer les conversations ambiantes ; preuves audio synthétiques et test humain micro signalé à faire.
- Contrôle permanent « Activer/Couper le micro », état textuel et visuel, choix périphérique dans réglages, volume d’écoute. Pas d’appui pour parler obligatoire pour ce premier jalon. Aucun enregistrement audio persistant, transcription, analytics ou envoi vers fournisseur externe.
- Couper arrête capture et envois et purge leurs files ; réactivation doit réellement relancer la capture autorisée, sans rejouer l’ancien son. Déconnexion/retour accueil/fermeture application arrêtent et libèrent micro, clips, files et sockets. Changement de périphérique/absence lors d’activation produit erreur actionable, ne pas afficher « actif » sur simple intention.
- Pour prévenir écho sans AEC, recommander un casque dans la notice et offrir réglage de volume. Ne pas promettre annulation d’écho ou réduction de bruit non implémentées.

### D-03 — Transport et audio — choix agent à éprouver
- Réutiliser le canal TCP/TLS privé sans nouveau service. Trames explicites, tailles/rythmes bornés, identité dérivée de la connexion. L’expéditeur ne choisit ni canal ni destinataires de sa voix. Autorité route uniquement vers destinataires admissibles.
- Capture Unity Microphone/AudioClip en boucle et lecture incrémentale ; mono16kHz, conversion si matériel emploie autre taux. Codec IMA ADPCM original en C#,4bits/échantillon, trames courtes autour de20ms avec état codec complet par trame pour reprise après abandon. Vérifier algorithme et compatibilité par vecteurs indépendants ; aucune copie non licenciée ni binaire payant.
- Lecture par source distante, tampon de gigue borné, abandon de trames anciennes/saturées plutôt qu’accumulation de retard. Ne pas retransmettre au microphone local son propre flux. Mixage borné et gain évitant saturation ; aucun son de test permanent.
- Priorité aux commandes de jeu sur l’audio, files vocales séparées et bornées au sein du même transport, limite par émetteur. Une voix lente/malformée ne peut bloquer la phase de jeu ni faire croître la mémoire. TCP peut provoquer des pauses sous perte : mesurer et documenter, aucune promesse de qualité commerciale.
- Chaque changement PUBLIC de permissions (phase, mort, fin, départ) change une génération vocale ; refuser anciennes trames à l’hôte et vider/déclasser buffers à réception. Aucune génération corrélée à une cible/potion secrète. Purger aussi frames déjà en file de sortie devenues inadmissibles. Tester le cas mort→vivants et la transition silence même sous files retardées.
- Un indicateur de parole n’existe que pour les flux que le destinataire peut entendre ; aucune activité du canal des morts n’est envoyée aux vivants. Les paroles volontaires du commun restent permises et ne sont pas des fuites d’action du moteur.

### D-04 — Interface obligatoire référence visuelle validée
- Hériter tokens, focus, accessibilité et transitions des phases2–4. Statut micro toujours trouvable en vue et menu : coupé, actif, accès refusé, absent, indisponible pendant nuit. Distinguer préférence locale de capacité d’émettre en phase courante : « Micro activé — vocal coupé pendant la nuit ».
- Option hôte avec explication avant lancement, état du canal en partie. À la mort, informer calmement « Vous parlez aux morts. Vous entendez aussi les vivants. » ou mention principal fermé la nuit ; ne pas attribuer un canal secret de rôle.
- Erreur ne coupe pas l’accès au texte/jeu. Permission refusée offre « Ouvrir les réglages audio » ou explication système adaptée, pas répétition incessante du popup. Tous les contrôles au clavier avec focus visible ; état jamais porté seulement par couleur.

### D-05 — Vérification et livraison
- Tests déterministes de matrice complète, dont hôte mort, absence de micro, mute/réactivation et fin préservant choix local. Audio interdit absent des payloads/queues, pas seulement volume mis à0 côté client. Tester anciennes générations et rafale malformée.
- Tests codec indépendants, son synthétique→encode→vrais sockets TLS→routeur→décode→buffer de lecture, amplitudes/durée/latence/abandons et absence des destinataires interdits. Deux Players Mac avec pipeline Unity AudioSource réel ; preuves synthétiques explicitement nommées, sans prétendre que des humains se sont entendus.
- Charge12 participants via clients QA, mesures de débit réel et files/mémoire bornées ; commandes de vote et transitions continuent sous audio. Test perte/retard utile si reproductible. Distinguer charge synthétique et réseau Internet.
- Build Mac et Windows ; vérifier permission/configuration dans paquet. Recette avec deux micros, casque, matériel Windows et différents réseaux reste à réaliser par créateur/amis. Terminer toute implémentation testable malgré absence physique de ces personnes.
- Livrer lien local vers nouveau Player Mac, paquet Windows, notice créer/rejoindre/ports/TLS/déconnexions/rôles/vocal et preuves/captures réelles. Mettre à jour GSD selon états effectivement vérifiés ; ne pas clôturer le jalon ni démarrer phase6 ou graphismes01-04…06.
</decisions>
<canonical_refs>
AGENTS.md ; .planning/AUTONOMY.md ; .planning/PROJECT.md ; .planning/REQUIREMENTS.md ; docs/REFERENCE-LOUPGAROU.md ; .planning/research/NETWORK-VOICE-OPTIONS.md ; .planning/research/FIVE-ROLE-RULES.md ; la référence visuelle validée. Le vocal est un ajout approuvé au projet Unity, pas une fonctionnalité du plugin source.

Reprise du26septembre : appliquer les règles prioritaires communes d’AGENTS à chaque étape, avec passage précis du plugin, comportement conservé et vérification dans chaque plan/tâche/revue. La présentation héritée est celle réellement livrée par la refonte03-07 et la phase04, selon `.planning/UI-REFONTE-2026-09-26.md` ; consulter leurs SUMMARY finaux avant de mapper les APIs. Chaque intervenant UI consulte la référence visuelle validée lui-même et inspecte le rendu réel, y compris texte150% et petite fenêtre, sans supposer l’avis du créateur.
</canonical_refs>
<code_context>
Préparation fonctionnelle indépendante pendant phase2. Les APIs, limites de débit et fichiers précis seront mappés après phases2–4. Recherche ciblée des APIs audio et preuve runtime avant de figer le plan ; pas de nouvelle dépendance implicite.
</code_context>
<deferred>
AEC/Opus/relais et NAT automatique à réévaluer si mesures l’exigent ; aucune activation payante ; recette humaine6 et retours artistiques séparés.
</deferred>
