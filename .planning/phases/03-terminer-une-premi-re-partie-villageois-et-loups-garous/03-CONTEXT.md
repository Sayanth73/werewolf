
> **Recadrage prioritaire du créateur — 26 septembre 2026 :** les descriptions de fiche/liste/panneau de vote ci-dessous sont remplacées par le ciblage direct des personnages et les compteurs au-dessus de leur tête. Voir `../../DECISION-VOTE-DANS-LA-SCENE.md`. Modification non encore implémentée ; les validations précédentes restent historiques.

# Phase 3 — Première partie Villageois et Loups-Garous

**Gathered:** 2026-09-26
**Status:** Ready for UI design; technical planning after phase 2 delivery
**Mode:** Choix d’agent sous délégation autonome explicite 2–5 ; aucune réponse ni validation personnelle du créateur inventée.

<domain>
## Phase Boundary
Livrer une partie réseau complète sur le salon de phase 2 : lancement, attribution, nuit des loups, aube, élection, vote, succession, mort, texte et résultat. Exigences LOBBY-06, GAME-01…04, VOTE-01…04, END-01…02, ROLE-01…02, TEXT-01, SECRET-01/03. Les trois pouvoirs supplémentaires et composition avancée restent phase 4 ; voix phase 5. Aucune reprise artistique.
</domain>

<decisions>
## Implementation Decisions

### D-01 — Composition et début
- 6–12 participants connectés réels, hôte inclus. Presets agent : 2 Loups pour 6–8 joueurs, 3 Loups pour 9–12 ; tous les autres Villageois. Afficher effectifs avant lancement. Ce réglage est une base à éprouver, pas un équilibre attesté. Pas de choix Voyante/Sorcière/Petite Fille encore disponible.
- L’hôte seul lance ; validation côté autorité de la composition, effectif et état de salon. Double lancement idempotent. Figer participants et places pour toute la partie, distribuer rôles et places par mélange aléatoire indépendant, sans remise. Source aléatoire cryptographique de production ; source déterministe injectée uniquement dans les tests. Les nouveaux entrants sont refusés tant que la partie est active.
- Chaque client reçoit uniquement sa carte et les connaissances autorisées. Les loups connaissent leurs partenaires ; le reste de l’apparence demeure commun. Ne jamais sérialiser l’état complet d’autorité puis cacher les champs dans l’UI.

### D-02 — Chronologie et horloge
- Une horloge monotone et une machine d’états autoritaires chez l’hôte. Les clients affichent un temps restant synchronisé ; leur horloge ne décide pas de l’expiration. Les tests injectent le temps sans attendre des minutes ; une preuve réseau emploie la même machine.
- Attribution → annonce première nuit10s → transition vers tour3s → Loups30s → transition finale3s → aube (résolution atomique) → préjour2s → élection si aucun Capitaine et plus de2 vivants → vote village → annonce nuits suivantes5s. Pas de débat chronométré ajouté. Précision source du 26 septembre : la reprise différée de 60 ticks précède aussi la fin de nuit, pas seulement le prochain rôle ; cet intervalle final avait été omis dans le cadrage de 03-02 et sera corrigé dans 03-03 (voir 03-TIMING-ADDENDUM.md).
- Durées source : élection180s / tous voté20s ; vote village180s / tous voté20s ; loups30s / tous voté10s ; départage et succession30s. Le raccourcissement est irréversible après une annulation. Aucun délai ne s’allonge lors du raccourcissement.
- À chaque commande, vérifier session/partie/tour, identité issue de connexion, droits et échéance avant mutation. Refuser les commandes tardives même si le prochain Tick n’a pas encore fait la transition. Une commande répétée conserve son identifiant et ne se transforme pas en second clic d’annulation. Les nouveaux clics intentionnels ont un nouvel identifiant. Historique de déduplication borné.
- Aucune action avant une échéance ne doit bloquer la progression : tous les votes peuvent expirer sans choix. Sans morts, le cycle continue ; ne pas inventer victoire à l’abstention ni limite arbitraire de nuits.

