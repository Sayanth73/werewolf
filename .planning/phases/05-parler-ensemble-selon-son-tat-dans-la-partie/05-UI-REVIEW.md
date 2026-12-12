---
phase: 05
status: in_progress
reviewer: root-independent-visual-inspection
reviewed_at: 2026-09-27
ui_source: d841ede
qa_source: db9593e
pending: [final-build-provenance, final-dead-result-960-captures]
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Revue visuelle — vocal intégré

Inspection indépendante de root, après lecture personnelle d’Apple Design, notamment §§1,3,12,14–16. Le lancement d’un nouvel auditeur a rencontré la limite technique de tâches ; l’orchestrateur effectue donc cette revue lui-même, séparément de l’exécutant05-08. Référence : docs/REFERENCE-LOUPGAROU.md puis chapitre04 §§1–6,8,10. Conserver les audiences, informations privées et sélection dans la scène ; la matrice vocale est l’adaptation UnityD01. Aucune confirmation de pouvoir ajoutée.

## Preuves réellement ouvertes

Build Mac intermédiaire : artifacts/builds/20260926T233007Z-098250dd/macos, archive1470f82ea92af79c8aa6164102117ebf8ebcc9bdbe4bc68c20ef2aaa5d6e3e95. Rendu UI stable depuis d841ede ; QA db9593e.

- 1280 × 720 : artifacts/game/20260926T233044Z-ce3baaf4/voice-ui/host-captures/.
- 960 × 540 : artifacts/game/20260926T233232Z-0ddfe953/voice-ui/host-captures/.

Tous les en-têtes PNG des deux sondes ont été vérifiés par root : dimensions exactes correspondantes. PNG ouverts à1280 : voice-settings-normal-100.png, voice-status-denied-150.png, voice-volume-normal-150-contrast.png, voice-status-unknown-150.png, voice-status-start-failed-150.png. PNG ouverts à960 : voice-status-denied-150.png, voice-status-absent-150.png, voice-channel-normal-150.png, voice-night-150.png, resultat-150.png.

## Constats visuels

- Typographie : Helvetica Neue sélectionnée sur Mac par le fournisseur partagé, glyphes français lisibles, hiérarchie titre/section/corps distincte, poids et interlignes conservés lors de l’agrandissement. La famille Windows reste à essayer sur matériel Windows. Aucun contrôle d’espacement optique spécifique à une police variable n’est revendiqué pour UGUI.
- Espacement : erreurs longues affichées intégralement dans les captures dédiées ; boutons séparés, panneau défilant jusqu’aux commandes. Le découpage d’un autre contrôle au bord supérieur d’une capture défilée ne constitue pas une troncature permanente du contenu.
- Couleur : palette charbon/ardoise/ivoire/ambre cohérente ; textes d’état lisibles et jamais portés par couleur seule. Variante renforcée presque opaque, bouton et focus distincts. Inspection visuelle, pas certification colorimétrique de tous les pixels.
- Vue de nuit : phase/temps en haut, statut vocal en bas à droite ; zone centrale et cible en bas à gauche libres. Le texte distingue préférence micro activée et canal silencieux.
- Erreurs : refus système, autorisation inconnue et activation échouée proposent un réessai ; le périphérique absent indique où en choisir un autre ; la réception du joueur distant reste visible.
- Résultat : titre, victoire, retour salon et gagnants lisibles à150%/960. Le contrôle vocal commun en bas du panneau doit encore être cadré explicitement.

## Limites à fermer avant clôture

Le champ keyboardAccess du snapshot db9593e constatait seulement la présence d’un slider. Il ne vaut pas essai de navigation. L’exécutant ajoute une preuve de Tab/Maj+Tab, réglage et sortie avec assertions. Demande également transmise pour captures du canal des morts et du canal commun au résultat, cadrées sur le texte vocal. Les tests de focus après changement de jour sont distincts des gestes du Player.

Avis esthétique du créateur, gestes physiques, microphones humains, qualité acoustique et runtime Windows restent ouverts. Les images montrent le décor prototype autorisé ; cette revue ne clôture pas la direction artistique du village ni les plans01-04…06.

## Complément de contrôle — interactions et canaux

Le correctif QA267a9f9 exerce désormais Tab, Maj+Tab, flèches et Échap via InputSystem, avec assertions de focus, volume et sortie. Il a été relu indépendamment dans05-REVIEW ; les deux rapports de artifacts/game/20260926T233855Z-d1d41f13/voice-ui portent keyboardAccess=true après ce parcours. Ce sont des entrées synthétiques dans le Player, pas un essai physique de clavier.

Root a ouvert voice-channel-dead-150.png et voice-channel-result-150.png sous host-captures de cette sonde1280×720. Les descriptions des audiences, l’état micro et le bouton sont complets et séparés : un mort parle aux morts et entend les vivants si leur canal est ouvert ; le résultat indique le canal commun. Les métadonnées privées ne sont pas affichées. Le code UI reste d841ede, les ajouts suivants sont des preuves QA.

| Pilier | Note /4 | Observation |
|---|---:|---|
| Texte |3|États et causes nommés, explications actionnables ; panneau audio long à parcourir.|
| Présentation |3|Surfaces et accent cohérents, hiérarchie lisible ; avis esthétique du créateur ouvert.|
| Couleur |3|États également textuels, focus visible et contraste renforcé ; pas de certification exhaustive des contrastes de tous les fonds.|
| Typographie |4|Police système effectivement utilisée, hiérarchie poids/taille/interligne, français et150% contrôlés.|
| Espacement |4|Contrôles séparés, texte long non tronqué, défilement jusqu’aux actions dans les dimensions inspectées.|
| Interaction |3|Navigation clavier synthétique et réglage éprouvés, transitions reprises ; essai physique et appréciation de fluidité ouverts.|

Total provisoire :20/24, aucun défaut visuel bloquant dans les états inspectés. Restent seulement la provenance du paquet final et les deux nouvelles captures de canal à960×540 avant clôture locale. Cette note est une revue de conformité locale, pas une approbation esthétique.

## État de reprise du 27 septembre

Le candidat `034018Z-93c23df3` est compilé et ses paquets vérifiés, avec uniquement un delta de cadrage QA (`2d3d0fd`). Le Mac verrouillé empêche actuellement un nouveau lancement graphique réussi ; aucun nouveau PNG ne valide donc ce candidat. Les preuves antérieures ci-dessus restent acquises avec leur provenance, mais les captures mortes/résultat à960×540 et la clôture visuelle restent ouvertes. Voir05-08-PROGRESS.
