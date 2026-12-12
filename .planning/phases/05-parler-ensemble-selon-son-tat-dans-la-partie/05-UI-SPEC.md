---
phase: 5
slug: parler-ensemble-selon-son-tat-dans-la-partie
status: approved
reviewed_at: 2026-09-26
shadcn_initialized: false
preset: none
created: 2026-09-26
---

> **Mise à jour prioritaire du 28 septembre 2026 :** ce document ne prescrit plus aucun skill de design. Les maquettes validées remplacent les anciens choix esthétiques de l’agent. Les références à des paragraphes de l’ancien skill sont caduques ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Phase 5 — Contrat UI : parler ensemble selon son état

> Extension vocale des contrats [02](../02-r-unir-ses-amis-dans-un-salon-priv/02-UI-SPEC.md), [03](../03-terminer-une-premi-re-partie-villageois-et-loups-garous/03-UI-SPEC.md) et [04](../04-jouer-avec-les-cinq-r-les-et-leurs-permissions/04-UI-SPEC.md). Le skill obligatoire la référence visuelle validée s’applique à la conception, l’implémentation et la revue, adapté à Unity UGUI sur Mac et Windows. Choix de l’agent dans la délégation du 26 septembre 2026 ; aucune validation esthétique ni essai humain du micro n’est présumé.

## Règles de reprise après la refonte

Les règles prioritaires d’`AGENTS.md` et [la refonte autorisée](../../UI-REFONTE-2026-09-26.md) prévalent sur les détails de présentation historiques ci-dessous. Chaque intervenant lit lui-même référence visuelle validée. La base d’implémentation est l’interface réellement livrée et vérifiée à la fin de03-07 puis de04, avec `UiStyle` et le propriétaire d’entrée existant. Ne pas réintroduire les contours lourds de texte, les fiches de vote, les panneaux débordants ou les espacements multipliés sans tenir compte de la hauteur réelle du contenu.

Le vocal ajoute ses contrôles à cette base : réutiliser les surfaces, la hiérarchie, les transitions depuis la valeur courante et les règles de focus présentes. Les durées historiques160/80ms ne commandent pas une nouvelle animation linéaire ; conserver la réponse interruptible du composant partagé et sa variante mouvement réduit. Le ciblage en scène, les compteurs au-dessus des têtes et la saisie du chat doivent rester accessibles et non recouverts.

Avant chaque tâche ou revue, consulter `docs/REFERENCE-LOUPGAROU.md` et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§1–6,10 : visibilité, canaux textuels et permissions sont distincts ; le vocal demeure l’ajout Unity approuvé dans05-CONTEXT, pas une règle du plugin. Vérifier les droits réels avant toute capture expurgée. Inspecter en Player les contrôles audio, erreurs et navigation à100/150% et à960×540/150%, avec essais de focus et de défilement ; une mention de skill ou un test vert ne remplace pas cette inspection. Aucune capture automatique du micro ambiant pendant ces vérifications.

## Design System

| Property | Value |
|---|---|
| Tool | Unity 6000.3 UGUI/Input System des phases 2–4 ; réutiliser barre de statut, menu, salon, réglages et feedback |
| Preset | Non applicable : projet Unity, pas de shadcn |
| Component library | UGUI natif et composants projet |
| Icon library | Aucune requise ; icône micro facultative avec libellé textuel permanent |
| Font | Police système disponible à l’exécution : macOS SF Pro Text si exposée par Unity, puis Helvetica Neue/Arial ; Windows Segoe UI, puis Arial. `LegacyRuntime.ttf` uniquement en secours si la recherche ou les glyphes français échouent. Aucun fichier de police redistribué. |

Le statut micro reste trouvable dans la vue assise et le menu, sans masquer phase/temps, votes ou chats. Un réglage audio regroupe périphérique d’entrée et volume d’écoute. Aucun nouvel habillage, asset, écran web, transcription ou service cloud payé.

## Spacing Scale

Échelle UGUI héritée à référence 1280 × 720.

| Token | Value | Usage |
|---|---:|---|
| xs | 4 px | Icône et texte |
| sm | 8 px | État et détail |
| md | 16 px | Contrôles audio |
| lg | 24 px | Marge de panneau |
| xl | 32 px | Groupes de réglages |
| 2xl | 48 px | Zones principales |
| 3xl | 64 px | Marge externe normale |

Exceptions héritées : cible/focus au moins 44 × 44 px, bouton primaire haut de 52 px, contour de focus 2 px ou 3 px en contraste renforcé, gouttière minimale 24 px. Le libellé complet de canal et l’erreur restent visibles à 150 % de texte ; le panneau défile si nécessaire. Le contrôle micro dans la vue ne recouvre ni réticule de regard ni panneau d’action.

## Typography

Reprendre quatre rôles typographiques et deux poids, à 100/125/150 % selon préférence locale. Le rôle est décidé sur la taille logique avant agrandissement ; un texte de corps à150 % conserve son interligne de corps. Le titre et la section sont plus serrés, le corps et l’aide plus aérés. Le calcul des hauteurs de contenu et le défilement suivent la taille réellement affichée.