### D-03 — Scrutins fidèles
- Tout vivant admissible peut choisir, changer ou recliquer pour annuler. Scrutins publics observés par tous, morts compris ; scrutin loup seulement par loups vivants participants. Liste cible clavier/souris explicite ; un réticule permanent n’est pas nécessaire.
- Élection : pluralité ; premier unique élu ; égalité tirée parmi premiers ; aucun vote tiré parmi vivants. Le vote d’élimination suit. En l’absence de Capitaine avec au plus2 vivants, ne pas lancer d’élection, conformément à la source.
- Vote village : premier unique éliminé ; zéro vote ou égalité sans Capitaine n’élimine personne. Égalité avec Capitaine et au moins une voix : le Capitaine choisit uniquement parmi ex æquo en30s ; expiration tirage parmi eux. Sa voix ordinaire vaut1.
- Loups : soi et alliés restent des cibles permises comme dans le plugin. Premier unique retenu même loup ; égalité tirée parmi ex æquo non loups, aucun si tous sont loups ; zéro vote aucune attaque. La victime est programmée pour l’aube. Les loups reçoivent leur résultat privé.
- Retirer bulletin sortant ET bulletins visant un joueur qui meurt/se déconnecte, actualiser participants et compteurs. Correction explicite du résidu source. Toute décision tirée est reproduite dans le seul état autoritaire, jamais chaque client séparément.

### D-04 — Morts, succession et résultat
- Mort nocturne à l’aube seulement, une fois par cible ; nom/rôle révélés publiquement lors de la mort effective. Liste des morts en attente jamais publique. Mort diurne et déconnexion effective immédiatement. Recalculer permissions avant tout envoi suivant.
- Après résolution atomique, vérifier victoire AVANT d’ouvrir une succession ou un autre tour. Seulement Village vivant → Village ; seulement Loups → Loups ; aucun camp → égalité ; les deux → continuer même à parité. Gagnants et survivants distincts ; morts du camp gagnant inclus. Conserver historique des participants déconnectés et distinguer leur état de connexion.
- Capitaine mort avec partie encore active : succession30s, choix d’un vivant par ancien Capitaine s’il reste connecté ; expiration/alors absent tirage à échéance parmi vivants. Si ses cibles meurent, recalculer ; aucun vivant entraîne fin, jamais tirage vide. Le cas un seul vivant a déjà une victoire et n’ouvre pas de succession. Une seule continuation mémorisée (jour ou nuit) reprend après succession.
- Convention supplémentaire d’agent (26 septembre, cas non détaillé par le cadrage) : si la succession interrompt un scrutin ouvert, conserver ses bulletins encore valides et son échéance monotone initiale ; à la reprise, résoudre une seule fois s’il est déjà expiré. Si le Capitaine disparaît pendant son départage, révoquer immédiatement son action et résoudre par tirage parmi les ex æquo encore vivants (aucune élimination si cet ensemble est vide), puis vérifier la victoire avant une éventuelle succession. Ne pas recommencer le vote ni effacer silencieusement son résultat. Cette convention est une décision d’implémentation, pas une règle attribuée au plugin ou une validation du créateur.
- Précision d’agent sur cette interruption : la succession conserve le contexte public jour/nuit du tour interrompu indépendamment de son enum de phase. Pendant une succession nocturne, tous dorment, le tour et ses accès privés sont suspendus ; le Capitaine mort connecté choisit dans une liste sans se réveiller. Commun reste en lecture seule et Morts disponible. Pendant une succession diurne, vision et texte diurnes demeurent. La future option de silence vocal suit ce même contexte.
- Si l'échéance du tour interrompu a expiré pendant la succession, le résoudre une seule fois à la reprise sans admettre de nouvelle action. Les phases suivantes, qui n'ont pas encore commencé, démarrent depuis cet instant de reprise/résolution et gardent leurs durées normales : ne pas les antidater à l'ancienne échéance, ce qui absorberait par exemple un prochain pouvoir de 15 s dans l'attente du Capitaine. Si le tour repris n'est pas expiré, son échéance reste inchangée. Cette convention d'agent distingue l'interruption intentionnelle du rattrapage ordinaire d'un Tick retardé.
- Invité déconnecté : mort DISCONNECTED unique, sièges figés et banc vacant, suppression de tous ses votes, révocation texte/regard/actions. Pas de reprise ni réintégration pendant cette partie. Perte de l’hôte : partie interrompue explicite, aucun gagnant inventé, retour accueil possible.
- Résultat terminal ne redémarre pas seul. Afficher issue, gagnants et rôles désormais révélables, avec état vivant/éliminé/déconnecté. Un retour collectif au salon peut être commandé par l’hôte après résultat ; réinitialiser état/accès et recomposer les seuls connectés. Un invité peut quitter. Aucune progression cachée derrière l’écran de fin.
- Si la connexion hôte est perdue après réception d'un résultat autoritaire, conserver ce résultat consultable et permettre de revenir à l'accueil ; la connexion fermée interdit toute nouvelle action réseau. Le message « partie interrompue, aucun résultat attribué » ne concerne que les parties qui n'avaient pas encore reçu leur résultat. Cette précision évite de remplacer un résultat acquis par une interruption fictive.

### D-05 — Texte et confidentialité
- Commun : lecture pour tous les participants, écriture des vivants le jour (et salon/fin ouverts à tous). Morts : lecture/écriture des morts, y compris nuit. Loups : lecture/écriture uniquement aux loups vivants pendant leur tour. Pas de messagerie privée libre ni voix de meute.
- Précision d'agent sur le résultat : les droits Morts concernent la partie en cours. À la fin, tous les connectés se retrouvent dans Commun ; Morts et Loups sont fermés avec la purge habituelle de leurs vues. Le retour au salon efface les historiques. Cette décision résout l'ambiguïté de « y compris nuit » sans créer un canal privé après le verdict et reste cohérente avec la matrice de phase4.
- Messages240 éléments textuels max, contrôles interdits, rich text désactivé, rythme borné (par exemple5 messages/5s) et historique100 max par vue. Auteur tiré de la connexion. Aucun secret dans logs, notifications système ordinaires, snapshots ou messages d’erreur destinés à un non autorisé.
- Construire projection par destinataire et permissions séparées : lire/écrire canal, observer/voter scrutin, carte personnelle/connaissance loup, voir avatar/recevoir son regard. Tester les octets/DTO effectivement sérialisés, pas uniquement le masquage graphique.
- Les noms des tours appelés et la composition globale sont publics comme source, pas les identités actives ni cibles secrètes. Maintenir une vue publique de phase pour les dormeurs sans compteurs de vote nocturne ni indicateur de saisie.
- Précision d’architecture de l’agent issue de la revue du 26 septembre : la révision globale du moteur reste interne. Chaque destinataire dispose d’une séquence de vue qui avance seulement lorsque ses informations autorisées changent ; une mutation secrète ne déclenche pas de diffusion inchangée aux autres. Comparer les projections sémantiques hors horloge courante ; les éventuelles synchronisations d’horloge ont une cadence indépendante des actions. Les IDs/curseurs de chat sont propres au canal autorisé ou à la vue, sans trous révélant les messages d’un autre canal. Les accusés utilisent la séquence de vue du seul acteur, pas la révision globale.
- L’epoch de permissions repose sur les transitions publiques (phase, décès effectif, résultat, retour salon), jamais chaque vote ou message caché. Les échéances publiques et leurs changements prévus par les règles restent observables ; les tests d’absence d’activité comparent des états sans changement de phase ni d’échéance publique. Cette frontière ne promet pas de masquer l’écoulement normal d’un tour ou de résister à toute analyse générale du trafic.
- Les envois de regards/pages privées déjà en attente du writer TLS doivent revalider leur epoch juste avant écriture ; abandonner une entrée périmée sans incrémenter la séquence de trame ni fermer le pair. Purger les caches locaux au changement de droits et rejeter toute ancienne vue après ce changement. Les octets déjà légitimement écrits avant révocation ne sont pas récupérables ; ils ne doivent pas réactiver un rendu révoqué.
- Dès cette phase, ne pas diffuser les regards d’une action nocturne à ceux qui dorment : la phase4 affine et vérifie toute la présentation mais ne doit pas être nécessaire pour corriger une fuite volontaire de phase3.