| Role | Size | Weight | Line Height |
|---|---:|---:|---:|
| Aide / étiquette | 14 px | 400 ou 700 | 1.4 |
| Corps / champ / bouton | 16 px | 400 ou 700 | 1.3 |
| Titre de section / statut | 20 px | 700 | 1.12 |
| Titre d’écran | 28 px | 700 | 1.05 |

État, canal, périphérique et cause d’erreur sont des mots lisibles, jamais une seule icône. Aligner les contrôles et explications à gauche ; agrandir les `RectTransform` avec le texte et éviter les ellipses sur les actions.

## Color

Répartition de surfaces de phase 2, sans couleur qui trahit un canal inaudible.

| Role | Value | Usage |
|---|---|---|
| Dominant (60 %) | charbon `#171B1E` | Panneaux et fond audio |
| Secondary (30 %) | ardoise `#293136` | Réglages et état de canal |
| Accent (10 %) | ambre `#E4AD59` | CTA courant, focus, micro réellement actif selon autorité locale |
| Destructive | `#E48777` | Erreur bloquante ou action de départ, pas le simple mute |
| Texte primaire | ivoire `#F6F0E4` | État, commandes |
| Texte secondaire | `#CBD3D0` | Aide, attente |

Accent réservé au CTA, au focus et à un état **confirmé**. « Activation en cours » ou « suspendu par la nuit » restent textuels sur fond ardoise ; aucune pastille ambre ne suggère une émission réelle. Contraste cible Player : 4,5:1 pour texte courant, 3:1 pour grands textes et contours essentiels. En contraste renforcé : panneaux opaques, texte secondaire ivoire et focus 3 px. Toute couleur d’état porte aussi un libellé.

## Copywriting Contract

Textes français et actionnables. Le micro commence coupé à chaque session ; écouter ne nécessite pas de l’activer.

| Element | Copy |
|---|---|
| Option du salon, hôte seul | « Couper le vocal pendant la nuit » ; état initial « Désactivé » ; aide « Si activé, les vivants ne pourront ni parler ni s’entendre pendant la nuit. Les morts pourront toujours se parler. » |
| État de l’option | « Vocal de nuit : ouvert » / « Vocal de nuit : coupé pour les vivants » ; réglage figé après lancement |
| Contrôle micro | « Activer le micro » / « Couper le micro » ; état « Micro coupé » / « Micro actif » / « Activation en cours… » |
| Nuit silencieuse | « Micro activé — vocal coupé pendant la nuit » si préférence active ; « Micro coupé — vocal coupé pendant la nuit » si préférence coupée |
| Salon / fin | « Canal commun : vous entendez les autres joueurs. » ; si micro actif « Vous parlez à tous. » |
| Vivant | « Canal des vivants : vous parlez aux vivants ; les morts peuvent aussi vous entendre. » ; réception « Vous entendez les vivants. » |
| Mort | « Canal des morts : vous parlez aux morts. Vous entendez aussi les vivants quand leur canal est ouvert. » ; nuit silencieuse « Le canal des vivants est coupé cette nuit ; vous pouvez toujours parler aux morts. » |
| Réglages | « Réglages audio » ; « Microphone » ; « Choisir un microphone » ; « Volume d’écoute » |
| Aucun micro | « Aucun microphone détecté. Branchez-en un, puis choisissez-le dans Réglages audio. Vous pouvez continuer à écouter. » |
| Accès refusé | « L’accès au microphone est refusé par le système. Autorisez-le dans les réglages de macOS ou de Windows, puis réessayez. Vous pouvez continuer à écouter. » ; action « Ouvrir les réglages audio » |
| Périphérique indisponible | « Ce microphone n’est plus disponible. Choisissez un autre périphérique dans Réglages audio. » |
| Activation échouée | « Le micro n’a pas pu démarrer. Vérifiez le périphérique et son autorisation, puis réessayez. » ; action « Réessayer l’activation » |
| Connexion vocale perdue | « Le vocal est momentanément indisponible. La partie et le chat restent accessibles. » ; état rétabli seulement après connexion effective |

Ne jamais afficher « Micro actif » sur le seul clic, sur permission encore attendue, sur périphérique absent ou quand l’émission est interdite. Le libellé « Micro activé — vocal coupé pendant la nuit » distingue la préférence locale conservée de la capacité actuelle d’émettre. Aucun texte ne promet une suppression d’écho ou de bruit non implémentée ; le panneau conseille « Un casque réduit les risques d’écho. »

## Interaction & State Contract