### D-06 — Interface et scène provisoire
- Lire/apppliquer apple-design. Réutiliser tokens et composants phase2 : état de partie discret, carte personnelle consultable, panneau d’action/vote, canaux avec lecture seule explicite, écran de résultat et erreurs courtes. Focus clavier, retours immédiats mais validation finale autoritaire, transitions interruptibles, options d’accessibilité conservées.
- Échap ouvre/ferme le menu ; saisie texte n’oriente pas la caméra et ne déclenche pas de vote. Clics sur cibles interdits hors action et lorsque menu bloque. Les votes affichés suivent seulement les accusés/snapshots reçus.
- Vue fixe du siège aussi après mort, sans caméra volante. Les vivants se voient le jour ; les morts voient les vivants le jour. Au début de nuit, tous les destinataires dorment/masquent les autres ; les loups réveillés voient tous les vivants pendant leur tour. Les morts restent masqués et dorment la nuit selon la référence. Masquage avatar et regard côté projection, sans animation révélatrice. Une surcouche sombre peut figurer le sommeil avant la DA finale ; texte public lisible. Lumière et ciel artistiques restent différés.

### D-07 — Vérification
- Tests déterministes pour délais, absentions, pluralité, égalités, succession, départ, mort unique, parité non terminale et gagnants morts. Tests d’actions usurpées, doublons, invalides/hors tour/après échéance.
- Inspection de payloads de3destinataires au minimum (loup, villageois, mort), y compris chat, rôles, votes, regard et transitions. En réseau, host + clients QA sur vrais sockets rejoignent le même jeu et atteignent résultat6et12 ; bots uniquement pilotage QA, aucun joueur IA produit.
- Au moins2 vrais Players Mac affichent des états cohérents/captures ; le banc mémoire et les clients QA ne se font pas passer pour12 humains. Windows construit, lancement humain Windows et Internet réservés recette accessible au créateur. Journal de test sans invitations privées ni données de vraie partie.
</decisions>

<canonical_refs>
AGENTS.md ; .planning/AUTONOMY.md ; .planning/PROJECT.md ; .planning/REQUIREMENTS.md ; .planning/ROADMAP.md ; docs/REFERENCE-LOUPGAROU.md ; docs/reference-plugin/01-cycle-votes-et-victoire.md ; docs/reference-plugin/04-visibilite-chats-et-interactions.md ; .planning/research/FIVE-ROLE-RULES.md (dont liens épinglés durée180s/seuil20s). Source fonctionnelle, pas code Java à copier.
</canonical_refs>
<code_context>
La phase2 est en cours d’implémentation au moment de ce cadrage. Attendre ses SUMMARY/APIs réelles avant PATTERNS et PLAN techniques : LobbySession/TlsTransport, pont UGUI, SeatRing et regard devront être réutilisés. Ne pas inventer un second transport ni modifier le code en parallèle. Préparation documentaire seule avant achèvement2.
</code_context>
<deferred>
Pouvoirs3supplémentaires/compositionlibre/visibilitécomplète4, voix5, artworkphase1restant, recetteamis6, Steampublication/newroles/hôteindépendant/NATrelay/reconnexion plus tard.
</deferred>