| État autoritaire | Émettre | Entendre | Présentation locale |
|---|---|---|---|
| Salon et résultat final | Tous vers tous si micro activé | Tous les autres | « Canal commun » ; le résultat ne rallume pas un micro coupé |
| Vivant, jour | Vivants vers vivants et morts si micro activé | Vivants seulement | « Canal des vivants » |
| Vivant, nuit normale | Même droit, même en sommeil | Vivants seulement | « Canal des vivants » ; aucune exception de rôle |
| Vivant, nuit silencieuse | Aucun | Canal principal fermé | « Vocal coupé pendant la nuit » ; contrôle local conserve sa préférence |
| Mort, jour ou nuit | Morts seulement si micro activé | Morts et vivants si principal ouvert | « Canal des morts » ; aucun indicateur de parole des morts chez les vivants |

**Micro et permissions système.** Démarrer chaque session avec préférence locale « coupé », sans capture ni demande système. « Activer le micro » déclenche alors la demande macOS/Windows au geste ; l’état passe à « Activation en cours… », puis à « Micro actif » seulement après permission, périphérique et capture réellement établis dans un canal permis. Si l’accès est refusé, absent ou en panne, garder la réception, expliquer la cause et laisser Réglages audio accessibles ; ne pas répéter le dialogue système automatiquement. « Couper le micro » arrête capture/envois et purge les files immédiatement. Déconnexion, accueil et fermeture libèrent le micro. Changer de périphérique interrompt l’état actif puis n’annonce le nouveau micro actif qu’après reprise réelle, sans rejouer les anciens sons.

**Transitions de canal.** Le paramètre « Couper le vocal pendant la nuit » est visible à tous au salon, modifiable seulement par l’hôte, OFF par défaut et figé au lancement. La phase autoritaire commande le silence ; la luminosité ou l’horloge locale ne le commandent jamais. Si la préférence micro est active pendant une nuit silencieuse, afficher « Micro activé — vocal coupé pendant la nuit » et bloquer l’émission ; au retour du jour, reprendre réellement la capture autorisée avant d’afficher « Micro actif », seulement si l’utilisateur n’a pas coupé le micro. À la mort, couper immédiatement l’envoi vers les vivants, vider les flux obsolètes, puis montrer le canal des morts et sa réception supplémentaire. À la fin, réunir tous dans le commun sans modifier la préférence mute. Hôte et invités suivent exactement la même matrice.

**Réglages et navigation.** Un contrôle micro visible en vue et menu ; un seul panneau « Réglages audio » pour liste de périphériques disponibles et curseur de volume d’écoute, avec valeur textuelle 0–100 %. Pas d’appui pour parler requis. Tab/Maj+Tab suivent l’ordre visuel, Entrée/Espace activent, flèches règlent le volume, Échap ferme le panneau et restaure le focus au déclencheur si encore présent. Le menu libère le pointeur et bloque les clics sur votes/3D comme en phase 3. Les textes d’état changent sans attendre le fondu de panneau ; mouvement 160 ms interruptible, 80 ms ou instantané en mouvement réduit. Taille de texte, contraste et focus des phases 2–4 restent actifs.

**Confidentialité et indicateurs.** Un indicateur « parle » n’apparaît que pour les flux effectivement audibles par ce destinataire, jamais pour un mort chez un vivant ni pour un vivant pendant une nuit silencieuse. Aucun écran, badge ou métrique de réception ne révèle un canal interdit. La restriction est appliquée au routage et aux files audio, pas uniquement au volume local ; vérifier les trames et files avant/après nuit, mort, résultat et déconnexion. Aucun enregistrement persistant, transcription, analytics ni fournisseur vocal externe n’entre dans l’interface.

## Registry Safety

| Registry | Blocks Used | Safety Gate |
|---|---|---|
| shadcn officiel | Aucun | Non applicable : Unity UGUI ; état du projet vérifié le 2026-09-26 |
| Tiers | Aucun | Aucun bloc UI tiers déclaré dans ce contrat ; vérifié le 2026-09-26 |

## Sources & Decisions

| Source | Décisions utilisées |
|---|---|
| `05-CONTEXT.md` | Matrice vocale, micro privé par défaut, option nuit, périphériques, état et tests honnêtes |
| `02-UI-SPEC.md` | UGUI, tokens, menu/réglages, focus et accessibilité |
| `03-UI-SPEC.md`, `04-UI-SPEC.md` | Phase autoritaire, mort, fin, nuit et secret des actions |
| référence visuelle validée | Retour immédiat sans faux succès, état lisible, navigation cohérente et transitions interruptibles |

Les composants et APIs précis seront mappés après livraison de la phase 4. Ce contrat n’atteste ni communication entre deux humains, ni essai micro Windows, ni qualité Internet, ni approbation esthétique du créateur.

## Checker Sign-Off

- [x] Dimension 1 Copywriting: PASS
- [x] Dimension 2 Visuals: PASS
- [x] Dimension 3 Color: PASS
- [x] Dimension 4 Typography: PASS
- [x] Dimension 5 Spacing: PASS
- [x] Dimension 6 Registry Safety: PASS

**Approval:** approved — contrôle technique gsd-ui-checker, sans validation artistique personnelle du créateur.
